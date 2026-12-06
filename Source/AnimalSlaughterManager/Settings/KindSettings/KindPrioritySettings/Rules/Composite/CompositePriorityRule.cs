using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// A condition made of other conditions of the priority lists, combined by «all» or by «any one». It is a rule of
/// the lists like its parts — a special rule holds it as its condition, saves it and writes it to a preset the same
/// way — but the lists' add menu does not offer it: it is made in the editor of the special rules
/// (Dialog_CompositeCondition).
/// </summary>
public sealed class CompositePriorityRule : BasePriorityRule
{
    public CompositeMode mode = CompositeMode.All;
    public List<BasePriorityRule> conditions = [];

    // Without a condition to test, or with one whose def is gone, the composite is a missing def: nothing can match
    // it. An empty group is neither: it means nothing.
    public override bool HasNullDef => !HasConditions || conditions.Any(HasLostDef);

    // The conditions joined by the mode, a nested composite in parentheses.
    public override string Label => conditions.Count == 0
        ? RulesConstants.MissingLabel
        : string.Join(Separator, conditions.Select(condition => condition is CompositePriorityRule nested ? $"({nested.Label})" : condition.Label));

    /// <summary>What a row shows instead of the whole expression: the mode and how many conditions there are.</summary>
    public string ShortLabel => (mode == CompositeMode.All ? ASMKeys.CompositeAllShort : ASMKeys.CompositeAnyShort).Translate(conditions.Count);

    /// <summary>The conditions there are to test, a nested group's counted in: an empty group counts for nothing.</summary>
    public int LeafCount => conditions.Sum(condition => condition is CompositePriorityRule group ? group.LeafCount : 1);

    public bool HasConditions => LeafCount > 0;

    // The word is spaced here, not in the translation: the conditions read as one phrase in every language.
    private string Separator => $" {(mode == CompositeMode.All ? ASMKeys.CompositeAnd : ASMKeys.CompositeOr).Translate()} ";

    public CompositePriorityRule()
    {
    }

    public CompositePriorityRule(CompositeRulePreset preset)
    {
        Enum.TryParse(preset.Mode, out mode);
        conditions = [.. preset.Conditions.Select(dto => dto.ToSetting())];
    }

    public override BasePriorityRule Clone() => new CompositePriorityRule { mode = mode, conditions = [.. conditions.Select(condition => condition.Clone())] };

    public override BasePriorityRulePreset ToPreset() => new CompositeRulePreset { Mode = mode.ToString(), Conditions = [.. conditions.Select(condition => condition.ToPreset())] };

    public override bool Matches(Pawn? p)
    {
        if (p == null || HasNullDef)
        {
            return false;
        }

        // An empty group neither holds nor fails: it is left out.
        var live = conditions.Where(condition => condition is not CompositePriorityRule { HasConditions: false });

        return mode == CompositeMode.All ? live.All(condition => condition.Matches(p)) : live.Any(condition => condition.Matches(p));
    }

    // A condition with a lost def makes the composite one; an empty group has none to lose.
    private static bool HasLostDef(BasePriorityRule condition) => condition switch
    {
        CompositePriorityRule group => group.HasConditions && group.HasNullDef,
        _ => condition is not { HasNullDef: false }
    };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref mode, "mode", CompositeMode.All);
        Scribe_Collections.Look(ref conditions, "conditions", LookMode.Deep);

        // A node nothing was written leaves the list null; the composite is empty then.
        conditions ??= [];
    }

    public override bool IsDuplicate(BasePriorityRule other) => other is CompositePriorityRule composite && mode == composite.mode
        && conditions.Count == composite.conditions.Count
        && conditions.Zip(composite.conditions, (first, second) => first.IsDuplicate(second)).All(same => same);

    // The first notice among the conditions.
    public override string? GetKindWarning(ThingDef animalDef) => conditions.Select(condition => condition.GetKindWarning(animalDef)).FirstOrDefault(notice => notice != null);

    public void SetMode(CompositeMode value)
    {
        mode = value;
        SettingsChangeTracker.Raise();
    }

    /// <summary>
    /// The composite without its empty groups and its groups left with one condition: a nested group that lost
    /// everything leaves its parent, one left with a single condition gives it instead. This one stays a group
    /// whatever it is left with — it is the one being edited.
    /// </summary>
    public CompositePriorityRule Simplify()
    {
        conditions = [.. conditions.SelectMany(Simplified)];

        return this;
    }

    private static IEnumerable<BasePriorityRule> Simplified(BasePriorityRule condition)
    {
        if (condition is not CompositePriorityRule group)
        {
            yield return condition;
            yield break;
        }

        group.Simplify();

        // Nothing, the one condition, or the group itself: whichever the group was reduced to.
        if (group.conditions.Count > 1)
        {
            yield return group;
            yield break;
        }

        foreach (var child in group.conditions)
        {
            yield return child;
        }
    }
}
