using System;
using Verse;

namespace ASM;

/// <summary>
/// A special rule whose test is a condition of the priority lists — any BasePriorityRule — narrowed to an age group
/// and a sex. The conditions come from the same sources as the priority lists' add menu, so whatever the lists offer
/// is a special rule too. The condition is scribed by its class.
/// </summary>
public abstract class ConditionSpecialRule : ISpecialRule, IExposable
{
    public BasePriorityRule? condition;
    public AgeScope ageScope = AgeScope.Both;
    public GenderScope genderScope = GenderScope.Any;

    public bool HasNullDef => condition is null || condition.HasNullDef;

    /// <summary>The condition's label.</summary>
    public string Label => condition?.Label ?? RulesConstants.MissingLabel;

    public bool Matches(Pawn? pawn) =>
        pawn != null
        && condition is { HasNullDef: false }
        && ageScope.Matches(pawn)
        && genderScope.Matches(pawn)
        && condition.Matches(pawn);

    /// <summary>
    /// The notice for the rule's row when the condition cannot work for the kind's animals as they can be in this
    /// game; null when there is nothing to notice — the condition's own notice (BasePriorityRule.GetKindWarning).
    /// </summary>
    public string? GetKindWarning(ThingDef animalDef) => condition?.GetKindWarning(animalDef);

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
        Scribe_Deep.Look(ref condition, "condition");
        Scribe_Values.Look(ref ageScope, "ageScope", AgeScope.Both);
        Scribe_Values.Look(ref genderScope, "genderScope", GenderScope.Any);
    }
}
