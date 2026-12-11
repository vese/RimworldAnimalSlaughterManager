using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// A condition made of other conditions of the special lists, combined by «all» or by «any one». It is a condition
/// of the lists like its parts — a special rule holds it as its condition, saves it and writes it to a preset the
/// same way — but the add menu of the conditions does not offer it: it is made in the editor of the special rules
/// (Dialog_CompositeCondition).
/// </summary>
public sealed class CompositeCondition : SpecialListCondition
{
    public CompositeMode mode = CompositeMode.All;
    public List<SpecialListCondition> conditions = [];

    // Without a condition to test, or with one whose def is gone, the composite is a missing def: nothing can match
    // it. An empty group is neither: it means nothing.
    public override bool HasNullDef => !HasConditions || conditions.Any(HasLostDef);

    // The conditions joined by the mode, a nested composite in parentheses.
    public override string Label => conditions.Count == 0
        ? ConditionConstants.MissingLabel
        : string.Join(Separator, conditions.Select(condition => condition is CompositeCondition nested ? $"({nested.Label})" : condition.Label));

    /// <summary>What a row shows instead of the whole expression: the mode and how many conditions there are.</summary>
    public string ShortLabel => (mode == CompositeMode.All ? ASMKeys.CompositeAllShort : ASMKeys.CompositeAnyShort).Translate(conditions.Count);

    /// <summary>The conditions there are to test, a nested group's counted in: an empty group counts for nothing.</summary>
    public int LeafCount => conditions.Sum(condition => condition is CompositeCondition group ? group.LeafCount : 1);

    public bool HasConditions => LeafCount > 0;

    // The word is spaced here, not in the translation: the conditions read as one phrase in every language.
    private string Separator => $" {(mode == CompositeMode.All ? ASMKeys.CompositeAnd : ASMKeys.CompositeOr).Translate()} ";

    // The age groups and the sexes a rule can take with this composite: with «all» every condition's scope must let
    // the animal in, with «any one» some condition's. A condition that narrows nothing — an empty list of scopes, a
    // group without conditions — takes every scope. The variants keep the order of the widest list.
    public override IReadOnlyList<AgeScope> AgeScopes => Scoped(ConditionConstants.AnyAgeScope, condition => condition.AgeScopes);

    public override IReadOnlyList<GenderScope> GenderScopes => Scoped(ConditionConstants.AnyGenderScope, condition => condition.GenderScopes);

    // Why the rule's age or sex menu is short: what the first condition that narrows says of it.
    public override string? ScopeTip => Leaves().Select(condition => condition.ScopeTip).FirstOrDefault(tip => tip != null);

    public CompositeCondition()
    {
    }

    public CompositeCondition(CompositeConditionPreset preset)
    {
        Enum.TryParse(preset.Mode, out mode);
        conditions = [.. preset.Conditions.Select(dto => dto.ToCondition())];
    }

    public override SpecialListCondition Clone() => new CompositeCondition { mode = mode, conditions = [.. conditions.Select(condition => condition.Clone())] };

    public override SpecialListConditionPreset ToPreset() => new CompositeConditionPreset { Mode = mode.ToString(), Conditions = [.. conditions.Select(condition => condition.ToPreset())] };

    public override bool Matches(Pawn? pawn)
    {
        if (pawn == null || HasNullDef)
        {
            return false;
        }

        // An empty group neither holds nor fails: it is left out.
        var live = conditions.Where(condition => condition is not CompositeCondition { HasConditions: false });

        return mode == CompositeMode.All ? live.All(condition => condition.Matches(pawn)) : live.Any(condition => condition.Matches(pawn));
    }

    // The conditions to test, a nested group's among them; an empty group holds none.
    private IEnumerable<SpecialListCondition> Leaves() => conditions.SelectMany(condition => condition is CompositeCondition group ? group.Leaves() : [condition]);

    private IReadOnlyList<T> Scoped<T>(T[] every, Func<SpecialListCondition, IReadOnlyList<T>> scopeOf) where T : struct, Enum
    {
        var scopes = new HashSet<T>(mode == CompositeMode.All ? every : Enumerable.Empty<T>());

        foreach (var condition in conditions)
        {
            var scope = scopeOf(condition) is { Count: > 0 } own ? own : every;

            if (mode == CompositeMode.All)
            {
                scopes.IntersectWith(scope);
            }
            else
            {
                scopes.UnionWith(scope);
            }
        }

        // A composite in the «any one» mode with nothing to test takes every scope, as one with no condition at all.
        if (mode == CompositeMode.Any && scopes.Count == 0)
        {
            return every;
        }

        return [.. every.Where(scopes.Contains)];
    }

    // A condition with a lost def makes the composite one; an empty group has none to lose.
    private static bool HasLostDef(SpecialListCondition condition) => condition switch
    {
        CompositeCondition group => group.HasConditions && group.HasNullDef,
        _ => condition is not { HasNullDef: false },
    };

    // The first notice among the conditions.
    public override string? GetKindWarning(ThingDef animalDef) => conditions.Select(condition => condition.GetKindWarning(animalDef)).FirstOrDefault(notice => notice != null);

    public void SetMode(CompositeMode value)
    {
        mode = value;
        SettingsChangeTracker.Raise();
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref mode, "mode", CompositeMode.All);
        Scribe_Collections.Look(ref conditions, "conditions", LookMode.Deep);

        // A node nothing was written leaves the list null; the composite is empty then.
        conditions ??= [];
    }

    /// <summary>
    /// The composite without its empty groups and its groups left with one condition: a nested group that lost
    /// everything leaves its parent, one left with a single condition gives it instead. This one stays a group
    /// whatever it is left with — it is the one being edited.
    /// </summary>
    public CompositeCondition Simplify()
    {
        conditions = [.. conditions.SelectMany(Simplified)];

        return this;
    }

    private static IEnumerable<SpecialListCondition> Simplified(SpecialListCondition condition)
    {
        if (condition is not CompositeCondition group)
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
