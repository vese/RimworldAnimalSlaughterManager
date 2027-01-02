using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Verse;

namespace ASM;

/// <summary>
/// One special-rules list of a kind — protection or force-cull: the elements are the mod's condition rules and the
/// rule types the integrations bring (see ISpecialRule), while the list itself — the editing and the list preset — is
/// the core's. Scribed under its label.
/// </summary>
public class SpecialRulesSet<T> where T : class, ISpecialRule
{
    public List<T> rules = [];

    /// <summary>
    /// The map this list belongs to, when it is a map's: handed down by the kind's settings (KindSettings.HandDownMap
    /// through SpecialRulesSettings.HandDownMap); a rule whose scope changed is named in the log with it (LogHelper),
    /// and so is a rule of an old save that no reader knew.
    /// </summary>
    public Map? map;

    // The elements of main's format that no reader knew when the list was read: the line about each is written by the
    // list's own post-load pass, when the map is given — while the list is being read, it is not.
    private readonly List<XmlElement> unreadOfMain = [];

    public SpecialRulesSet(SpecialListKind list)
    {
        List = list;
    }

    /// <summary>The special-rules list this is — the kind of its list presets, and what names their bucket
    /// (SpecialListPresetBuckets).</summary>
    public SpecialListKind List { get; }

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
    /// The list from a preset of this list kind: the preset's rules of this list's type whose def resolved and that
    /// can work for the kind's animals (ISpecialRule.WorksForKind) — a rule of a pregnancy the kind cannot have is
    /// left out; false when the preset is of the other list.
    /// </summary>
    public bool FromPreset(SpecialListPreset dto, ThingDef? kind = null)
    {
        if (dto.List != List)
        {
            return false;
        }

        rules = [.. dto.Rules.Select(p => p.ToRule()).OfType<T>().Where(r => !r.HasNullDef && r.WorksForKind(kind))];
        RemoveProtectOnlyRules(kind);
        FitScopes(kind);
        SettingsChangeTracker.Raise();
        return true;
    }

    /// <summary>
    /// Brings every condition rule's age group and sex among those its condition takes — for animals of the kind,
    /// when the kind is known (ConditionSpecialRule.FitScope): the list took its rules from a file or a save, made
    /// for other conditions, for another kind or by an earlier build. A rule whose scope changed is named in the
    /// log, the map this list belongs to first (LogHelper): from here on it may take animals it did not, and nothing
    /// in the window says so.
    /// </summary>
    public void FitScopes(ThingDef? kind = null)
    {
        // A save that lacks the list's node leaves the list null, and the list's own post-load pass may be still ahead
        // of the one that calls this (KindSettings.AfterLoad): so the list is made a list here too.
        rules ??= [];

        foreach (var rule in rules.OfType<ConditionSpecialRule>())
        {
            var was = (rule.ageScope, rule.genderScope);

            if (rule.FitScope(kind))
            {
                LogHelper.Message(map, $"{kind?.LabelCap ?? "The kind"}, {List} rule \"{rule.Label}\": age group {was.Item1} -> {rule.ageScope}, sex {was.Item2} -> {rule.genderScope} — the ones its condition takes for the kind's animals.");
            }
        }
    }

    /// <summary>
    /// Leaves out the rules of conditions that go to the protection list alone (SpecialListCondition.IsProtectOnly):
    /// the force-cull list takes none of them, the protection list all. No menu makes such a rule for the force-cull
    /// list; it reaches the list from a file made by hand or from a save of another build, and would take every animal
    /// of the kind. Such a rule is dropped when the list is read — as a rule whose def did not resolve — with a line in
    /// the log, the map this list belongs to first (LogHelper).
    /// </summary>
    public void RemoveProtectOnlyRules(ThingDef? kind = null)
    {
        if (List != SpecialListKind.ForceCull)
        {
            return;
        }

        foreach (var rule in rules.OfType<ConditionSpecialRule>().Where(r => r.condition is { IsProtectOnly: true }))
        {
            LogHelper.Message(map, $"{kind?.LabelCap ?? "The kind"}: {List} rule \"{rule.Label}\" is left out — its condition goes to the protection list alone.");
        }

        rules.RemoveAll(r => r is ConditionSpecialRule { condition: { IsProtectOnly: true } });
    }

    public void ExposeData(string label)
    {
        // A save of main lists its rules without class names — its lists were of concrete classes, and Scribe would
        // build such an element as the list's element type, an interface. Such a list is read by the legacy readers;
        // a list of the current format is Scribe's own.
#pragma warning disable CS0612, CS0618
        if (Scribe.mode == LoadSaveMode.LoadingVars && LegacySavedSpecialRules.ReadRules<T>(List, label, unreadOfMain) is { } ofMain)
#pragma warning restore CS0612, CS0618
        {
            rules = ofMain;
        }
        else
        {
            Scribe_Collections.Look(ref rules, label, LookMode.Deep);
        }

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            rules ??= [];
            rules.RemoveAll(t => t is null || t.HasNullDef);
#pragma warning disable CS0612, CS0618
            // A rule read as one of an earlier type is the current rule from here on.
            rules = [.. rules.Select(LegacySavedSpecialRules.ToCurrent)];
            RemoveProtectOnlyRules();
#pragma warning restore CS0612, CS0618

            foreach (var element in unreadOfMain)
            {
                LogHelper.Error(map, "A rule of an old save in the " + List + " list is not recognized: " + element.OuterXml);
            }

            unreadOfMain.Clear();
            FitScopes();
        }
    }
}
