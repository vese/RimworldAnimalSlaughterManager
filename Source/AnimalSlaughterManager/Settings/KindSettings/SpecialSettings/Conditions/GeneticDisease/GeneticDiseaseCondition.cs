using System;
using Verse;

namespace ASM;

/// <summary>The genetic disease condition: whether the animal carries one of the four genetic diseases of Vanilla Genetics Expanded.</summary>
public sealed class GeneticDiseaseCondition : SpecialListCondition
{
    public bool has = true;

    public GeneticDiseaseCondition()
    {
    }

    public GeneticDiseaseCondition(GeneticDiseaseConditionPreset preset)
    {
        has = preset.Has;
    }

    public override string Label => has ? ASMKeys.CondGeneticDiseaseHas.Translate() : ASMKeys.CondGeneticDiseaseMissing.Translate();

    public override bool Matches(Pawn? pawn) => GeneticDiseaseHelper.HasGeneticDisease(pawn) == has;

    // Both variants carry the notice: in a kind that never gets a genetic disease «has» matches nothing and «has not» everything.
    public override string? GetKindWarning(ThingDef animalDef) =>
        WorksForKind(animalDef) ? null : ASMKeys.GeneticDiseaseImpossibleTip.Translate().Resolve();

    public override bool WorksForKind(ThingDef? animalDef) => GeneticDiseaseHelper.CanGetGeneticDiseases(animalDef);

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new GeneticDiseaseCondition { has = has };

    public override SpecialListConditionPreset ToPreset() => new GeneticDiseaseConditionPreset { Has = has };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
    }
}
