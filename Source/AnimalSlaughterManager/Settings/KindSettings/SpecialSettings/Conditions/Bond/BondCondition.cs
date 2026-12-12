using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>The bond condition: whether the animal is bonded to a pawn.</summary>
public sealed class BondCondition : SpecialListCondition
{
    public bool has = true;

    public BondCondition()
    {
    }

    public BondCondition(BondConditionPreset preset)
    {
        has = preset.Has;
    }

    public override string Label => has ? ASMKeys.CondBondHas.Translate() : ASMKeys.CondBondMissing.Translate();

    public override bool Matches(Pawn? pawn) => (pawn?.relations?.GetDirectRelationsCount(PawnRelationDefOf.Bond) ?? 0) > 0 == has;

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new BondCondition { has = has };

    public override SpecialListConditionPreset ToPreset() => new BondConditionPreset { Has = has };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
    }
}
