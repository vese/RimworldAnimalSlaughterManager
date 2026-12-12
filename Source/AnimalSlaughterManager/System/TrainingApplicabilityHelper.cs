using RimWorld;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Whether animals of the kind can be trained in a skill — by the game's own rule for the kind, the one the Training
/// tab follows. The answer is about the kind — its own trainability and body size, not a pawn's; it depends on the
/// game's data alone, so the rules of the priority lists and the conditions of the special lists share it. Both ask
/// for it on every redraw of a row; the answer is cheap and is not kept.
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
