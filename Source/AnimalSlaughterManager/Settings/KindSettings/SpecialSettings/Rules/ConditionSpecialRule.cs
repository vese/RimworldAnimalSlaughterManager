using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// A special rule whose test is a condition (SpecialRuleCondition — a rule of the special lists' own), narrowed to an
/// age group and a sex. The conditions come from the registered condition sources (IConditionOptionsSource).
/// </summary>
public abstract class ConditionSpecialRule : ISpecialRule, IExposable
{
    public SpecialRuleCondition? condition;
    public AgeScope ageScope = AgeScope.Both;
    public GenderScope genderScope = GenderScope.Any;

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
    /// The notice for the rule's row when the condition cannot work for the kind's animals as they can be in this
    /// game; null when there is nothing to notice — the condition's own notice (SpecialRuleCondition.GetKindWarning).
    /// </summary>
    public string? GetKindWarning(ThingDef animalDef) => condition?.GetKindWarning(animalDef);

    /// <summary>
    /// The age groups the rule can take — those its condition allows (SpecialRuleCondition.AgeScopes); the row's age
    /// menu offers these alone. Every group without a condition.
    /// </summary>
    public IReadOnlyList<AgeScope> AgeScopes => condition?.AgeScopes ?? ConditionConstants.AnyAgeScope;

    /// <summary>The sexes the rule can take — see AgeScopes.</summary>
    public IReadOnlyList<GenderScope> GenderScopes => condition?.GenderScopes ?? ConditionConstants.AnyGenderScope;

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
    public IEnumerable<ConditionSpecialRule> WithConditions(IReadOnlyList<SpecialRuleCondition> conditions)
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
#pragma warning disable CS0612, CS0618
        LegacySavedConditions.Look(ref condition, "condition");
#pragma warning restore CS0612, CS0618
        Scribe_Values.Look(ref ageScope, "ageScope", AgeScope.Both);
        Scribe_Values.Look(ref genderScope, "genderScope", GenderScope.Any);
    }
}
