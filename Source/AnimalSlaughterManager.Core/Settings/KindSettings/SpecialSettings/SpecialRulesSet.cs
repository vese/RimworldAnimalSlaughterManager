using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>An ordered list of special rules scribed under its label. The element type is
/// the integration's own (see ISpecialRule); the editing operations live with the elements'
/// integration, which holds a typed view of the list.</summary>
public class SpecialRulesSet<T> where T : ISpecialRule
{
    public List<T> rules = [];

    public bool HasRules => rules.Count > 0;

    public void Clear()
    {
        rules.Clear();
        SettingsChangeTracker.Raise();
    }

    public void ExposeData(string label)
    {
        Scribe_Collections.Look(ref rules, label, LookMode.Deep);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            rules ??= [];
            rules.RemoveAll(t => t is null || t.HasNullDef);
        }
    }
}
