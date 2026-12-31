using System;
using System.Collections.Generic;
using UnityEngine;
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
    /// The color the rule's row draws the label in. White — the row's own color — unless the condition's kind knows
    /// its own: a condition of one Animal Traits System trait gives the trait's color, as the trait's name has it in
    /// the trait picker. The mod draws the label with it and knows nothing of what stands behind the color.
    /// </summary>
    public virtual Color LabelColor => Color.white;

    /// <summary>
    /// The age groups a special rule can take with this condition: the rule's age menu offers these alone, and a rule
    /// of another age group gets the widest of them (ConditionSpecialRule.FitScope).
    /// </summary>
    public virtual IReadOnlyList<AgeScope> AgeScopes => ConditionConstants.AnyAgeScope;

    /// <summary>The sexes a special rule can take with this condition — see AgeScopes.</summary>
    public virtual IReadOnlyList<GenderScope> GenderScopes => ConditionConstants.AnyGenderScope;

    public abstract bool Matches(Pawn? pawn);

    /// <summary>
    /// A notice for the rule's row about the kind; null when there is nothing to notice. A notice, not a validation
    /// problem: the rule stays in the list and keeps matching. Two cases, two texts: the condition cannot work for the
    /// kind's animals as they can be in this game, or every animal of the kind meets it — «without» a trait the kind
    /// is never given, a training level of a kind the game can't train.
    /// </summary>
    public virtual string? GetKindWarning(ThingDef animalDef) => null;

    /// <summary>
    /// What the condition can tell about itself for the tip over the rule's label: a condition about one hediff tells
    /// the hediff's description — a trait's, with what it gives; null when there is nothing to tell beyond the label.
    /// Asked on every redraw of the row.
    /// </summary>
    public virtual string? GetInfoTip() => null;

    /// <summary>
    /// False when no animal of the kind can ever be what the condition tests for, by the game's own rules — the
    /// pregnancy for a kind whose animals never get pregnant. Such a condition is not offered for the kind and its
    /// rule is left out when a preset is applied to the kind; a rule already in a list, from a save, stays with its
    /// notice. A condition whose notice is about what can change — a trait the game may give an animal all the
    /// same — answers true. True without a kind: there is no kind to answer for.
    /// </summary>
    public virtual bool WorksForKind(ThingDef? animalDef) => true;
    /// <summary>
    /// Why the condition leaves a rule a single age group or a single sex — the tooltip over the rule's disabled age
    /// and sex buttons; null when there is nothing to say.
    /// </summary>
    public virtual string? ScopeTip => null;

    /// <summary>
    /// The width of the condition's own field in the rule's row — a number the condition keeps and the player edits
    /// in the row itself; zero when the condition has none. The row asks the condition before its label is laid out:
    /// the field stands right of the label, the label takes what is left of it.
    /// </summary>
    public virtual float GetRowFieldWidth() => 0f;

    /// <summary>
    /// Draws the condition's own field in the rectangle the row gives it — <see cref="GetRowFieldWidth"/> wide and as
    /// high as the row's button. The mod knows nothing of the number: the condition draws its field and takes the
    /// input itself. Drawn on every redraw of the row.
    /// </summary>
    public virtual void DrawRowField(Rect rect) { }

    /// <summary>
    /// False when the condition has no variant: a click on the rule's label changes nothing, and the label's tip has no
    /// line about the click. True unless the condition says otherwise.
    /// </summary>
    public virtual bool HasVariant => true;

    /// <summary>
    /// True when the condition goes to the protection list alone: no menu offers it for the force-cull list, and a
    /// force-cull rule of it — from a file made by hand or from a save of another build — is left out when the list is
    /// read (SpecialRulesSet.RemoveProtectOnlyRules). False unless the condition says otherwise.
    /// </summary>
    public virtual bool IsProtectOnly => false;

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
