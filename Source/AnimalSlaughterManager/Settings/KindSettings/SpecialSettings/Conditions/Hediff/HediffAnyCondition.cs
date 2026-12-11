using System;
using Verse;

namespace ASM;

/// <summary>
/// The condition of any hediff of a group — an injury, an implant: whether the animal carries at least one.
/// Effects have no condition of this shape: they share no single axis.
/// </summary>
public sealed class HediffAnyCondition : SpecialListCondition
{
    public bool has = true;
    public HediffGroup group = HediffGroup.Injury;

    public HediffAnyCondition()
    {
    }

    public HediffAnyCondition(HediffAnyConditionPreset preset)
    {
        has = preset.Has;
        Enum.TryParse(preset.Group, out group);

        if (group is not (HediffGroup.Injury or HediffGroup.Implant))
        {
            group = HediffGroup.Injury;
        }
    }

    public override string Label => (has, group) switch
    {
        (true, HediffGroup.Injury) => ASMKeys.CondInjuryAnyHas.Translate(),
        (false, HediffGroup.Injury) => ASMKeys.CondInjuryAnyMissing.Translate(),
        (true, HediffGroup.Implant) => ASMKeys.CondImplantAnyHas.Translate(),
        (false, HediffGroup.Implant) => ASMKeys.CondImplantAnyMissing.Translate(),
        _ => throw new NotImplementedException(),
    };

    public override bool Matches(Pawn? pawn)
    {
        var carried = pawn?.health?.hediffSet?.hediffs;

        if (carried == null)
        {
            return !has;
        }

        foreach (var hediff in carried)
        {
            if (hediff.def.GetGroup() == group)
            {
                return has;
            }
        }

        return !has;
    }

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new HediffAnyCondition { has = has, group = group };

    public override SpecialListConditionPreset ToPreset() => new HediffAnyConditionPreset { Has = has, Group = group.ToString() };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Values.Look(ref group, "group", HediffGroup.Injury);
    }
}
