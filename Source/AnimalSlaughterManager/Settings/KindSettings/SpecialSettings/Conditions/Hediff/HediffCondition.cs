using Verse;

namespace ASM;

/// <summary>
/// The condition of one hediff that is not a disease — an injury, an implant, an effect: whether the animal
/// carries it — a wound that still heals or the scar it turned into alike. Diseases have conditions of their
/// own, by the vanilla criterion.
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
        hediff = preset.Hediff == null ? null : (HediffDef?)GenDefDatabase.GetDef(typeof(HediffDef), preset.Hediff, false);

        // A disease is not this condition's hediff: its conditions are of their own class.
        if (hediff != null && HediffConditionKinds.GetKind(hediff) == HediffConditionKind.Disease)
        {
            LogHelper.Error(null, $"The preset names the disease \"{preset.Hediff}\" as a hediff of a condition by one hediff — the condition is dropped.");
            hediff = null;
        }
    }

    public override bool HasNullDef => hediff == null;

    public override string Label => (has ? ASMKeys.CondHas : ASMKeys.CondMissing).Translate(HediffConditionLabels.GetLabel(hediff));

    // The hediff's description as the game gives it; nothing to tell for a def that did not load or has none.
    public override string? GetInfoTip() => hediff?.Description is { Length: > 0 } description ? description : null;

    public override bool Matches(Pawn? pawn) => hediff != null && (pawn?.health?.hediffSet?.HasHediff(hediff) ?? false) == has;

    // An implant the game does not let be given to the kind's animals — the notice of the row, as for a skill the
    // kind can't be trained in and as the rule by the same implant; a disease — the notice of its own condition,
    // whatever form brought it: the old form by one hediff, which the menus and the presets no longer bring and a
    // save of the earlier versions keeps, carries it as the implant carries its own; a condition by an injury or an
    // effect has nothing to notice.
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

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new HediffCondition { has = has, hediff = hediff };

    public override SpecialListConditionPreset ToPreset() => new HediffConditionPreset { Has = has, Hediff = hediff?.defName };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref hediff, "hediff");
    }
}
