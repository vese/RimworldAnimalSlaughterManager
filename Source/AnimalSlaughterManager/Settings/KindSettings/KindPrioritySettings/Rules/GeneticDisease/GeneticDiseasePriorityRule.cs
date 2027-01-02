using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The genetic disease rule: whether the animal carries one of the four genetic diseases of Vanilla Genetics Expanded.</summary>
public class GeneticDiseasePriorityRule : BasePriorityRule
{
    public bool has = true;

    public override string Label => has ? ASMKeys.CondGeneticDiseaseHas.Translate() : ASMKeys.CondGeneticDiseaseMissing.Translate();

    public override BasePriorityRule Clone() => new GeneticDiseasePriorityRule() { has = has };

    public override BasePriorityRulePreset ToPreset() => new GeneticDiseaseRulePreset { Has = has };

    public GeneticDiseasePriorityRule()
    {
    }

    public GeneticDiseasePriorityRule(GeneticDiseaseRulePreset preset)
    {
        has = preset.Has;
    }

    public override bool Matches(Pawn? p) => GeneticDiseaseHelper.HasGeneticDisease(p) == has;

    // Both variants carry the notice: in a kind that never gets a genetic disease «has» matches nothing and «has not» everything.
    public override string? GetKindWarning(ThingDef animalDef) =>
        WorksForKind(animalDef) ? null : ASMKeys.GeneticDiseaseImpossibleTip.Translate().Resolve();

    public override bool WorksForKind(ThingDef? animalDef) => GeneticDiseaseHelper.CanGetGeneticDiseases(animalDef);

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
    }

    private static readonly Type[] traitSetTypes = [typeof(GeneticDiseaseRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is GeneticDiseasePriorityRule rule && has == rule.has;

    protected override void ChangeVariantInternal() => has = !has;
}
