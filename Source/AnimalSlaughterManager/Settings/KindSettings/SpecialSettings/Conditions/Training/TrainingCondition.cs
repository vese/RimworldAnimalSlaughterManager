using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>The condition of one trainable: whether the animal has learned it.</summary>
public sealed class TrainingCondition : SpecialListCondition
{
    public bool has = true;
    public TrainableDef? trainable;

    public TrainingCondition()
    {
    }

    public TrainingCondition(TrainingConditionPreset preset)
    {
        has = preset.Has;
        trainable = preset.Trainable == null ? null : (TrainableDef?)GenDefDatabase.GetDef(typeof(TrainableDef), preset.Trainable, false);
    }

    public override bool HasNullDef => trainable == null;

    public override string Label => (has ? ASMKeys.CondTrainingLearned : ASMKeys.CondTrainingNot).Translate(NameOf(trainable));

    public override bool Matches(Pawn? pawn) => trainable != null && (pawn?.training?.HasLearned(trainable) ?? false) == has;

    public override string? GetKindWarning(ThingDef animalDef)
    {
        var report = TrainingApplicabilityHelper.GetReport(trainable, animalDef);

        if (report.Accepted)
        {
            return null;
        }

        var common = ASMKeys.TrainingNotApplicableTip.Translate().Resolve();

        return string.IsNullOrEmpty(report.Reason) ? common : $"{common.TrimEnd('.')}: {report.Reason}";
    }

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new TrainingCondition { has = has, trainable = trainable };

    public override SpecialListConditionPreset ToPreset() => new TrainingConditionPreset { Has = has, Trainable = trainable?.defName };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref trainable, "trainable");
    }

    private static string NameOf(Def? def) => def == null ? ConditionConstants.MissingLabel : def.LabelCap.ToString();
}
