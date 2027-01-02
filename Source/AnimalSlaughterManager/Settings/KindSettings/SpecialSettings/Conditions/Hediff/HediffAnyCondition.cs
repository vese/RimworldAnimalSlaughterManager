using System;
using Verse;

namespace ASM;

/// <summary>
/// The condition of any hediff of a kind — a wound that still heals, a lasting injury (a scar or a body part
/// that is gone), an implant: whether the animal carries at least one. Beyond the injury and the implant the
/// condition follows the categories by the hediff's definition — an infection, a body part that is gone, an
/// addiction.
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

        if (kind is not (HediffAnyConditionKind.Injury or HediffAnyConditionKind.LastingInjury or HediffAnyConditionKind.Implant or HediffAnyConditionKind.Infection or HediffAnyConditionKind.MissingPart or HediffAnyConditionKind.Addiction))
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
        (true, HediffAnyConditionKind.Infection) => ASMKeys.CondInfectionHas.Translate(),
        (false, HediffAnyConditionKind.Infection) => ASMKeys.CondInfectionMissing.Translate(),
        (true, HediffAnyConditionKind.MissingPart) => ASMKeys.CondMissingPartHas.Translate(),
        (false, HediffAnyConditionKind.MissingPart) => ASMKeys.CondMissingPartMissing.Translate(),
        (true, HediffAnyConditionKind.Addiction) => ASMKeys.CondAddictionHas.Translate(),
        (false, HediffAnyConditionKind.Addiction) => ASMKeys.CondAddictionMissing.Translate(),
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

    // Whether the hediff is one the condition counts: an implant, an injury in the condition's state, or a hediff
    // of the condition's category by the marks of its definition.
    private bool Counts(Hediff hediff) => kind switch
    {
        HediffAnyConditionKind.Injury => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Injury && !IsLasting(hediff),
        HediffAnyConditionKind.LastingInjury => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Injury && IsLasting(hediff),
        HediffAnyConditionKind.MissingPart => hediff is Hediff_MissingPart,
        HediffAnyConditionKind.Infection => hediff.def.isInfection,
        HediffAnyConditionKind.Addiction => hediff.def.IsAddiction,
        _ => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Implant,
    };

    // A lasting injury stays for good: a scar — an injury that became permanent — or a body part that is gone.
    private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart || hediff.IsPermanent();

    // «Has / missing» of the category, then — once «has» is back — the next category, round the five of them. The
    // implant is outside the round: its click turns «has» alone.
    protected override void ChangeVariantInternal()
    {
        has = !has;

        if (!has || kind == HediffAnyConditionKind.Implant)
        {
            return;
        }

        kind = kind switch
        {
            HediffAnyConditionKind.Injury => HediffAnyConditionKind.LastingInjury,
            HediffAnyConditionKind.LastingInjury => HediffAnyConditionKind.Infection,
            HediffAnyConditionKind.Infection => HediffAnyConditionKind.MissingPart,
            HediffAnyConditionKind.MissingPart => HediffAnyConditionKind.Addiction,
            HediffAnyConditionKind.Addiction => HediffAnyConditionKind.Injury,
            _ => throw new NotImplementedException(),
        };
    }

    public override SpecialListCondition Clone() => new HediffAnyCondition { has = has, kind = kind };

    public override SpecialListConditionPreset ToPreset() => new HediffAnyConditionPreset { Has = has, Kind = kind.ToString() };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Values.Look(ref kind, "kind", HediffAnyConditionKind.Injury);
    }
}
