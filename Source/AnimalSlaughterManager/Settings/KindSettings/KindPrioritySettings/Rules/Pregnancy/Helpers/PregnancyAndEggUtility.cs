using RimWorld;
using System;
using System.Reflection;
using Verse;

namespace ASM;

/// <summary>
/// RimWorld.PregnancyUtility with eggs: a "pregnant" animal for the slaughter engine is a mammal with the Pregnant
/// hediff or an egg-layer carrying a fertilized egg. The vanilla one knows no eggs, hence this class beside it.
/// The egg is asked of the animal's first egg carrier (IEggCarrier): the game's CompEggLayer, then the framework's
/// CompExplodingEggLayer — a carrier of another mod is one more of them beside these two.
/// </summary>
public static class PregnancyAndEggUtility
{
    // The game egg layer's progress field, looked up once. Internal: the game's carrier reads the forming egg
    // through it, and a harness clears it by name to play an egg the mod cannot read.
    internal static readonly FieldInfo? EggProgressField = typeof(CompEggLayer).GetField("eggProgress", BindingFlags.NonPublic | BindingFlags.Instance);

    // The egg progress fails for every pawn or for none; one report is enough — it names the map of the first animal.
    private static bool eggProgressReported;

    // "Pregnant" for slaughter purposes: a mammal with the Pregnant hediff, or an egg-layer
    // carrying a fertilized egg. An unfertilized egg is just food, and a laying female has one
    // forming nearly all the time, so counting it would spare every layer for good.
    public static bool IsPregnantOrCarryingEgg(Pawn? p)
    {
        if (p == null)
        {
            return false;
        }

        var hs = p.health?.hediffSet;

        if (hs != null && hs.HasHediff(HediffDefOf.Pregnant))
        {
            return true;
        }

        return GetEggCarrier(p)?.HasFertilizedEgg == true;
    }

    // Pregnancy "severity" for ordering the pregnant bucket: the Pregnant hediff severity, or for
    // an egg-layer with a fertilized egg its progress (0..1). Otherwise 0.
    public static float GetPregnancyProgress(Pawn p)
    {
        var preg = p.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Pregnant);

        if (preg != null)
        {
            return preg.Severity;
        }

        var carrier = GetEggCarrier(p);
        return carrier != null && carrier.HasFertilizedEgg ? carrier.GetProgress() : 0f;
    }

    // The animal's first egg carrier: the game's egg layer, then the framework's component. A mod with its own
    // egg layer adds a carrier beside these two, not branches in the two methods above.
    private static IEggCarrier? GetEggCarrier(Pawn? p) =>
        (IEggCarrier?)GameEggCarrier.GetCarrier(p) ?? FrameworkEggCarrier.GetCarrier(p);

    // One line for the whole session, with the animal's map: outside the maps the animal has none, and the line goes without it.
    internal static void ReportEggRead(Pawn? p, string line)
    {
        if (eggProgressReported)
        {
            return;
        }

        eggProgressReported = true;
        LogHelper.Error(p?.Map, line);
    }
}
