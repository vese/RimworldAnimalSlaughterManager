using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ASM;

public class LifeStagePriorityRule : BasePriorityRule
{
    public bool has = true;
    public LifeStageDef? stage;

    public override bool HasNullDef => stage == null;

    public override string Label => (has ? ASMKeys.CondLifeStageIs : ASMKeys.CondLifeStageNot).Translate(NameOf(stage));

    public override BasePriorityRule Clone() => new LifeStagePriorityRule() { has = has, stage = stage };

    public override BasePriorityRulePreset ToPreset() => new LifeStageRulePreset { Has = has, LifeStage = stage?.defName };

    public LifeStagePriorityRule()
    {
    }

    public LifeStagePriorityRule(LifeStageRulePreset preset)
    {
        has = preset.Has;
        stage = preset.LifeStage == null ? null : (LifeStageDef?)GenDefDatabase.GetDef(typeof(LifeStageDef), preset.LifeStage, false);
    }


    public override bool Matches(Pawn? p) => stage != null && (p?.ageTracker?.CurLifeStage == stage) == has;

    // Both variants carry the notice: a stage the kind's animals never have «has» matches nothing and «not»
    // everything. A stage the kind has but its lists do not offer — the adult one of a kind without extra
    // stages, a rule come from a save — works and carries no notice.
    public override string? GetKindWarning(ThingDef animalDef) =>
        animalDef != null && !KindLifeStageHelper.IsStageOfKind(animalDef, stage) ? ASMKeys.LifeStageAbsentTip.Translate(NameOf(stage)).Resolve() : null;

    public override bool WorksForKind(ThingDef? animalDef) => animalDef == null || KindLifeStageHelper.IsSelectableStage(animalDef, stage);

    // A reproductive stage ranks the three adults' lists, any other — the three young ones; the menu, a preset
    // and a paste ask this alike. A rule without a def — a dead entry the load prunes — answers as an adult
    // one: wherever the lists walk their rules it is gone before the question; preset-check asks a fresh one.
    public override bool IsSuitableFor(RuleBucket bucket) => RuleBuckets.IsAdult(bucket) == (stage?.reproductive ?? true);

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref stage, "stage");
    }

    private static readonly Type[] traitSetTypes = [typeof(LifeStageRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is LifeStagePriorityRule rule && has == rule.has && stage?.defName == rule.stage?.defName;

    protected override void ChangeVariantInternal() => has = !has;

    private static string NameOf(Def? def) => def == null ? RulesConstants.MissingLabel : def.LabelCap.ToString();
}
