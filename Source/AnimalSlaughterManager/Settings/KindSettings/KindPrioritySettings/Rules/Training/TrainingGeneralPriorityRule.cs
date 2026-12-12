using RimWorld;
using System;
using System.Collections.Generic;
using Verse;


namespace ASM;

public class TrainingGeneralPriorityRule : BasePriorityRule
{
    public TrainingGeneralType type = TrainingGeneralType.PartialOrFull;

    public override string Label => type switch
    {
        TrainingGeneralType.None => ASMKeys.CondTrainingNone.Translate(),
        TrainingGeneralType.Partial => ASMKeys.CondTrainingPartial.Translate(),
        TrainingGeneralType.PartialOrFull => ASMKeys.CondTrainingPartialOrFull.Translate(),
        TrainingGeneralType.Full => ASMKeys.CondTrainingFull.Translate(),
        _ => throw new NotImplementedException(),
    };

    public override BasePriorityRule Clone() => new TrainingGeneralPriorityRule() { type = type };

    public override BasePriorityRulePreset ToPreset() => new TrainingGeneralRulePreset { Type = type.ToString() };

    public TrainingGeneralPriorityRule()
    {
    }

    public TrainingGeneralPriorityRule(TrainingGeneralRulePreset preset)
    {
        if (System.Enum.TryParse(preset.Type, out TrainingGeneralType parsed))
        {
            type = parsed;
        }
    }


    public override bool Matches(Pawn? p) => type switch
    {
        TrainingGeneralType.None => !HasAnyTraining(p),
        TrainingGeneralType.Partial => HasAnyTraining(p) && !AllTrained(p),
        TrainingGeneralType.PartialOrFull => HasAnyTraining(p),
        TrainingGeneralType.Full => AllTrained(p),
        _ => throw new NotImplementedException(),
    };

    public override string? GetKindWarning(ThingDef animalDef) =>
        TrainingApplicabilityHelper.IsTrainableKind(animalDef) ? null : ASMKeys.TrainingSetNotApplicableTip.Translate().Resolve();

    public override void ExposeData()
    {
        Scribe_Values.Look(ref type, "type", TrainingGeneralType.PartialOrFull);
    }

    private static readonly Type[] traitSetTypes = [typeof(TrainingRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is TrainingGeneralPriorityRule rule && type == rule.type;

    protected override void ChangeVariantInternal() => type = type switch
    {
        TrainingGeneralType.None => TrainingGeneralType.Partial,
        TrainingGeneralType.Partial => TrainingGeneralType.PartialOrFull,
        TrainingGeneralType.PartialOrFull => TrainingGeneralType.Full,
        TrainingGeneralType.Full => TrainingGeneralType.None,
        _ => throw new NotImplementedException(),
    };

    private static bool HasAnyTraining(Pawn? p)
    {
        var tracker = p?.training;

        if (tracker == null)
        {
            return false;
        }

        foreach (var td in TrainableUtility.TrainableDefsInListOrder)
        {
            if (tracker.HasLearned(td))
            {
                return true;
            }
        }

        return false;
    }

    private static bool AllTrained(Pawn? p)
    {
        var tracker = p?.training;

        if (tracker == null)
        {
            return false;
        }

        var trainability = p?.RaceProps?.trainability;

        if (trainability == null || trainability == TrainabilityDefOf.None)
        {
            return false;
        }

        var any = false;

        foreach (var td in TrainableUtility.TrainableDefsInListOrder)
        {
            if (td.requiredTrainability == null)
            {
                continue;
            }

            if (td.requiredTrainability.intelligenceOrder > trainability.intelligenceOrder)
            {
                continue;
            }

            any = true;

            if (!tracker.HasLearned(td))
            {
                return false;
            }
        }

        return any;
    }
}
