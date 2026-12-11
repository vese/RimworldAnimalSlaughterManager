using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// A condition of the special lists: the test of a rule by condition (ConditionSpecialRule), narrowed by the rule's
/// age group and sex. A condition is a rule of the special lists' own, independent of the rules of the priority
/// lists — the two coincide in what they test and share no code: every kind is a class of its own
/// (SpecialSettings/Conditions/, the ATS integration's), with a preset model (SpecialListConditionPreset). The add
/// menu takes the kinds from the registered IConditionOptionsSource.
/// </summary>
public abstract class SpecialListCondition : IExposable
{
    /// <summary>True when a def the condition references failed to resolve on load; the rule is dropped then.</summary>
    public virtual bool HasNullDef => false;

    public abstract string Label { get; }

    /// <summary>
    /// The age groups a special rule can take with this condition: the rule's age menu offers these alone, and a rule
    /// of another age group gets the widest of them (ConditionSpecialRule.FitScope).
    /// </summary>
    public virtual IReadOnlyList<AgeScope> AgeScopes => ConditionConstants.AnyAgeScope;

    /// <summary>The sexes a special rule can take with this condition — see AgeScopes.</summary>
    public virtual IReadOnlyList<GenderScope> GenderScopes => ConditionConstants.AnyGenderScope;

    public abstract bool Matches(Pawn? pawn);

    /// <summary>
    /// A notice for the rule's row when the condition cannot work for the kind's animals as they can be in this game;
    /// null when there is nothing to notice. A notice, not a validation problem: the rule stays in the list and keeps
    /// matching.
    /// </summary>
    public virtual string? GetKindWarning(ThingDef animalDef) => null;
    /// <summary>
    /// Why the condition leaves a rule a single age group or a single sex — the tooltip over the rule's disabled age
    /// and sex buttons; null when there is nothing to say.
    /// </summary>
    public virtual string? ScopeTip => null;

    /// <summary>Switches the condition to its other variant, if it has one.</summary>
    public void ChangeVariant()
    {
        ChangeVariantInternal();
        SettingsChangeTracker.Raise();
    }

    protected virtual void ChangeVariantInternal() { }

    public abstract SpecialListCondition Clone();

    /// <summary>The condition's preset model.</summary>
    public abstract SpecialListConditionPreset ToPreset();

    public abstract void ExposeData();
}
