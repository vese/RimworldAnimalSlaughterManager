// What the training rules reach outside the game: the game's rule for whether animals of a kind can be trained in a
// skill — a copy of the vanilla Pawn_TrainingTracker.CanAssignToTrain, the same in 1.6 and 1.7 — and what that rule
// reads of a kind and of a pawn. Nothing is known until a table lists its defs; a table counts the asks of the rule.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Verse
{
    public class TrainabilityDef : Def
    {
        public int intelligenceOrder;
    }

    // What the game reads of a kind to decide what it can be trained in, and — for the slaughter engine (KindSexHelper) —
    // whether its animals have a sex and a stage they can breed at. Vanilla leaves race null for a def that is not a
    // pawn's; the training rule would fail on such a def, as it does in the game.
    public partial class RaceProperties
    {
        public List<string>? untrainableTags;

        public List<string>? trainableTags;

        public TrainabilityDef? trainability;

        public List<RimWorld.TrainableDef>? specialTrainables;

        public float baseBodySize = 1f;

        public bool hasGenders = true;

        public Gender forceGender;

        // Vanilla's stages of the kind; null until a table gives them.
        public List<LifeStageAge>? lifeStageAges;

        // Vanilla's gestation period in days. Zero is a legal value that only hides the card line: the kind still gets
        // pregnant.
        public float gestationPeriodDays = -1f;

        public bool Dryad { get; set; }
    }

    // Vanilla's answer of "can this be done": accepted, or refused with a reason.
    public struct AcceptanceReport
    {
        private string reasonTextInt;
        private bool acceptedInt;

        public string Reason => reasonTextInt;

        public bool Accepted => acceptedInt;

        public static AcceptanceReport WasAccepted
        {
            get
            {
                AcceptanceReport result = new AcceptanceReport("");
                result.acceptedInt = true;
                return result;
            }
        }

        public static AcceptanceReport WasRejected
        {
            get
            {
                // A plain refusal names no reason: the game's rule returns false, and the game builds WasRejected
                // with an empty string — Reason is "", not null (AcceptanceReport.cs in the decompiled game).
                AcceptanceReport result = new AcceptanceReport("");
                result.acceptedInt = false;
                return result;
            }
        }

        public AcceptanceReport(string reasonText)
        {
            acceptedInt = false;
            reasonTextInt = reasonText;
        }

        public static implicit operator bool(AcceptanceReport report) => report.Accepted;

        public static implicit operator AcceptanceReport(bool value) => value ? WasAccepted : WasRejected;

        public static implicit operator AcceptanceReport(string value) => new AcceptanceReport(value);

        public static implicit operator AcceptanceReport(TaggedString value) => new AcceptanceReport(value);
    }
}

namespace RimWorld
{
    // Vanilla's three levels, in the order vanilla gives them.
    public static class TrainabilityDefOf
    {
        public static TrainabilityDef None = new() { defName = "None", label = "none", intelligenceOrder = 0 };

        public static TrainabilityDef Intermediate = new() { defName = "Intermediate", label = "intermediate", intelligenceOrder = 20 };

        public static TrainabilityDef Advanced = new() { defName = "Advanced", label = "advanced", intelligenceOrder = 30 };
    }

    // The hediffs the rules name; null unless a table gives them.
    public static class HediffDefOf
    {
        public static HediffDef? SentienceCatalyst;

        public static HediffDef? Pregnant;

        // What the infecter of a wound adds (HediffComp_Infecter), named by the game itself: the disease rule's
        // «way open to every wound».
        public static HediffDef? WoundInfection;

        public static HediffDef? ScariaInfection;

        // What the toxic fallout, the tox gas and the polluted terrain bring (ToxicUtility.DoPawnToxicDamage): the other
        // way open to every flesh.
        public static HediffDef? ToxicBuildup;

        // What the rot stink's exposure brings (HediffComp_GiveHediffLungRot adds it to the lungs): the way open to an
        // animal or a humanlike not immune to infections, with a lung.
        public static HediffDef? LungRot;
    }

    // The part the rot of the lungs falls on (GasUtility.GetLungRotAffectedBodyParts): the body's part of this
    // def, not missing and not covered against the rot.
    public static class BodyPartDefOf
    {
        public static BodyPartDef? Lung;
    }

