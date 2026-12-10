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

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
    }

    private static readonly Type[] traitSetTypes = [typeof(PregnancyRuleGroup)];

    // Only adult females get pregnant, so a special rule with this condition is about them alone: adult is its only
    // age group and female its only sex — as in the priority lists, where only the adult-female bucket holds it.
    private static readonly AgeScope[] adultScopes = [AgeScope.Adult];
    private static readonly GenderScope[] femaleScopes = [GenderScope.Female];

    public override IReadOnlyList<AgeScope> AgeScopes => adultScopes;

    public override IReadOnlyList<GenderScope> GenderScopes => femaleScopes;

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is PregnancyPriorityRule rule && has == rule.has;

    protected override void ChangeVariantInternal() => has = !has;
}
