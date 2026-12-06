using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// A special rule whose test is a condition (SpecialListCondition — a rule of the special lists' own), narrowed to an
/// age group and a sex. The conditions come from the registered condition sources (IConditionOptionsSource).
/// </summary>
public abstract class ConditionSpecialRule : ISpecialRule, IExposable
{
    public SpecialListCondition? condition;
    public AgeScope ageScope = AgeScope.Both;
    public GenderScope genderScope = GenderScope.Any;

    /// <summary>
    /// A new rule of the list for the condition — protection or force-cull — with the widest age group and sex the
    /// condition takes (FitScope).
    /// </summary>
    public static ConditionSpecialRule For(SpecialListKind list, SpecialListCondition condition)
    {
        ConditionSpecialRule rule = list == SpecialListKind.Protect
            ? new ConditionProtectRule { condition = condition }
            : new ConditionCullRule { condition = condition };
        rule.FitScope();
        return rule;
    }

    /// <summary>
    /// True when the condition did not read — a save of another build names a class this one does not know — or a def
    /// it names failed to resolve; the rule is dropped then.
    /// </summary>
    public bool HasNullDef => condition is null || condition.HasNullDef;

    /// <summary>The condition's label.</summary>
    public string Label => condition?.Label ?? ConditionConstants.MissingLabel;

    public bool Matches(Pawn? pawn) =>
        pawn != null
        && condition is { HasNullDef: false }
        && ageScope.Matches(pawn)
        && genderScope.Matches(pawn)
        && condition.Matches(pawn);

    /// <summary>
    /// The notice for the rule's row when the rule cannot work for the kind's animals as they can be in this game;
    /// null when there is nothing to notice. A sexed scope for a kind without sexes comes first — such a rule
    /// matches none of its animals — then the condition's own notice (SpecialListCondition.GetKindWarning).
    /// </summary>
    public string? GetKindWarning(ThingDef animalDef)
    {
        var sexNotice = genderScope != GenderScope.Any && KindSex.IsSexless(animalDef)
            ? ASMKeys.GenderScopeSexlessTip.Translate().Resolve()
            : null;
        var conditionNotice = condition?.GetKindWarning(animalDef);

        if (sexNotice == null)
        {
            return conditionNotice;
        }

        return conditionNotice == null ? sexNotice : sexNotice + "\n\n" + conditionNotice;
    }

    /// <summary>
    /// The tooltip of the rule's age and sex buttons when the condition leaves them a single variant; null when the
    /// condition says nothing about it (SpecialListCondition.ScopeTip).
    /// </summary>
    public string? ScopeTip => condition?.ScopeTip;

    /// <summary>
    /// The age groups the rule can take — those its condition allows (SpecialListCondition.AgeScopes); the row's age
    /// menu offers these alone. A condition that takes none is as one that takes every: all the groups there are,
    /// the widest first.
    /// </summary>
    public IReadOnlyList<AgeScope> AgeScopes => condition?.AgeScopes is { Count: > 0 } ages ? ages : ConditionConstants.AnyAgeScope;

    /// <summary>The sexes the rule can take — see AgeScopes.</summary>
    public IReadOnlyList<GenderScope> GenderScopes => condition?.GenderScopes is { Count: > 0 } sexes ? sexes : ConditionConstants.AnyGenderScope;

    /// <summary>
    /// Replaces the age group and the sex the condition does not take with the widest it does — the first of its
    /// lists. A new rule gets its scope so, as does a rule that got one from elsewhere: a replaced condition, a save,
    /// a preset. Returns whether anything changed.
    /// </summary>
    public bool FitScope()
    {
        var changed = false;
        if (!AgeScopes.Contains(ageScope))
        {
            ageScope = AgeScopes[0];
            changed = true;
        }
        if (!GenderScopes.Contains(genderScope))
        {
            genderScope = GenderScopes[0];
            changed = true;
        }
        return changed;
    }

    /// <summary>
    /// The rules that take this one's place with the given conditions: a copy of this rule for each condition, with
    /// the age group and the sex this rule has where the condition takes them (FitScope). This rule itself stays as
    /// it is.
    /// </summary>
    public IEnumerable<ConditionSpecialRule> WithConditions(IReadOnlyList<SpecialListCondition> conditions)
    {
        foreach (var condition in conditions)
        {
            var copy = (ConditionSpecialRule)Copy();
            copy.condition = condition;
            copy.FitScope();
            yield return copy;
        }
    }

    public abstract ISpecialRule Copy();
    public abstract BaseSpecialRulePreset ToPreset();

    public void SetAgeScope(AgeScope value)
    {
        ageScope = value;
        SettingsChangeTracker.Raise();
    }

    public void SetGenderScope(GenderScope value)
    {
        genderScope = value;
        SettingsChangeTracker.Raise();
    }

    public virtual void ExposeData()
    {
        // A condition of a class this build does not know — a save of another build — does not read: the rule is left
        // without its condition and is dropped with the rest of the unread (SpecialRulesSet).
        Scribe_Deep.Look(ref condition, "condition");
        Scribe_Values.Look(ref ageScope, "ageScope", AgeScope.Both);
        Scribe_Values.Look(ref genderScope, "genderScope", GenderScope.Any);
    }
}
