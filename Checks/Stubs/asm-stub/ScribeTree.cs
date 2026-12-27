// A stand-in for the XML save tree of the game's Scribe: the saver, the loader and the extractor as the rules'
// ExposeData use them. ScribeTree.Save runs an ExposeData in Saving and gives the root it wrote under;
// ScribeTree.Load runs one in LoadingVars from a root. As in the game: a node is entered and left around what it
// holds, a value or a def is an element's text, a deep object is a node named by its class when it is not the
// declared type, a list is a node of "li" children, and a node nothing was written leaves the field as it is.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Xml;

namespace Verse
{
    public sealed class ScribeSaver
    {
        private readonly Stack<XmlElement> nodes = new();

        internal XmlDocument Document { get; private set; } = new();

        internal XmlElement Current => nodes.Peek();

        internal void Start(XmlElement root)
        {
            nodes.Clear();
            nodes.Push(root);
        }

        // The game's file API as far as the mod's stock of a gravship flight reaches it (GravshipSettingsStore.Capture):
        // InitSaving starts a new document under a root of the given name and the saving mode; FinalizeSaving writes the
        // document to the file and ends the mode. The file is read back through ScribeLoader.InitLoading, so what comes
        // out is a new object of the loader's making — a copy, as in the game.
        private string? savingFile;

        public string? CurPath => nodes.Count > 0 ? nodes.Peek().Name : null;

        public void InitSaving(string filePath, string documentElementName)
        {
            Document = new XmlDocument();
            savingFile = filePath;
            var root = Document.CreateElement(documentElementName);
            Document.AppendChild(root);
            Start(root);
            Scribe.mode = LoadSaveMode.Saving;
        }

        public void FinalizeSaving()
        {
            if (Scribe.mode != LoadSaveMode.Saving)
            {
                Log.Error("Called FinalizeSaving() but current mode is " + Scribe.mode);
                return;
            }

            nodes.Clear();
            Document.Save(savingFile);
            savingFile = null;
            Scribe.mode = LoadSaveMode.Inactive;
        }

        public bool EnterNode(string label)
        {
            var element = Document.CreateElement(label);
            Current.AppendChild(element);
            nodes.Push(element);

            return true;
        }

        public void ExitNode()
        {
            if (nodes.Count > 1)
            {
                nodes.Pop();
            }
        }

        public void WriteAttribute(string name, string value) => Current.SetAttribute(name, value);

        public void WriteElement(string label, string value)
        {
            var element = Document.CreateElement(label);
            element.InnerText = value;
            Current.AppendChild(element);
        }
    }

    public sealed class ScribeLoader
    {
        private readonly Stack<XmlNode> parents = new();

        public XmlNode? curXmlParent;

        // The two passes the game's every load ends with (ScribeLoader.FinalizeLoading: CrossRefHandler, PostLoadIniter).
        // Nothing of a settings tree refers to an object by an ID, and what a settings mends on load it mends in its own
        // ExposeData (SlaughterSettings, PostLoadInit) — both passes are empty here; the mod calls them as the game does.
        public CrossRefHandler crossRefs = new();
        public PostLoadIniter initer = new();

        internal void Start(XmlNode root)
        {
            parents.Clear();
            curXmlParent = root;
        }

        // The game's file API: InitLoading reads the file and stands on its root in the loading mode; FinalizeLoading
        // leaves the tree and ends the mode with the two passes.
        public void InitLoading(string filePath)
        {
            var document = new XmlDocument();
            document.Load(filePath);
            // A load of the game starts with nothing waiting for the post-load pass: what the tables' ScribeTree.Load
            // registered without the pass is not this load's.
            initer = new PostLoadIniter();
            crossRefs = new CrossRefHandler();
            Start(document.DocumentElement);
            Scribe.mode = LoadSaveMode.LoadingVars;
        }

        public void FinalizeLoading()
        {
            if (Scribe.mode != LoadSaveMode.LoadingVars)
            {
                Log.Error("Called FinalizeLoading() but current mode is " + Scribe.mode);
                return;
            }

            crossRefs.ResolveAllCrossReferences();
            initer.DoAllPostLoadInits();
            parents.Clear();
            curXmlParent = null;
            Scribe.mode = LoadSaveMode.Inactive;
        }

        public bool EnterNode(string nodeName)
        {
            if (curXmlParent?[nodeName] is not { } node)
            {
                return false;
            }

            parents.Push(curXmlParent);
            curXmlParent = node;

            return true;
        }

        // A node given, not looked up by name: the extractor reads one list item.
        public void EnterNode(XmlNode node)
        {
            parents.Push(curXmlParent!);
            curXmlParent = node;
        }

        public void ExitNode()
        {
            if (parents.Count > 0)
            {
                curXmlParent = parents.Pop();
            }
        }
    }

    public sealed class CrossRefHandler
    {
        public void ResolveAllCrossReferences() { }
    }

    public sealed class PostLoadIniter
    {
        private readonly HashSet<IExposable> saveables = new();

