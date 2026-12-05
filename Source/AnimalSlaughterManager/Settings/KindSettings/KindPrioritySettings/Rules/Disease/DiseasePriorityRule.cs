using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

public class DiseasePriorityRule : BasePriorityRule, ICoversRule<DiseaseAnyPriorityRule>
{
    public bool has = true;
    public HediffDef? disease;

    public override bool HasNullDef => disease == null;

    public override string Label => (has ? ASMKeys.CondHas : ASMKeys.CondMissing).Translate(HediffDisplay.GetLabel(disease));

    public override BasePriorityRule Clone() => new DiseasePriorityRule() { has = has, disease = disease };

    public override BasePriorityRulePreset ToPreset() => new DiseaseRulePreset { Has = has, Disease = disease?.defName };

    public DiseasePriorityRule()
    {
    }

    public DiseasePriorityRule(DiseaseRulePreset preset)
    {
        has = preset.Has;
        disease = (Verse.HediffDef?)Verse.GenDefDatabase.GetDef(typeof(Verse.HediffDef), preset.Disease, false);
    }


    public override bool Matches(Pawn? p) => disease != null && (p?.health?.hediffSet?.HasHediff(disease) ?? false) == has;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref disease, "disease");
    }

    private static readonly Type[] traitSetTypes = [typeof(HealthRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new CoverageValidator<DiseasePriorityRule, DiseaseAnyPriorityRule>(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is DiseasePriorityRule rule && has == rule.has && disease?.defName == rule.disease?.defName;

    /// Healthy ⊆ not having a specific disease.
    public bool Covers(DiseaseAnyPriorityRule other) => !has && !other.has;

    protected override void ChangeVariantInternal() => has = !has;
}
