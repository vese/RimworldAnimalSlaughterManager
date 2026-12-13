using RimWorld;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Whether animals of the kind can be trained in a skill — by the game's own rule for the kind, the one the Training
/// tab follows. The answer is about the kind — its own trainability and body size, not a pawn's; about one animal
/// itself it is given by <see cref="IsApplicableToPawn"/>. The answer depends on the game's data alone, so the rules
/// of the priority lists and the conditions of the special lists share it. Both ask for it on every redraw of a row;
/// the answer is cheap and is not kept.
/// </summary>
internal static class TrainingApplicabilityHelper
{
    /// <summary>The game's answer for the skill and the kind: accepted, refused without a reason (the skill is not for
    /// the kind at all) or refused with the reason the Training tab shows (too small, not smart enough). A refusal
    /// without a reason carries an empty <c>Reason</c>, not a null — the game builds it so. True when the skill or
    /// the kind is missing.</summary>
    public static AcceptanceReport GetReport(TrainableDef? trainable, ThingDef? kind)
    {
        if (trainable == null || kind == null)
        {
            return true;
        }

        // A kind without a trainability can't be trained; the game's rule would fail on it. The game reports such a
        // kind as a configuration error itself.
        if (kind.race?.trainability == null)
        {
            return false;
        }

        return Pawn_TrainingTracker.CanAssignToTrain(trainable, kind, out _);
    }

    /// <summary>Whether animals of the kind can be trained in the skill; true when either is missing.</summary>
    public static bool IsApplicableToKind(TrainableDef? trainable, ThingDef? kind) => GetReport(trainable, kind).Accepted;

    /// <summary>Whether the game lets this animal be trained in the skill and can ever report it learned — the answer
    /// for the animal itself, as its own Training tab shows: by its own trainability (a sentience catalyst raises the
    /// kind's) and its own size, a young one's included. A skill above the animal's trainability is left out even
    /// where a tag lets it train: <see cref="Pawn_TrainingTracker.HasLearned"/> answers false to it always. False when
    /// the skill or the animal is missing, or the kind has no trainability.</summary>
    public static bool IsApplicableToPawn(TrainableDef? trainable, Pawn? pawn)
    {
        if (trainable == null || pawn == null || pawn.def?.race?.trainability == null)
        {
            return false;
        }

        var trainability = TrainableUtility.GetTrainability(pawn);

        if (trainable.requiredTrainability != null && trainability != null
            && trainability.intelligenceOrder < trainable.requiredTrainability.intelligenceOrder)
        {
            return false;
        }

        return Pawn_TrainingTracker.CanAssignToTrain(trainable, pawn.def, out _, pawn).Accepted;
    }

    /// <summary>Whether animals of the kind can be trained in at least one skill; true without a kind.</summary>
    public static bool IsTrainableKind(ThingDef? kind)
    {
        if (kind == null)
        {
            return true;
        }

        foreach (var trainable in TrainableUtility.TrainableDefsInListOrder)
        {
            if (IsApplicableToKind(trainable, kind))
            {
                return true;
            }
        }

        return false;
    }
}
