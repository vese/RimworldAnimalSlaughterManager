using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// A rule by one hediff that is not a disease — an injury, an implant, an effect —: the animal carries it, or does
/// not. Diseases are the other kind with their own rule, by the vanilla criterion.
/// </summary>
public class HediffPriorityRule : BasePriorityRule, ICoversRule<HediffAnyPriorityRule>
{
    public bool has = true;
    public HediffDef? hediff;

    public override bool HasNullDef => hediff == null;

    public override string Label => (has ? ASMKeys.CondHas : ASMKeys.CondMissing).Translate(HediffDisplay.GetLabel(hediff));

    public override BasePriorityRule Clone() => new HediffPriorityRule() { has = has, hediff = hediff };

    public override BasePriorityRulePreset ToPreset() => new HediffRulePreset { Has = has, Hediff = hediff?.defName };

    public HediffPriorityRule()
    {
    }

    public HediffPriorityRule(HediffRulePreset preset)
    {
        has = preset.Has;
        hediff = (HediffDef?)GenDefDatabase.GetDef(typeof(HediffDef), preset.Hediff, false);
    }

    public override bool Matches(Pawn? p) => hediff != null && (p?.health?.hediffSet?.HasHediff(hediff) ?? false) == has;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref hediff, "hediff");
    }

    // Injuries and implants are axes of their own, each with its rule by any of them; an effect is closed by nothing.
    public override IEnumerable<Type> RuleGroupTypes => hediff?.GetKind() switch
    {
        HediffKind.Injury => [typeof(InjuryRuleGroup)],
        HediffKind.Implant => [typeof(ImplantRuleGroup)],
        _ => Type.EmptyTypes,
    };

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new CoverageValidator<HediffPriorityRule, HediffAnyPriorityRule>(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is HediffPriorityRule rule && has == rule.has && hediff?.defName == rule.hediff?.defName;

    // «Has it not» by one hediff of the kind ⊆ «has none of the kind».
    public bool Covers(HediffAnyPriorityRule other) => !has && !other.has && hediff?.GetKind() == other.kind;

    protected override void ChangeVariantInternal() => has = !has;
}
