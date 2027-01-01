using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

public class TraitPriorityRule : BasePriorityRule
{
    public bool has = true;
    public HediffDef? trait;

    public override bool HasNullDef => trait == null;

    public override string Label => (has ? ATSKeys.CondHasTrait : ATSKeys.CondNoTrait).Translate(DefName(trait));

    // The trait's description with what it gives — the tip the trait table shows over the trait's name; nothing
    // to tell for a def that did not load.
    public override string? GetInfoTip() => trait == null ? null : TraitDisplay.GetTip(trait);

    public override BasePriorityRule Clone() => new TraitPriorityRule() { has = has, trait = trait };

    public override BasePriorityRulePreset ToPreset() => new PriorityTraitRulePreset
    {
        Has = has,
        Trait = trait?.defName
    };

    public TraitPriorityRule()
    {
    }

    public TraitPriorityRule(PriorityTraitRulePreset preset)
    {
        has = preset.Has;
        trait = preset.Trait == null ? null : (Verse.HediffDef?)Verse.GenDefDatabase.GetDef(typeof(Verse.HediffDef), preset.Trait, false);
    }

    private static readonly Type[] traitSetTypes = [typeof(AnimalTraitSet)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) =>
        other is TraitPriorityRule rule &&
        trait?.defName == rule.trait?.defName &&
        has == rule.has;

    protected override void ChangeVariantInternal() => has = !has;

    private static string DefName(Def? d) => d == null ? RulesConstants.MissingLabel : d.LabelCap.ToString();

    public override bool Matches(Pawn? p) => trait != null && p.HasTrait(trait) == has;

    public override string? GetKindWarning(ThingDef animalDef) => TraitDisplay.GetNotApplicableTip(trait, animalDef, has);

    // The whole label — «has» or «missing» and the trait's name — takes the trait's color, green or red by benefit,
    // as the trait's name has it in the picker.
    public override Color LabelColor => TraitDisplay.GetColor(trait);

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref trait, "trait");
    }
}
