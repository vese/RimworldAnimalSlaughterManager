using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

public class DiseasePriorityRule : BasePriorityRule
{
    public bool has = true;
    public HediffDef? disease;

    public override bool HasNullDef => disease == null;

    public override string Label => (has ? ASMKeys.CondHasDisease : ASMKeys.CondNoDisease).Translate(HediffDisplay.GetLabel(disease));

    // The disease's description as the game gives it; nothing to tell for a def that did not load or has none.
    public override string? GetInfoTip() => disease?.Description is { Length: > 0 } description ? description : null;

    public override BasePriorityRule Clone() => new DiseasePriorityRule() { has = has, disease = disease };

    public override BasePriorityRulePreset ToPreset() => new DiseaseRulePreset { Has = has, Disease = disease?.defName };

    public DiseasePriorityRule()
    {
    }

    public DiseasePriorityRule(DiseaseRulePreset preset)
    {
        has = preset.Has;
        disease = preset.Disease == null ? null : (Verse.HediffDef?)Verse.GenDefDatabase.GetDef(typeof(Verse.HediffDef), preset.Disease, false);
    }


    public override bool Matches(Pawn? p) => disease != null && (p?.health?.hediffSet?.HasHediff(disease) ?? false) == has;

    // A disease the game brings to no animal of the kind — the notice of the row, as for an implant the game lets not be
    // given to the kind and as the condition by the same disease.
    public override string? GetKindWarning(ThingDef animalDef) =>
        HediffApplicabilityHelper.GetReport(disease, animalDef).Accepted ? null : ASMKeys.DiseaseNotApplicableTip.Translate().Resolve();

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref disease, "disease");
    }

    private static readonly Type[] traitSetTypes = [typeof(HealthRuleGroup)];

    // The disease group, and the axes by the marks of the definition: a rule by one infection or one addiction is
    // closed by the rules of its category, whatever menu item added it.
    public override IEnumerable<Type> RuleGroupTypes
    {
        get
        {
            foreach (var group in traitSetTypes)
            {
                yield return group;
            }

            if (disease?.isInfection == true)
            {
                yield return typeof(InfectionRuleGroup);
            }

            if (disease?.IsAddiction == true)
            {
                yield return typeof(AddictionRuleGroup);
            }
        }
    }

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is DiseasePriorityRule rule && has == rule.has && disease?.defName == rule.disease?.defName;

    protected override void ChangeVariantInternal() => has = !has;
}
