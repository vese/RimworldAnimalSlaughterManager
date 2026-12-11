using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The condition of one disease: whether the animal has it.</summary>
public sealed class DiseaseCondition : SpecialRuleCondition
{
    public bool has = true;
    public HediffDef? disease;

    public DiseaseCondition()
    {
    }

    public DiseaseCondition(DiseaseConditionPreset preset)
    {
        has = preset.Has;
        disease = (HediffDef?)GenDefDatabase.GetDef(typeof(HediffDef), preset.Disease, false);
    }

    public override bool HasNullDef => disease == null;

    public override string Label => (has ? ASMKeys.CondHas : ASMKeys.CondMissing).Translate(DiseaseLabels.Of(disease));

    public override bool Matches(Pawn? pawn) => disease != null && (pawn?.health?.hediffSet?.HasHediff(disease) ?? false) == has;

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialRuleCondition Clone() => new DiseaseCondition { has = has, disease = disease };

    public override SpecialRuleConditionPreset ToPreset() => new DiseaseConditionPreset { Has = has, Disease = disease?.defName };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref disease, "disease");
    }
}
