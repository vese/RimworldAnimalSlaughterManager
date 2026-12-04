using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

public class TraitPriorityRule : BasePriorityRule, ICoversRule<TraitPriorityRule>
{
    public bool has = true;
    public HediffDef? trait;

    public override bool HasNullDef => trait == null;

    public override string Label => (has ? ASMKeys.CondHas : ASMKeys.CondMissing).Translate(DefName(trait));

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
        trait = (Verse.HediffDef?)Verse.GenDefDatabase.GetDef(typeof(Verse.HediffDef), preset.Trait, false);
    }

    private static readonly Type[] traitSetTypes = [typeof(AnimalTraitSet)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new CoverageValidator<TraitPriorityRule, TraitPriorityRule>(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) =>
        other is TraitPriorityRule rule &&
        trait?.defName == rule.trait?.defName &&
        has == rule.has;

    public bool Covers(TraitPriorityRule other) =>
        trait?.defName == other.trait?.defName &&
        has == other.has;

    protected override void ChangeVariantInternal() => has = !has;

    private static string DefName(Def? d) => d == null ? RulesConstants.MissingLabel : d.LabelCap.ToString();

    public override bool Matches(Pawn? p) => trait != null && p.HasTrait(trait) == has;

    public override string? GetKindWarning(ThingDef animalDef) => TraitDisplay.GetNotApplicableTip(trait, animalDef);

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref trait, "trait");
    }
}
