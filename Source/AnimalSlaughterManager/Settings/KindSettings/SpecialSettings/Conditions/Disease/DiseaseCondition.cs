using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The condition of one disease: whether the animal has it.</summary>
public sealed class DiseaseCondition : SpecialListCondition
{
    public bool has = true;
    public HediffDef? disease;

    public DiseaseCondition()
    {
    }

    public DiseaseCondition(DiseaseConditionPreset preset)
    {
        has = preset.Has;
        disease = preset.Disease == null ? null : (HediffDef?)GenDefDatabase.GetDef(typeof(HediffDef), preset.Disease, false);
    }

    public override bool HasNullDef => disease == null;

    public override string Label => (has ? ASMKeys.CondHasDisease : ASMKeys.CondNoDisease).Translate(DiseaseLabel(disease));

    // The disease's description as the game gives it; nothing to tell for a def that did not load or has none.
    public override string? GetInfoTip() => disease?.Description is { Length: > 0 } description ? description : null;

    public override bool Matches(Pawn? pawn) => disease != null && (pawn?.health?.hediffSet?.HasHediff(disease) ?? false) == has;

    // A disease the game brings to no animal of the kind — the notice of the row, as for an implant the game lets not be
    // given to the kind and as the rule by the same disease.
    public override string? GetKindWarning(ThingDef animalDef) =>
        HediffApplicabilityHelper.GetReport(disease, animalDef).Accepted ? null : ASMKeys.DiseaseNotApplicableTip.Translate().Resolve();

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new DiseaseCondition { has = has, disease = disease };

    public override SpecialListConditionPreset ToPreset() => new DiseaseConditionPreset { Has = has, Disease = disease?.defName };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref disease, "disease");
    }

    // If multiple disease defs share the same label, append the defName for disambiguation.
    private static string DiseaseLabel(HediffDef? disease)
    {
        if (disease == null)
        {
            return ConditionConstants.MissingLabel;
        }
        var label = disease.LabelCap.ToString();
        bool dup = false;
        foreach (var other in DefDatabase<HediffDef>.AllDefs)
        {
            if (other != disease && other.makesSickThought && other.LabelCap.ToString() == label)
            {
                dup = true;
                break;
            }
        }
        return dup ? $"{label} ({disease.defName})" : label;
    }
}
