using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>The condition of the general training level: not trained, trained partially or trained fully.</summary>
public sealed class TrainingGeneralCondition : SpecialListCondition
{
    public TrainingGeneralType type = TrainingGeneralType.PartialOrFull;

    public TrainingGeneralCondition()
    {
    }

    public TrainingGeneralCondition(TrainingGeneralConditionPreset preset)
    {
        if (Enum.TryParse(preset.Type, out TrainingGeneralType parsed))
        {
            type = parsed;
        }
    }

    public override string Label => type switch
    {
        TrainingGeneralType.None => ASMKeys.CondTrainingNone.Translate(),
        TrainingGeneralType.Partial => ASMKeys.CondTrainingPartial.Translate(),
        TrainingGeneralType.PartialOrFull => ASMKeys.CondTrainingPartialOrFull.Translate(),
        TrainingGeneralType.Full => ASMKeys.CondTrainingFull.Translate(),
        _ => throw new NotImplementedException(),
    };

    public override bool Matches(Pawn? pawn) => type switch
    {
        TrainingGeneralType.None => !HasAnyTraining(pawn),
        TrainingGeneralType.Partial => HasAnyTraining(pawn) && !AllTrained(pawn),
        TrainingGeneralType.PartialOrFull => HasAnyTraining(pawn),
        TrainingGeneralType.Full => AllTrained(pawn),
        _ => throw new NotImplementedException(),
    };

    // A kind the game trains in no skill: «not trained» holds for every animal of it, and the notice says so; the
    // other three levels hold for none — «fully trained» too: it counts the skills the kind's trainability names,
    // and such an animal never learns them.
    public override string? GetKindWarning(ThingDef animalDef)
    {
        if (TrainingApplicabilityHelper.IsTrainableKind(animalDef))
        {
            return null;
        }

        return (type == TrainingGeneralType.None ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip).Translate().Resolve();
    }

    protected override void ChangeVariantInternal() => type = type switch
    {
        TrainingGeneralType.None => TrainingGeneralType.Partial,
        TrainingGeneralType.Partial => TrainingGeneralType.PartialOrFull,
        TrainingGeneralType.PartialOrFull => TrainingGeneralType.Full,
        TrainingGeneralType.Full => TrainingGeneralType.None,
        _ => throw new NotImplementedException(),
    };

    public override SpecialListCondition Clone() => new TrainingGeneralCondition { type = type };

    public override SpecialListConditionPreset ToPreset() => new TrainingGeneralConditionPreset { Type = type.ToString() };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref type, "type", TrainingGeneralType.PartialOrFull);
    }

    private static bool HasAnyTraining(Pawn? pawn)
    {
        var tracker = pawn?.training;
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

    private static bool AllTrained(Pawn? pawn)
    {
        var tracker = pawn?.training;
        if (tracker == null)
        {
            return false;
        }
        var trainability = pawn?.RaceProps?.trainability;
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