        // Vanilla's: the extractor registers every deep object it reads; the pass runs their ExposeData once more, in
        // PostLoadInit — what a settings mends on load it mends there (SlaughterSettings).
        public void RegisterForPostLoadInit(IExposable saveable)
        {
            if (saveable != null)
            {
                saveables.Add(saveable);
            }
        }

        /// <summary>The objects the last pass ran (their ExposeData in PostLoadInit), in its order: a table asks
        /// whether a root of its own got the pass, as a loaded map's settings do.</summary>
        public List<IExposable> Run { get; } = new();

        public void DoAllPostLoadInits()
        {
            var pending = saveables.ToArray();
            Run.Clear();

            try
            {
                foreach (var saveable in pending)
                {
                    Scribe.mode = LoadSaveMode.PostLoadInit;
                    saveable.ExposeData();
                    Run.Add(saveable);
                }
            }
            finally
            {
                saveables.Clear();
                Scribe.mode = LoadSaveMode.Inactive;
            }
        }

        public void Clear() => saveables.Clear();
    }

    public static class ScribeExtractor
    {
        public static T DefFromNode<T>(XmlNode subNode) where T : Def, new()
        {
            if (subNode == null || subNode.InnerText == null || subNode.InnerText == "null")
            {
                return null;
            }

            // The game's lookup is DefDatabase<T>.GetNamedSilentFail, which logs an error for a name nothing answers.
            return GenDefDatabase.GetDef(typeof(T), subNode.InnerText, false) as T;
        }

        public static T SaveableFromNode<T>(XmlNode subNode, object[] ctorArgs)
        {
            if (subNode == null)
            {
                return default(T)!;
            }

            // The saver's mark of null (IsNull="True", Scribe_Deep and Scribe_Collections): nothing is read, as the game's
            // extractor does — the field takes null, and a list or a dictionary keeps the null among its values.
            if (subNode.Attributes?["IsNull"]?.Value.ToLower() == "true")
            {
                return default(T)!;
            }

            try
            {
                Scribe.loader.EnterNode(subNode);
                var classAttribute = subNode.Attributes?["Class"];
                var type = classAttribute == null ? typeof(T) : GenTypes.GetTypeInAnyAssembly(classAttribute.Value, null);

                if (type == null)
                {
                    Scribe.loader.ExitNode();
                    Log.Error("Could not find type named '" + classAttribute?.Value + "' in any assembly. XML: " + subNode.OuterXml);

                    return default(T)!;
                }

                var value = (T)(ctorArgs.Length != 0 ? Activator.CreateInstance(type, ctorArgs) : Activator.CreateInstance(type));
                ((IExposable)value).ExposeData();
                Scribe.loader.initer.RegisterForPostLoadInit(value as IExposable);
                Scribe.loader.ExitNode();

                return value;
            }
            catch (Exception ex)
            {
                // As the game does in its finally: the node is left even when the object did not read, so that what
                // comes after it in the parent reads on.
                Scribe.loader.ExitNode();
                Log.Error("Exception loading object from XML: " + ex.Message + " XML: " + subNode.OuterXml);

                return default(T)!;
            }
        }

        public static T SaveableFromXml<T>(XmlNode node, params object[] ctorArgs) => SaveableFromNode<T>(node, ctorArgs);
    }

    public static class GenTypes
    {
        public static Type? GetTypeInAnyAssembly(string typeName, string? namespaceIfAmbiguous = null)
        {
            var type = Type.GetType(typeName, false);

            if (type != null)
            {
                return type;
            }

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetType(typeName, false) is { } found)
                {
                    return found;
                }
            }

            return null;
        }

        public static string GetTypeNameWithoutIgnoredNamespaces(Type type) => type.FullName!;
    }

    public static class ParseHelper
    {
        public static object FromString(string str, Type type)
        {
            var actual = Nullable.GetUnderlyingType(type) ?? type;

            return actual.IsEnum ? Enum.Parse(actual, str) : Convert.ChangeType(str, actual, CultureInfo.InvariantCulture);
        }
    }

    public static class ScribeTree
    {
        // The root the expose wrote its tree under.
        public static XmlElement Save(Action expose)
        {
            // A new saver each time: it owns the document the tree grows in.
            Scribe.saver = new ScribeSaver();
            var document = Scribe.saver.Document;
            var root = document.CreateElement("save");
            document.AppendChild(root);
            Scribe.saver.Start(root);
            Scribe.mode = LoadSaveMode.Saving;

            try
            {
                expose();
            }
            finally
            {
                Scribe.mode = LoadSaveMode.Inactive;
            }

            return root;
        }

        public static void Load(XmlElement root, Action expose)
        {
            Scribe.loader.Start(root);
            Scribe.mode = LoadSaveMode.LoadingVars;

            try
            {
                expose();
            }
            finally
            {
                Scribe.mode = LoadSaveMode.Inactive;
            }
        }

        // The phase after the loading one, as the game runs it: what a rule drops or mends on load happens here.
        public static void PostLoadInit(Action expose)
        {
            Scribe.mode = LoadSaveMode.PostLoadInit;

            try
            {
                expose();
            }
            finally
            {
                Scribe.mode = LoadSaveMode.Inactive;
            }
        }
    }
}
