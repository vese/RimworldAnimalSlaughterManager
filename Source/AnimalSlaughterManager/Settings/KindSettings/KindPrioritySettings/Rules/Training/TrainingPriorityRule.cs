using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

public class TrainingPriorityRule : BasePriorityRule, ICoversRule<TrainingGeneralPriorityRule>
{
    public bool has = true;
    public TrainableDef? trainable;

    public override bool HasNullDef => trainable == null;

    public override string Label => (has ? ASMKeys.CondTrainingLearned : ASMKeys.CondTrainingNot).Translate(DefName(trainable));

    public override BasePriorityRule Clone() => new TrainingPriorityRule() { has = has, trainable = trainable };

    public override BasePriorityRulePreset ToPreset() => new TrainingRulePreset { Has = has, Trainable = trainable?.defName };

    public TrainingPriorityRule()
    {
    }

    public TrainingPriorityRule(TrainingRulePreset preset)
    {
        has = preset.Has;
        trainable = (RimWorld.TrainableDef?)Verse.GenDefDatabase.GetDef(typeof(RimWorld.TrainableDef), preset.Trainable, false);
    }


    public override bool Matches(Pawn? p) => trainable != null && (p?.training?.HasLearned(trainable) ?? false) == has;

    public override string? GetKindWarning(ThingDef animalDef) =>
        TrainingApplicability.IsApplicableToKind(trainable, animalDef) ? null : ASMKeys.TrainingNotApplicableTip.Translate().Resolve();

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref trainable, "trainable");
    }

    private static readonly Type[] traitSetTypes = [typeof(TrainingRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new CoverageValidator<TrainingPriorityRule, TrainingGeneralPriorityRule>(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is TrainingPriorityRule rule && has == rule.has && trainable?.defName == rule.trainable?.defName;

    /// Untrained in a skill ⊆ no training at all.
    public bool Covers(TrainingGeneralPriorityRule other) => !has && other.type == TrainingGeneralType.None;

    protected override void ChangeVariantInternal() => has = !has;

    private static string DefName(Def? d) => d == null ? RulesConstants.MissingLabel : d.LabelCap.ToString();
}