    public static class TrainableUtility
    {
        private static readonly List<TrainableDef> defsInListOrder = new();
        private static List<TrainabilityDef>? cachedTrainabilityDefs;

        // Vanilla fills the list in Reset() once the defs are loaded; a table lists its own.
        public static List<TrainableDef> TrainableDefsInListOrder => defsInListOrder;

        public static TrainabilityDef? GetTrainability(Pawn? pawn)
        {
            if (pawn == null)
            {
                return null;
            }

            if (ModsConfig.OdysseyActive && pawn.health.hediffSet.HasHediff(HediffDefOf.SentienceCatalyst!))
            {
                return GetNextHighestTrainability(pawn.RaceProps.trainability!);
            }

            return pawn.RaceProps.trainability;
        }

        private static TrainabilityDef? GetNextHighestTrainability(TrainabilityDef racePropsTrainability)
        {
            cachedTrainabilityDefs ??= [.. DefDatabase<TrainabilityDef>.AllDefsListForReading.OrderBy(def => def.intelligenceOrder)];

            for (int i = 0; i < cachedTrainabilityDefs.Count; i++)
            {
                if (cachedTrainabilityDefs[i] == racePropsTrainability)
                {
                    return cachedTrainabilityDefs[Math.Min(cachedTrainabilityDefs.Count - 1, i + 1)];
                }
            }

            return null;
        }
    }

    public class Pawn_TrainingTracker
    {
        public Pawn? pawn;

        // Vanilla's DefMap of the skills learned: the skills a table marks learned.
        public HashSet<TrainableDef> Learned = new();

        // Every ask of the rule since a table last cleared them: the skill, the kind, and whether a pawn came with them.
        public static readonly List<(TrainableDef? Trainable, ThingDef? Kind, bool WithPawn)> Asks = new();

        public bool HasLearned(TrainableDef td)
        {
            TrainabilityDef? trainability = TrainableUtility.GetTrainability(pawn);

            if (td.requiredTrainability != null && trainability != null && trainability.intelligenceOrder < td.requiredTrainability.intelligenceOrder)
            {
                return false;
            }

            return Learned.Contains(td);
        }

        // Vanilla's rule, statement for statement.
        public static AcceptanceReport CanAssignToTrain(TrainableDef td, ThingDef pawnDef, out bool visible, Pawn? pawn = null)
        {
            Asks.Add((td, pawnDef, pawn != null));

            if (pawnDef.race.untrainableTags != null)
            {
                for (int i = 0; i < pawnDef.race.untrainableTags.Count; i++)
                {
                    if (td.MatchesTag(pawnDef.race.untrainableTags[i]))
                    {
                        visible = false;
                        return false;
                    }
                }
            }

            if (ModsConfig.OdysseyActive && td.specialTrainable)
            {
                List<TrainableDef>? specialTrainables = pawnDef.race.specialTrainables;

                if (specialTrainables == null || !specialTrainables.Contains(td))
                {
                    visible = false;
                    return false;
                }
            }

            float num = pawn?.BodySize ?? pawnDef.race.baseBodySize;
            string text = pawn?.LabelShort ?? pawnDef.label!;
            TrainabilityDef? trainabilityDef = TrainableUtility.GetTrainability(pawn) ?? pawnDef.race.trainability;

            if (pawnDef.race.trainableTags != null)
            {
                for (int j = 0; j < pawnDef.race.trainableTags.Count; j++)
                {
                    if (td.MatchesTag(pawnDef.race.trainableTags[j]))
                    {
                        if (num < td.minBodySize)
                        {
                            visible = true;
                            return new AcceptanceReport("CannotTrainTooSmall".Translate(text!).Resolve());
                        }

                        visible = true;
                        return true;
                    }
                }
            }

            if (!td.defaultTrainable && !td.specialTrainable)
            {
                visible = false;
                return false;
            }

            if (num < td.minBodySize)
            {
                visible = true;
                return new AcceptanceReport("CannotTrainTooSmall".Translate(text!).Resolve());
            }

            if (td.requiredTrainability != null && trainabilityDef!.intelligenceOrder < td.requiredTrainability.intelligenceOrder)
            {
                visible = true;
                return new AcceptanceReport("CannotTrainNotSmartEnough".Translate(td.requiredTrainability.label!).Resolve());
            }

            visible = true;
            return true;
        }
    }
}
