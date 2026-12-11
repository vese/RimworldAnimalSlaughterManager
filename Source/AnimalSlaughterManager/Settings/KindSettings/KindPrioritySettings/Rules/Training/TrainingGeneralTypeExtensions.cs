using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>The general training level as the rules name, test and switch it.</summary>
public static class TrainingGeneralTypeExtensions
{
    public static string Label(this TrainingGeneralType type) => type switch
    {
        TrainingGeneralType.None => ASMKeys.CondTrainingNone.Translate(),
        TrainingGeneralType.Partial => ASMKeys.CondTrainingPartial.Translate(),
        TrainingGeneralType.PartialOrFull => ASMKeys.CondTrainingPartialOrFull.Translate(),
        TrainingGeneralType.Full => ASMKeys.CondTrainingFull.Translate(),
        _ => throw new NotImplementedException(),
    };

    public static bool Matches(this TrainingGeneralType type, Pawn? pawn) => type switch
    {
        TrainingGeneralType.None => !HasAnyTraining(pawn),
        TrainingGeneralType.Partial => HasAnyTraining(pawn) && !AllTrained(pawn),
        TrainingGeneralType.PartialOrFull => HasAnyTraining(pawn),
        TrainingGeneralType.Full => AllTrained(pawn),
        _ => throw new NotImplementedException(),
    };

    /// <summary>The level after a click on the rule's label.</summary>
    public static TrainingGeneralType Next(this TrainingGeneralType type) => type switch
    {
        TrainingGeneralType.None => TrainingGeneralType.Partial,
        TrainingGeneralType.Partial => TrainingGeneralType.PartialOrFull,
        TrainingGeneralType.PartialOrFull => TrainingGeneralType.Full,
        TrainingGeneralType.Full => TrainingGeneralType.None,
        _ => throw new NotImplementedException(),
    };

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
