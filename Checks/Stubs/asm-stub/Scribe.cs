// A stand-in for the save tree the rules write to. Two stores, told apart by Scribe_Values.Save/Load: the flat one
// — what an ExposeData stores in Saving comes back in LoadingVars, one ExposeData at a time, by label — and the tree
// of ScribeTree (ScribeTree.cs), which the deep objects and the lists need.
using System;
using System.Collections.Generic;

namespace Verse
{
    public enum LoadSaveMode : byte
    {
        Inactive,
        Saving,
        LoadingVars,
        ResolvingCrossRefs,
        PostLoadInit
    }

    // The game's order: the compiled code carries the numbers, not the names.
    public enum LookMode : byte
    {
        Undefined,
        Value,
        Deep,
        Reference,
        Def,
        LocalTargetInfo,
        TargetInfo,
        GlobalTargetInfo,
        BodyPart
    }

    public static class Scribe
    {
        public static LoadSaveMode mode = LoadSaveMode.Inactive;

        public static ScribeSaver saver = new();

        public static ScribeLoader loader = new();

        // Vanilla's: a failed save or load is stopped, the mode left inactive.
        public static void ForceStop()
        {
            mode = LoadSaveMode.Inactive;
        }

        public static bool EnterNode(string nodeName)
        {
            if (mode == LoadSaveMode.Saving)
            {
                return saver.EnterNode(nodeName);
            }

            if (mode == LoadSaveMode.LoadingVars || mode == LoadSaveMode.ResolvingCrossRefs || mode == LoadSaveMode.PostLoadInit)
            {
                return loader.EnterNode(nodeName);
            }

            return false;
        }

        public static void ExitNode()
        {
            if (mode == LoadSaveMode.Saving)
            {
                saver.ExitNode();
            }

            if (mode == LoadSaveMode.LoadingVars || mode == LoadSaveMode.ResolvingCrossRefs || mode == LoadSaveMode.PostLoadInit)
            {
                loader.ExitNode();
            }
        }
    }

    public static class Scribe_Values
    {
        private static Dictionary<string, object?>? values;

        // The tree the expose writes: labels to values.
        public static Dictionary<string, object?> Save(Action expose)
        {
            values = new Dictionary<string, object?>();
            Scribe.mode = LoadSaveMode.Saving;
            expose();
            Scribe.mode = LoadSaveMode.Inactive;
            var saved = values;
            values = null;
            return saved;
        }

        public static void Load(Dictionary<string, object?> saved, Action expose)
        {
            values = saved;
            Scribe.mode = LoadSaveMode.LoadingVars;
            expose();
            Scribe.mode = LoadSaveMode.Inactive;
            values = null;
        }

        // True while Scribe_Values.Save or Load runs: the labels go to the flat store, not to the tree.
        internal static bool IsFlat() => values != null;

        internal static void Write(string label, object? value)
        {
            values![label] = value;
        }

        // Null when the label is not in the store.
        internal static object? Read(string label) => values?.TryGetValue(label, out var stored) == true ? stored : null;

        // The node of the label under the one being read; null when there is none.
        internal static System.Xml.XmlNode? Node(string label) => Scribe.loader.curXmlParent?[label];

