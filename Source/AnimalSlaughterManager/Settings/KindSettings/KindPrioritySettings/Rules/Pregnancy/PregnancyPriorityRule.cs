using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

public class PregnancyPriorityRule : BasePriorityRule
{
    public bool has = true;

    public override string Label => has ? ASMKeys.CondPregnantHas.Translate() : ASMKeys.CondPregnantMissing.Translate();

    public override BasePriorityRule Clone() => new PregnancyPriorityRule() { has = has };

    public override BasePriorityRulePreset ToPreset() => new PregnancyRulePreset { Has = has };

    public PregnancyPriorityRule()
    {
    }

    public PregnancyPriorityRule(PregnancyRulePreset preset)
    {
        has = preset.Has;
    }


    public override bool Matches(Pawn? p) => PregnancyAndEggUtility.IsPregnantOrCarryingEgg(p) == has;

    // Both variants carry the notice: in a kind that cannot get pregnant «pregnant» matches nothing and «not
    // pregnant» everything.
    public override string? GetKindWarning(ThingDef animalDef) =>
        WorksForKind(animalDef) ? null : ASMKeys.PregnancyImpossibleTip.Translate().Resolve();

    public override bool WorksForKind(ThingDef? animalDef) => KindSexHelper.CanGetPregnant(animalDef);

    // Only the adult females' list holds the rule: the add menu of a list, a preset applied to it and another
    // list's copy pasted into it ask this alike.
    public override bool IsSuitableFor(RuleBucket bucket) => bucket == RuleBucket.AdultFemale;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
    }

    private static readonly Type[] traitSetTypes = [typeof(PregnancyRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is PregnancyPriorityRule rule && has == rule.has;

    protected override void ChangeVariantInternal() => has = !has;
}
