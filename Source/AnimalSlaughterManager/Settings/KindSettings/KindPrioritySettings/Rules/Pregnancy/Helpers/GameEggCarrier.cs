using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>
/// The game's egg carrier: RimWorld.CompEggLayer, the first carrier the pawn is asked for. Its fertilization
/// count is private; its public NextEggType answers by that count, so the egg about to be laid tells whether
/// the layer carries a fertilized one.
/// </summary>
internal sealed class GameEggCarrier : IEggCarrier
{
    private readonly Pawn? pawn;
    private readonly CompEggLayer egg;

    private GameEggCarrier(Pawn? pawn, CompEggLayer egg)
    {
        this.pawn = pawn;
        this.egg = egg;
    }

    // The typed lookup of the pawn's components: a layer is found on a pawn that has one, null otherwise —
    // like the helper's answer before the carriers, without an error.
    public static GameEggCarrier? GetCarrier(Pawn? p)
    {
        var egg = p?.TryGetComp<CompEggLayer>();
        return egg == null ? null : new GameEggCarrier(p, egg);
    }

    public bool HasFertilizedEgg => egg.NextEggType() == egg.Props.eggFertilizedDef;

    public float GetProgress()
    {
        var field = PregnancyAndEggUtility.EggProgressField;

        if (field == null)
        {
            PregnancyAndEggUtility.ReportEggRead(pawn, "The progress of a forming egg reads as 0 — CompEggLayer.eggProgress is not found; pregnant egg-layers keep no \"closest to birth first\" order.");
            return 0f;
        }

        try
        {
            return (float)field.GetValue(egg)!;
        }
        catch (Exception ex)
        {
            PregnancyAndEggUtility.ReportEggRead(pawn, $"The progress of a forming egg reads as 0 — it could not be read: {ex}; pregnant egg-layers keep no \"closest to birth first\" order.");
            return 0f;
        }
    }
}