        public static void Look<T>(ref T value, string label, T defaultValue = default(T), bool forceSave = false)
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                if (forceSave || (value is not null && !value.Equals(defaultValue)))
                {
                    if (IsFlat())
                    {
                        Write(label, value);
                    }
                    else
                    {
                        Scribe.saver.WriteElement(label, value!.ToString()!);
                    }
                }
            }
            else if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (IsFlat())
                {
                    if (Read(label) is { } stored)
                    {
                        value = (T)stored;
                    }
                    else
                    {
                        value = defaultValue;
                    }
                }
                else if (Node(label) is { } node)
                {
                    try
                    {
                        value = (T)ParseHelper.FromString(node.InnerText, typeof(T));
                    }
                    catch
                    {
                        value = default!;
                    }
                }
                else
                {
                    value = defaultValue;
                }
            }
        }
    }

    public static class Scribe_Defs
    {
        // A def goes to the tree by name and comes back from the def database; a name nothing answers is a def
        // of a disabled mod.
        public static void Look<T>(ref T value, string label) where T : Def, new()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                if (value is not null)
                {
                    if (Scribe_Values.IsFlat())
                    {
                        Scribe_Values.Write(label, value.defName);
                    }
                    else
                    {
                        Scribe.saver.WriteElement(label, value.defName);
                    }
                }
            }
            else if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (Scribe_Values.Read(label) is string name)
                {
                    value = (T?)GenDefDatabase.GetDef(typeof(T), name, false);
                }
                else if (Scribe_Values.Node(label) is { } node)
                {
                    value = ScribeExtractor.DefFromNode<T>(node);
                }
            }
        }
    }

    public static class Scribe_Deep
    {
        // An object as a node of its own, named by its class when it is not the declared type: the class name is
        // what the loader builds.
        public static void Look<T>(ref T target, string label, params object[] ctorArgs) => Look(ref target, saveDestroyedThings: false, label, ctorArgs);

        public static void Look<T>(ref T target, bool saveDestroyedThings, string label, params object[] ctorArgs)
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                if (target == null)
                {
                    if (Scribe.EnterNode(label))
                    {
                        try
                        {
                            Scribe.saver.WriteAttribute("IsNull", "True");
                        }
                        finally
                        {
                            Scribe.ExitNode();
                        }
                    }
                }
                else if (target is IExposable exposable && Scribe.EnterNode(label))
                {
                    try
                    {
                        if (target.GetType() != typeof(T) || typeof(T).IsGenericTypeDefinition)
                        {
                            Scribe.saver.WriteAttribute("Class", GenTypes.GetTypeNameWithoutIgnoredNamespaces(target.GetType()));
                        }

                        exposable.ExposeData();
                    }
                    finally
                    {
                        Scribe.ExitNode();
                    }
                }
            }
            else if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (Scribe_Values.Node(label) is not { } node)
                {
                    return;
                }

                if (node.Attributes?["IsNull"]?.Value.ToLower() == "true")
                {
                    target = default(T)!;
                }
                else
                {
                    target = ScribeExtractor.SaveableFromXml<T>(node, ctorArgs);
                }
            }
        }
    }

    public static class Scribe_Collections
    {
        // A list as a node of "li" children. Deep: every item by Scribe_Deep; Value and Def: by their element text.
        public static void Look<T>(ref List<T>? list, string label, LookMode lookMode = LookMode.Undefined, params object[] ctorArgs)
        {
            if (Scribe.EnterNode(label))
            {
                try
                {
                    if (Scribe.mode == LoadSaveMode.Saving)
                    {
                        if (list == null)
                        {
                            Scribe.saver.WriteAttribute("IsNull", "True");
                            return;
                        }

                        foreach (var item in list)
                        {
                            if (lookMode == LookMode.Value)
                            {
                                var value = item;
                                Scribe_Values.Look(ref value, "li", forceSave: true);
                            }
                            else if (lookMode == LookMode.Def)
                            {
                                Scribe.saver.WriteElement("li", ((Def)(object)item!).defName);
                            }
                            else
                            {
                                var target = item!;
                                Scribe_Deep.Look(ref target, "li", ctorArgs);
                            }
                        }
                    }
                    else if (Scribe.mode == LoadSaveMode.LoadingVars)
                    {
                        var parent = Scribe.loader.curXmlParent!;

                        if (parent.Attributes?["IsNull"]?.Value.ToLower() == "true")
                        {
                            list = null;
                            return;
                        }

                        var loaded = new List<T>();

                        foreach (System.Xml.XmlNode child in parent.ChildNodes)
                        {
                            if (lookMode == LookMode.Value)
                            {
                                loaded.Add((T)ParseHelper.FromString(child.InnerText, typeof(T)));
                            }
                            else if (lookMode == LookMode.Def)
                            {
                                loaded.Add((T)(object)GenDefDatabase.GetDef(typeof(T), child.InnerText, false)!);
                            }
                            else
                            {
                                loaded.Add(ScribeExtractor.SaveableFromXml<T>(child, ctorArgs));
                            }
                        }

                        list = loaded;
                    }
                }
                finally
                {
                    Scribe.ExitNode();
                }
            }
            else if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                list = null;
            }
        }

        // A dictionary as entries of a key and a value, each by its own look mode: a def by its name, back from the
        // def database; a value by its text; a deep object by a node of its own. An entry whose def key the database
        // no longer holds (a mod switched off) is skipped, as the game keeps no settings of such a kind.
        public static void Look<K, V>(ref Dictionary<K, V>? dict, string label, LookMode keyLookMode = LookMode.Undefined, LookMode valueLookMode = LookMode.Undefined) where K : notnull
        {
            if (Scribe.EnterNode(label))
            {
                try
                {
                    if (Scribe.mode == LoadSaveMode.Saving)
                    {
                        if (dict == null)
                        {
                            Scribe.saver.WriteAttribute("IsNull", "True");
                        }
                        else
                        {
                            foreach (var entry in dict)
                            {
                                K key = entry.Key;
                                V value = entry.Value;
                                Scribe.saver.EnterNode("li");
                                WriteEntryPart(keyLookMode, "key", ref key);
                                WriteEntryPart(valueLookMode, "value", ref value);
                                Scribe.saver.ExitNode();
                            }
                        }
                    }
                    else if (Scribe.mode == LoadSaveMode.LoadingVars)
                    {
                        var loaded = new Dictionary<K, V>();

                        foreach (System.Xml.XmlNode child in Scribe.loader.curXmlParent!.ChildNodes)
                        {
                            var valueNode = child["value"];

                            if (child["key"] == null || valueNode == null)
                            {
                                continue;
                            }

                            var key = ReadEntryPart<K>(keyLookMode, child["key"]!.InnerText);

                            if (key == null)
                            {
                                continue;
                            }

                            loaded[key] = ReadEntryPart<V>(valueLookMode, valueNode.InnerText, valueNode)!;
                        }

                        dict = loaded;
                    }
                }
                finally
                {
                    Scribe.ExitNode();
                }
            }
            else if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                dict = null;
            }
        }

        private static void WriteEntryPart<T>(LookMode lookMode, string label, ref T value)
        {
            if (lookMode == LookMode.Def)
            {
                Scribe.saver.WriteElement(label, ((Def)(object)value!).defName);
            }
            else if (lookMode == LookMode.Value)
            {
                Scribe.saver.WriteElement(label, value!.ToString()!);
            }
            else
            {
                Scribe_Deep.Look(ref value, label, []);
            }
        }

        private static T? ReadEntryPart<T>(LookMode lookMode, string text, System.Xml.XmlNode? node = null)
        {
            if (lookMode == LookMode.Def)
            {
                return (T?)(object?)GenDefDatabase.GetDef(typeof(T), text, false);
            }

            if (lookMode == LookMode.Value)
            {
                return (T)ParseHelper.FromString(text, typeof(T));
            }

            return node == null ? default : ScribeExtractor.SaveableFromXml<T>(node, []);
        }

        // A set as entries "li" by their own look mode, as the list above: the game's Look for a HashSet.
        public static void Look<T>(ref HashSet<T>? set, string label, LookMode lookMode = LookMode.Value)
        {
            if (Scribe.EnterNode(label))
            {
                try
                {
                    if (Scribe.mode == LoadSaveMode.Saving)
                    {
                        if (set == null)
                        {
                            Scribe.saver.WriteAttribute("IsNull", "True");
                        }
                        else
                        {
                            foreach (var item in set)
                            {
                                var stored = item;
                                Scribe_Values.Look(ref stored, "li", forceSave: true);
                            }
                        }
                    }
                    else if (Scribe.mode == LoadSaveMode.LoadingVars)
                    {
                        var loaded = new HashSet<T>();

                        foreach (System.Xml.XmlNode child in Scribe.loader.curXmlParent!.ChildNodes)
                        {
                            loaded.Add((T)ParseHelper.FromString(child.InnerText, typeof(T)));
                        }

                        set = loaded;
                    }
                }
                finally
                {
                    Scribe.ExitNode();
                }
            }
            else if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                set = null;
            }
        }
    }
}
