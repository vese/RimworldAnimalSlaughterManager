using System;
using Verse;

namespace ASM;

/// <summary>The dragon genome condition: whether the animal's kind carries the dragon genome — the genome Dragon
/// Genetics gives its hybrids, in either field of the kind's hybrid extension (<see cref="DragonGenomeHelper"/>).</summary>
public sealed class DragonGenomeCondition : SpecialListCondition
{
    public bool has = true;

    public DragonGenomeCondition()
    {
    }

    public DragonGenomeCondition(DragonGenomeConditionPreset preset)
    {
        has = preset.Has;
    }

    public override string Label => has ? ASMKeys.CondDragonGenomeHas.Translate() : ASMKeys.CondDragonGenomeMissing.Translate();

    public override bool Matches(Pawn? pawn) => pawn != null && DragonGenomeHelper.IsDragonGenomeKind(pawn.def) == has;

    // Both variants carry the notice: in a kind without the dragon genome «with» matches nothing and «without» everything.
    public override string? GetKindWarning(ThingDef animalDef) =>
        WorksForKind(animalDef) ? null : ASMKeys.DragonGenomeImpossibleTip.Translate().Resolve();

    public override bool WorksForKind(ThingDef? animalDef) => DragonGenomeHelper.IsDragonGenomeKind(animalDef);

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new DragonGenomeCondition { has = has };

    public override SpecialListConditionPreset ToPreset() => new DragonGenomeConditionPreset { Has = has };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
    }
}
