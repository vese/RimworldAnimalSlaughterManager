using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// A rule by any hediff of a kind — an injury, an implant: the animal carries at least one, or none. Diseases have
/// their own rule of this shape.
/// </summary>
public class HediffAnyPriorityRule : BasePriorityRule, ICoversRule<HediffPriorityRule>
{
    public bool has = true;
    public HediffKind kind = HediffKind.Injury;

    public override string Label => (has, kind) switch
    {
        (true, HediffKind.Injury) => ASMKeys.CondInjuryAnyHas.Translate(),
        (false, HediffKind.Injury) => ASMKeys.CondInjuryAnyMissing.Translate(),
        (true, HediffKind.Implant) => ASMKeys.CondImplantAnyHas.Translate(),
        (false, HediffKind.Implant) => ASMKeys.CondImplantAnyMissing.Translate(),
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

        if (kind is not (HediffKind.Injury or HediffKind.Implant))
        {
            kind = HediffKind.Injury;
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
            if (hediff.def.GetKind() == kind)
            {
                return has;
            }
        }

        return !has;
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Values.Look(ref kind, "kind", HediffKind.Injury);
    }

    public override IEnumerable<Type> RuleGroupTypes => kind switch
    {
        HediffKind.Injury => [typeof(InjuryRuleGroup)],
        HediffKind.Implant => [typeof(ImplantRuleGroup)],
        _ => Type.EmptyTypes,
    };

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new CoverageValidator<HediffAnyPriorityRule, HediffPriorityRule>(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is HediffAnyPriorityRule rule && has == rule.has && kind == rule.kind;

    // «Has it» by one hediff of the kind ⊆ «has any of the kind».
    public bool Covers(HediffPriorityRule other) => has && other.has && other.hediff?.GetKind() == kind;

    protected override void ChangeVariantInternal() => has = !has;
}
