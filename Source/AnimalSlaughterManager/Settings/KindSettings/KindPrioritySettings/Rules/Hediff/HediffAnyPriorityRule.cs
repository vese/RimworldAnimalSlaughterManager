using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// A rule by any hediff of a kind — a wound that still heals, a lasting injury (a scar or a body part that is
/// gone), an implant: the animal carries at least one, or none. Beyond the injury and the implant the rule
/// follows the categories by the hediff's definition — an infection, a body part that is gone, an addiction.
/// Diseases have their own rule of this shape.
/// </summary>
public class HediffAnyPriorityRule : BasePriorityRule
{
    public bool has = true;
    public HediffAnyKind kind = HediffAnyKind.Injury;

    public override string Label => (has, kind) switch
    {
        (true, HediffAnyKind.Injury) => ASMKeys.CondInjuryAnyHas.Translate(),
        (false, HediffAnyKind.Injury) => ASMKeys.CondInjuryAnyMissing.Translate(),
        (true, HediffAnyKind.LastingInjury) => ASMKeys.CondInjuryLastingHas.Translate(),
        (false, HediffAnyKind.LastingInjury) => ASMKeys.CondInjuryLastingMissing.Translate(),
        (true, HediffAnyKind.Implant) => ASMKeys.CondImplantAnyHas.Translate(),
        (false, HediffAnyKind.Implant) => ASMKeys.CondImplantAnyMissing.Translate(),
        (true, HediffAnyKind.Infection) => ASMKeys.CondInfectionHas.Translate(),
        (false, HediffAnyKind.Infection) => ASMKeys.CondInfectionMissing.Translate(),
        (true, HediffAnyKind.MissingPart) => ASMKeys.CondMissingPartHas.Translate(),
        (false, HediffAnyKind.MissingPart) => ASMKeys.CondMissingPartMissing.Translate(),
        (true, HediffAnyKind.Addiction) => ASMKeys.CondAddictionHas.Translate(),
        (false, HediffAnyKind.Addiction) => ASMKeys.CondAddictionMissing.Translate(),
        _ => throw new NotImplementedException(),
    };

    public override BasePriorityRule Clone() => new HediffAnyPriorityRule() { has = has, kind = kind };

    public override BasePriorityRulePreset ToPreset() => new HediffAnyRulePreset { Has = has, Kind = kind.ToString() };

    public HediffAnyPriorityRule()
    {
    }

    public HediffAnyPriorityRule(HediffAnyRulePreset preset)
    {
        has = preset.Has;
        Enum.TryParse(preset.Kind, out kind);

        if (kind is not (HediffAnyKind.Injury or HediffAnyKind.LastingInjury or HediffAnyKind.Implant or HediffAnyKind.Infection or HediffAnyKind.MissingPart or HediffAnyKind.Addiction))
        {
            kind = HediffAnyKind.Injury;
        }
    }

    public override bool Matches(Pawn? p)
    {
        var carried = p?.health?.hediffSet?.hediffs;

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

    // Whether the hediff is one the rule counts: an implant, an injury in the rule's state, or a hediff of the
    // rule's category by the marks of its definition.
    private bool Counts(Hediff hediff) => kind switch
    {
        HediffAnyKind.Injury => hediff.def.GetKind() == HediffKind.Injury && !IsLasting(hediff),
        HediffAnyKind.LastingInjury => hediff.def.GetKind() == HediffKind.Injury && IsLasting(hediff),
        HediffAnyKind.MissingPart => hediff is Hediff_MissingPart,
        HediffAnyKind.Infection => hediff.def.isInfection,
        HediffAnyKind.Addiction => hediff.def.IsAddiction,
        _ => hediff.def.GetKind() == HediffKind.Implant,
    };

    // A lasting injury stays for good: a scar — an injury that became permanent — or a body part that is gone.
    private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart || hediff.IsPermanent();

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Values.Look(ref kind, "kind", HediffAnyKind.Injury);
    }

    // Injuries, implants and the categories of the definition are axes of their own; an effect is closed by nothing.
    // A body part that is gone is a lasting injury: the third state of the injury axis.
    public override IEnumerable<Type> RuleGroupTypes => kind switch
    {
        HediffAnyKind.Injury or HediffAnyKind.LastingInjury or HediffAnyKind.MissingPart => [typeof(InjuryRuleGroup)],
        HediffAnyKind.Infection => [typeof(InfectionRuleGroup)],
        HediffAnyKind.Addiction => [typeof(AddictionRuleGroup)],
        HediffAnyKind.Implant => [typeof(ImplantRuleGroup)],
        _ => Type.EmptyTypes,
    };

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is HediffAnyPriorityRule rule && has == rule.has && kind == rule.kind;

    // «Has / missing» of the category, then — once «has» is back — the next category, round the five of them. The
    // implant is outside the round: its click turns «has» alone.
    protected override void ChangeVariantInternal()
    {
        has = !has;

        if (!has || kind == HediffAnyKind.Implant)
        {
            return;
        }

        kind = kind switch
        {
            HediffAnyKind.Injury => HediffAnyKind.LastingInjury,
            HediffAnyKind.LastingInjury => HediffAnyKind.Infection,
            HediffAnyKind.Infection => HediffAnyKind.MissingPart,
            HediffAnyKind.MissingPart => HediffAnyKind.Addiction,
            HediffAnyKind.Addiction => HediffAnyKind.Injury,
            _ => throw new NotImplementedException(),
        };
    }
}
