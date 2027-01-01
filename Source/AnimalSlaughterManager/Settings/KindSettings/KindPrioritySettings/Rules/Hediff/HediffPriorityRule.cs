using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// A rule by one hediff that is not a disease — an injury, an implant, an effect —: the animal carries it, or does
/// not. Diseases are the other kind with their own rule, by the vanilla criterion.
/// </summary>
public class HediffPriorityRule : BasePriorityRule
{
    public bool has = true;
    public HediffDef? hediff;

    public override bool HasNullDef => hediff == null;

    public override string Label => (has ? ASMKeys.CondHas : ASMKeys.CondMissing).Translate(HediffDisplay.GetLabel(hediff));

    // The hediff's description as the game gives it; nothing to tell for a def that did not load or has none.
    public override string? GetInfoTip() => hediff?.Description is { Length: > 0 } description ? description : null;

    public override BasePriorityRule Clone() => new HediffPriorityRule() { has = has, hediff = hediff };

    public override BasePriorityRulePreset ToPreset() => new HediffRulePreset { Has = has, Hediff = hediff?.defName };

    public HediffPriorityRule()
    {
    }

    public HediffPriorityRule(HediffRulePreset preset)
    {
        has = preset.Has;
        hediff = preset.Hediff == null ? null : (HediffDef?)GenDefDatabase.GetDef(typeof(HediffDef), preset.Hediff, false);

        // A disease is not this rule's hediff: its rules are of their own class, and one by a disease would pass their checks by.
        if (hediff != null && hediff.GetKind() == HediffKind.Disease)
        {
            LogHelper.Error(null, $"The preset names the disease \"{preset.Hediff}\" as a hediff of a rule by one hediff — the rule is skipped.");
            hediff = null;
        }
    }

    public override bool Matches(Pawn? p) => hediff != null && (p?.health?.hediffSet?.HasHediff(hediff) ?? false) == has;

    // An implant the game does not let be given to the kind's animals — the notice of the row, as for a skill the
    // kind can't be trained in; a disease — the notice of its own rule, whatever form brought it: the old form by one
    // hediff, which the menus and the presets no longer bring and a save of the earlier versions keeps, carries it as
    // the implant carries its own; a rule by an injury or an effect has nothing to notice.
    public override string? GetKindWarning(ThingDef animalDef)
    {
        var kind = hediff?.GetKind();

        if (kind == HediffKind.Disease)
        {
            return HediffApplicabilityHelper.GetReport(hediff, animalDef).Accepted ? null : ASMKeys.DiseaseNotApplicableTip.Translate().Resolve();
        }

        if (kind != HediffKind.Implant)
        {
            return null;
        }

        var report = HediffApplicabilityHelper.GetReport(hediff, animalDef);

        if (report.Accepted)
        {
            return null;
        }

        var common = ASMKeys.ImplantNotApplicableTip.Translate().Resolve();

        return string.IsNullOrEmpty(report.Reason) ? common : $"{common.TrimEnd('.')}: {report.Reason}";
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref hediff, "hediff");
    }

    private static IEnumerable<Type> GetKindGroups(HediffDef? hediff) => hediff?.GetKind() switch
    {
        HediffKind.Injury => [typeof(InjuryRuleGroup)],
        HediffKind.Implant => [typeof(ImplantRuleGroup)],
        _ => Type.EmptyTypes,
    };

    // Injuries and implants are axes of their own, each with its rule by any of them; an effect is closed by nothing.
    // An infection and an addiction are axes by the marks of the definition, whatever the hediff's kind.
    public override IEnumerable<Type> RuleGroupTypes
    {
        get
        {
            foreach (var group in GetKindGroups(hediff))
            {
                yield return group;
            }

            if (hediff?.isInfection == true)
            {
                yield return typeof(InfectionRuleGroup);
            }

            if (hediff?.IsAddiction == true)
            {
                yield return typeof(AddictionRuleGroup);
            }
        }
    }

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is HediffPriorityRule rule && has == rule.has && hediff?.defName == rule.hediff?.defName;

    protected override void ChangeVariantInternal() => has = !has;
}
