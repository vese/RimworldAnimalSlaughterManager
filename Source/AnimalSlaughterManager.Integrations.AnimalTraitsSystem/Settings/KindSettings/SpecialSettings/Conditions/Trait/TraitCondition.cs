using RimWorld;
using System;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>The condition of one Animal Traits System trait: whether the animal has it.</summary>
public sealed class TraitCondition : SpecialListCondition
{
    public bool has = true;
    public HediffDef? trait;

    public TraitCondition()
    {
    }

    public TraitCondition(TraitConditionPreset preset)
    {
        has = preset.Has;
        trait = preset.Trait == null ? null : (HediffDef?)GenDefDatabase.GetDef(typeof(HediffDef), preset.Trait, false);
    }

    public override bool HasNullDef => trait == null;

    public override string Label => (has ? ASMKeys.CondHasTrait : ASMKeys.CondNoTrait).Translate(NameOf(trait));

    // The trait's description with what it gives — the tip the trait table shows over the trait's name; nothing
    // to tell for a def that did not load.
    public override string? GetInfoTip() => trait == null ? null : TraitDisplay.GetTip(trait);

    // The whole label — «has» or «missing» and the trait's name — takes the trait's color, green or red by benefit,
    // as the trait's name has it in the picker.
    public override Color LabelColor => TraitDisplay.GetColor(trait);

    public override bool Matches(Pawn? pawn) => trait != null && pawn.HasTrait(trait) == has;

    public override string? GetKindWarning(ThingDef animalDef) => TraitDisplay.GetNotApplicableTip(trait, animalDef, has);

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new TraitCondition { has = has, trait = trait };

    public override SpecialListConditionPreset ToPreset() => new TraitConditionPreset { Has = has, Trait = trait?.defName };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref trait, "trait");
    }

    private static string NameOf(Def? def) => def == null ? ConditionConstants.MissingLabel : def.LabelCap.ToString();
}
