using Verse;

namespace ASM;

/// <summary>
/// The condition of one hediff that is not a disease — an injury, an implant, an effect: whether the animal
/// carries it. Diseases have conditions of their own, by the vanilla criterion.
/// </summary>
public sealed class HediffCondition : SpecialListCondition
{
    public bool has = true;
    public HediffDef? hediff;

    public HediffCondition()
    {
    }

    public HediffCondition(HediffConditionPreset preset)
    {
        has = preset.Has;
        hediff = (HediffDef?)GenDefDatabase.GetDef(typeof(HediffDef), preset.Hediff, false);
    }

    public override bool HasNullDef => hediff == null;

    public override string Label => (has ? ASMKeys.CondHas : ASMKeys.CondMissing).Translate(HediffGroupLabels.Get(hediff));

    public override bool Matches(Pawn? pawn) => hediff != null && (pawn?.health?.hediffSet?.HasHediff(hediff) ?? false) == has;

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new HediffCondition { has = has, hediff = hediff };

    public override SpecialListConditionPreset ToPreset() => new HediffConditionPreset { Has = has, Hediff = hediff?.defName };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref hediff, "hediff");
    }
}
