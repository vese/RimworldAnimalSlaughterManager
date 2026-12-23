using RimWorld;
using System;
using System.Reflection;
using Verse;

namespace ASM;

/// <summary>
/// RimWorld.PregnancyUtility with eggs: a "pregnant" animal for the slaughter engine is a mammal with the Pregnant
/// hediff or an egg-layer carrying a fertilized egg. The vanilla one knows no eggs, hence this class beside it.
/// </summary>
public static class PregnancyAndEggUtility
{
    private static readonly FieldInfo? EggProgressField = typeof(CompEggLayer).GetField("eggProgress", BindingFlags.NonPublic | BindingFlags.Instance);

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

        return HasFertilizedEgg(p);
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

        return HasFertilizedEgg(p) ? GetEggProgress(p) : 0f;
    }

    // CompEggLayer keeps its fertilization count private; its public NextEggType answers by that
    // count, so the egg about to be laid tells whether the layer carries a fertilized one.
    private static bool HasFertilizedEgg(Pawn? p) =>
        p?.TryGetComp<CompEggLayer>() is { } egg && egg.NextEggType() == egg.Props.eggFertilizedDef;

    // The progress (0..1) of the egg the pawn's egg layer is forming. CompEggLayer.eggProgress is
    // private — RimWorld exposes no public accessor for an in-progress egg — so it is read via
    // reflection. Returns 0 for a pawn without an egg layer or when unavailable.
    private static float GetEggProgress(Pawn? p)
    {
        var egg = p?.TryGetComp<CompEggLayer>();

        if (egg == null)
        {
            return 0f;
        }

        if (EggProgressField == null)
        {
            ReportEggProgress(p, "CompEggLayer.eggProgress is not found");
            return 0f;
        }

        try
        {
            return (float)EggProgressField.GetValue(egg)!;
        }
        catch (Exception ex)
        {
            ReportEggProgress(p, $"it could not be read: {ex}");
            return 0f;
        }
    }

    // One line for the whole session, with the animal's map: outside the maps the animal has none, and the line goes without it.
    private static void ReportEggProgress(Pawn? p, string what)
    {
        if (eggProgressReported)
        {
            return;
        }

        eggProgressReported = true;
        LogHelper.Error(p?.Map, $"The progress of a forming egg reads as 0 — {what}; pregnant egg-layers keep no \"closest to birth first\" order.");
    }
}
