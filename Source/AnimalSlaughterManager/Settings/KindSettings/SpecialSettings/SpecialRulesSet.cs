using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Verse;

namespace ASM;

/// <summary>
/// One special-rules list of a kind — protection or force-cull: the elements are the integrations' rule types
/// (see ISpecialRule), while the list itself — the editing and the list preset — is the core's. Scribed under its
/// label.
/// </summary>
public class SpecialRulesSet<T> where T : class, ISpecialRule
{
    public List<T> rules = [];

    public SpecialRulesSet(SpecialListKind list, string presetsFolder)
    {
        List = list;
        PresetsFolder = presetsFolder;
    }

    /// <summary>The special-rules list this is — the kind of its list presets.</summary>
    public SpecialListKind List { get; }

    /// <summary>The preset subfolder the list saves into.</summary>
    public string PresetsFolder { get; }

    public int Count => rules.Count;

    public bool HasRules => rules.Count > 0;

    public T this[int index] => rules[index];

    public void Add(IEnumerable<T> added)
    {
        rules.AddRange(added);
        SettingsChangeTracker.Raise();
    }

    /// <summary>Moves a rule; to is its index in the list without the moved rule (ReorderableWidget's convention).</summary>
    public void Move(int from, int to)
    {
        if (from < 0 || to < 0 || from == to || from >= rules.Count || to > rules.Count)
        {
            return;
        }

        var rule = rules[from];
        rules.RemoveAt(from);
        rules.Insert(from < to ? to - 1 : to, rule);
        SettingsChangeTracker.Raise();
    }

    public void CopyAt(int index)
    {
        rules.Insert(index + 1, (T)rules[index].Copy());
        SettingsChangeTracker.Raise();
    }

    public void RemoveAt(int index)
    {
        rules.RemoveAt(index);
        SettingsChangeTracker.Raise();
    }

    /// <summary>Replaces the rule at the index with the given ones: one changed rule, or several split from it.</summary>
    public void ReplaceAt(int index, IEnumerable<T> replacements)
    {
        rules.RemoveAt(index);
        rules.InsertRange(index, replacements);
        SettingsChangeTracker.Raise();
    }

    public void Clear()
    {
        rules.Clear();
        SettingsChangeTracker.Raise();
    }

    /// <summary>The whole list as a list preset.</summary>
    public SpecialListPreset ToPreset() => new()
    {
        List = List,
        Rules = [.. rules.Select(r => r.ToPreset())]
    };

    /// <summary>
    /// The list from a preset of this list kind: the preset's rules of this list's type whose def resolved; false
    /// when the preset is of the other list.
    /// </summary>
    public bool FromPreset(SpecialListPreset dto)
    {
        if (dto.List != List)
        {
            return false;
        }

        rules = [.. dto.Rules.Select(p => p.ToRule()).OfType<T>().Where(r => !r.HasNullDef)];
        SettingsChangeTracker.Raise();
        return true;
    }

    public void ExposeData(string label)
    {
        // A save of main lists its rules without class names: its lists were of concrete classes. Scribe builds a nameless
        // element as the list's element type, an interface here, so the first phase of loading reads the list element by
        // element. In the later phases a deep list is left to the elements Scribe registered itself.
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            ReadRules(label);
        }
        else
        {
            Scribe_Collections.Look(ref rules, label, LookMode.Deep);
        }

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            rules ??= [];
            rules.RemoveAll(t => t is null || t.HasNullDef);
        }
    }

    private void ReadRules(string label)
    {
        rules = null!;

        if (!Scribe.EnterNode(label))
        {
            return;
        }

        try
        {
            var node = Scribe.loader.curXmlParent;
            var isNull = node.Attributes?["IsNull"];

            if (isNull == null || !isNull.Value.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                rules = [];

                foreach (XmlNode element in node.ChildNodes)
                {
                    // One that failed to load is null and stays out, as PostLoadInit would drop it anyway.
                    if ((element.Attributes["Class"] != null ? ScribeExtractor.SaveableFromNode<T>(element, []) : ReadNamelessRule(element)) is { } rule)
                    {
                        rules.Add(rule);
                    }
                }
            }
        }
        finally
        {
            Scribe.ExitNode();
        }
    }

    // A rule of a save of main carries no class name: the integration that made such rules reads it.
    private T? ReadNamelessRule(XmlNode element)
    {
#pragma warning disable CS0612, CS0618
        foreach (var reader in ServiceRegistry.GetServices<ILegacySpecialRulesReader>())
        {
            if (reader.ReadSaveRule(List, element) is T rule)
            {
                return rule;
            }
        }
#pragma warning restore CS0612, CS0618

        Log.Error("[ASM] A rule of an old save in the " + List + " list is not recognized: " + element.OuterXml);
        return null;
    }
}
