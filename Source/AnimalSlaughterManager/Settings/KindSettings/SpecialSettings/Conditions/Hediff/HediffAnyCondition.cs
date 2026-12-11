using System;
using Verse;

namespace ASM;

/// <summary>
/// The condition of any hediff of a kind — a wound that still heals, a lasting injury (a scar or a body part
/// that is gone), an implant: whether the animal carries at least one. Effects have no condition of this shape:
/// they share no single axis.
/// </summary>
public sealed class HediffAnyCondition : SpecialListCondition
{
    public bool has = true;
    public HediffAnyConditionKind kind = HediffAnyConditionKind.Injury;

    public HediffAnyCondition()
    {
    }

    public HediffAnyCondition(HediffAnyConditionPreset preset)
    {
        has = preset.Has;
        Enum.TryParse(preset.Kind, out kind);

        if (kind is not (HediffAnyConditionKind.Injury or HediffAnyConditionKind.LastingInjury or HediffAnyConditionKind.Implant))
        {
            kind = HediffAnyConditionKind.Injury;
        }
    }

    public override string Label => (has, kind) switch
    {
        (true, HediffAnyConditionKind.Injury) => ASMKeys.CondInjuryAnyHas.Translate(),
        (false, HediffAnyConditionKind.Injury) => ASMKeys.CondInjuryAnyMissing.Translate(),
        (true, HediffAnyConditionKind.LastingInjury) => ASMKeys.CondInjuryLastingHas.Translate(),
        (false, HediffAnyConditionKind.LastingInjury) => ASMKeys.CondInjuryLastingMissing.Translate(),
        (true, HediffAnyConditionKind.Implant) => ASMKeys.CondImplantAnyHas.Translate(),
        (false, HediffAnyConditionKind.Implant) => ASMKeys.CondImplantAnyMissing.Translate(),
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
            if (Counts(hediff))
            {
                return has;
            }
        }

        return !has;
    }

    // Whether the hediff is one the condition counts: an implant, or an injury in the condition's state.
    private bool Counts(Hediff hediff) => kind switch
    {
        HediffAnyConditionKind.Injury => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Injury && !IsLasting(hediff),
        HediffAnyConditionKind.LastingInjury => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Injury && IsLasting(hediff),
        _ => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Implant,
    };

    // A lasting injury stays for good: a scar — an injury that became permanent — or a body part that is gone.
    private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart || hediff.IsPermanent();

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new HediffAnyCondition { has = has, kind = kind };

    public override SpecialListConditionPreset ToPreset() => new HediffAnyConditionPreset { Has = has, Kind = kind.ToString() };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Values.Look(ref kind, "kind", HediffAnyConditionKind.Injury);
    }
}
