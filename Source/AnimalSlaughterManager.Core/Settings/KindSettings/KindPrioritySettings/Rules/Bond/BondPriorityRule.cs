using System;
using System.Collections.Generic;

using RimWorld;
using Verse;

namespace ASM;

public class BondPriorityRule : BasePriorityRule
{
    public bool has = true;

    public override string Label => has ? ASMKeys.CondBondHas.Translate() : ASMKeys.CondBondMissing.Translate();

    public override BasePriorityRule Clone() => new BondPriorityRule() { has = has };

    public override string DtoName => "Bond";

    public override BasePriorityRulePreset ToPreset() => new BondRulePreset { Has = has };

    public BondPriorityRule()
    {
    }

    public BondPriorityRule(BondRulePreset preset)
    {
        has = preset.Has;
    }


    public override bool Matches(Pawn? p) => (p?.relations?.GetDirectRelationsCount(PawnRelationDefOf.Bond) ?? 0) > 0 == has;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
    }

    private static readonly Type[] traitSetTypes = [typeof(BondRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is BondPriorityRule rule && has == rule.has;

    protected override void ChangeVariantInternal() => has = !has;
}
