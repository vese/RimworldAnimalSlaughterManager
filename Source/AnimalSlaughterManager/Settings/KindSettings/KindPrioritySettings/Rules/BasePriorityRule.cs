using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

public abstract class BasePriorityRule : IExposable
{
    /// <summary>
    /// True when a def this rule references failed to resolve on load (its mod is disabled); such entries are no-ops
    /// and get pruned.
    /// </summary>
    public virtual bool HasNullDef { get; } = false;

    /// <summary>The rule's preset model.</summary>
    public abstract BasePriorityRulePreset ToPreset();

    public abstract string Label { get; }

    /// <summary>
    /// The color the rule's row draws the label in. White — the row's own color — unless the rule's kind knows its
    /// own: a rule of one Animal Traits System trait gives the trait's color, as the trait's name has it in the
    /// trait picker. The mod draws the label with it and knows nothing of what stands behind the color.
    /// </summary>
    public virtual Color LabelColor => Color.white;

    public abstract BasePriorityRule Clone();
    public abstract void ExposeData();

    /// <summary>
    /// The rule groups this rule takes part in; empty for a rule that is not validated. The context asks the rule for
    /// them and does the rest itself.
    /// </summary>
    public virtual IEnumerable<Type> RuleGroupTypes => Type.EmptyTypes;

    /// <summary>The validators this rule needs.</summary>
    public virtual IEnumerable<IRuleSetValidator> Validators => [];

    public abstract bool Matches(Pawn? p);

    /// <summary>True when the other rule is an identical duplicate; the rules a rule makes redundant are found by
    /// the closure of its group (<see cref="IRuleGroup"/>).</summary>
    public virtual bool IsDuplicate(BasePriorityRule other) => false;

    /// <summary>
    /// A notice for the rule's row about the kind; null when there is nothing to notice. A notice, not a validation
    /// problem: the rule stays in the list and keeps matching. Asked on every redraw of the row. Two cases, two texts:
    /// the rule cannot work for the kind's animals as they can be in this game, or every animal of the kind meets it —
    /// «without» a trait the kind is never given, a training level of a kind the game can't train.
    /// </summary>
    public virtual string? GetKindWarning(ThingDef animalDef) => null;

    /// <summary>
    /// What the rule can tell about itself for the tip over its label: a rule about one hediff tells the hediff's
    /// description — a trait's, with what it gives; null when the rule has nothing to tell beyond its label.
    /// Asked on every redraw of the row.
    /// </summary>
    public virtual string? GetInfoTip() => null;

    /// <summary>
    /// False when no animal of the kind can ever be what the rule tests for, by the game's own rules — the
    /// pregnancy for a kind whose animals never get pregnant. Such a rule is not offered for the kind's lists and is
    /// left out when a preset is applied to the kind; one already in a list, from a save, stays with its notice. A
    /// rule whose notice is about what can change — a trait the game may give an animal all the same — answers true.
    /// True without a kind: there is no kind to answer for.
    /// </summary>
    public virtual bool WorksForKind(ThingDef? animalDef) => true;

    /// <summary>
    /// Whether the rule belongs in the bucket's list — the pregnancy rule in the adult females' alone. A rule
    /// that does not belong is neither offered in the bucket's add menu, nor brought in by a preset applied to
    /// the bucket, nor pasted into it from another list's copy: the menu, the preset and the paste ask the rule
    /// the same question. Of the bucket alone, so it is answered without a kind too; of the kind the rule is
    /// asked apart (<see cref="WorksForKind"/>).
    /// </summary>
    public virtual bool IsSuitableFor(RuleBucket bucket) => true;

    /// <summary>
    /// The width of the rule's own field in its row — a number the rule keeps and the player edits in the row
    /// itself; zero when the rule has none. The row asks the rule before it is laid out: the field stands left
    /// of the row's icons, the label takes what is left of the row.
    /// </summary>
    public virtual float GetRowFieldWidth() => 0f;

    /// <summary>
    /// Draws the rule's own field in the rectangle the row gives it — <see cref="GetRowFieldWidth"/> wide and as
    /// high as the row's button. The mod knows nothing of the number: the rule draws its field and takes the
    /// input itself. Drawn on every redraw of the row.
    /// </summary>
    public virtual void DrawRowField(Rect rect) { }

    public void ChangeVariant()
    {
        ChangeVariantInternal();
        SettingsChangeTracker.Raise();
    }

    protected virtual void ChangeVariantInternal() { }
}
