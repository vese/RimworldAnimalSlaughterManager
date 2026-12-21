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

    // A kind the game trains in no skill: «not trained» and «fully trained» hold for every animal of it — there is
    // nothing to learn — and the notice says so; the two levels between them hold for no animal, and the notice is about
    // the kind. Of one animal «fully trained» asks the game itself (AllTrained) — the levels hold for the same animals
    // as those of the priority lists' rule of the same name; each family keeps its own code.
    public override string? GetKindWarning(ThingDef animalDef)
    {
        if (TrainingApplicabilityHelper.IsTrainableKind(animalDef))
        {
            return null;
        }

        return (type is TrainingGeneralType.None or TrainingGeneralType.Full ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip).Translate().Resolve();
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

    // Whether the animal has learned every skill the game lets it be trained in — asked of the game about the animal
    // itself (TrainingApplicabilityHelper.IsApplicableToPawn), by its own trainability and size, as the rule of the
    // priority lists of the same name asks. A skill the game does not offer the animal is never learned, so counting it
    // would keep "fully trained" from ever matching; an animal the game trains in no skill has nothing left to learn,
    // and is fully trained. Nor is a skill counted that the game never reports as learned, whatever wrote it to the
    // animal (Pawn_TrainingTracker.HasLearned).
    private static bool AllTrained(Pawn? pawn)
    {
        var tracker = pawn?.training;

        if (tracker == null || pawn?.def == null)
        {
            return false;
        }

        foreach (var td in TrainableUtility.TrainableDefsInListOrder)
        {
            if (TrainingApplicabilityHelper.IsApplicableToPawn(td, pawn) && !tracker.HasLearned(td))
            {
                return false;
            }
        }

        return true;
    }
}
