using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>The condition of any disease: whether the animal is sick by the vanilla criterion, the one the trade and caravan UI marks animals with.</summary>
public sealed class DiseaseAnyCondition : SpecialRuleCondition
{
    public bool has = true;

    public DiseaseAnyCondition()
    {
    }

    public DiseaseAnyCondition(DiseaseAnyConditionPreset preset)
    {
        has = preset.Has;
    }

    public override string Label => has ? ASMKeys.CondDiseaseAnyHas.Translate() : ASMKeys.CondDiseaseAnyMissing.Translate();

    public override bool Matches(Pawn? pawn) => (pawn?.health?.hediffSet?.AnyHediffMakesSickThought == true) == has;

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialRuleCondition Clone() => new DiseaseAnyCondition { has = has };

    public override SpecialRuleConditionPreset ToPreset() => new DiseaseAnyConditionPreset { Has = has };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
    }
}
