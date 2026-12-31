using System;
using Verse;

namespace ASM;

/// <summary>
/// Tie-breaker signals of the bucket sort by the animal's genetic traits of Animal Genetics (Specs/slaughter-list.md,
/// «Сигналы по генетическим чертам»): of the animals of one rank the one with the worse genetic traits is culled first.
/// Every genetic trait the mod counts gives its deviation from the norm (100 %) in norms — from -1 to 1 —; the wildness
/// is counted by the value the mod itself counts it by (1 / the value: a larger value is the better one). The source's
/// value is their mean, one dimension of the animal's signal, of the same range as the traits of Animal Traits System.
/// </summary>
public sealed class GeneticTraitSlaughterSignals : IPawnSlaughterSignals
{
    /// <summary>The measurement this source brings and measures — the genetic traits of Animal Genetics: its identifier, the
    /// keys of the label and the tooltip of its slider in the settings window and its place among the measurements. The
    /// core keeps the weight of the signal by the identifier and draws the slider while a source names the measurement.</summary>
    public static readonly SlaughterMeasurement GeneticTraitsMeasurement = new("AnimalGenetics.geneticTraits", ASMKeys.SettingSignalWeightGeneticTraits, ASMKeys.SettingSignalWeightGeneticTraitsDesc, order: 20);

    public string Name => "genetic traits";

    public SlaughterMeasurement? Measurement => GeneticTraitsMeasurement;

    public float GetSignals(Pawn pawn)
    {
        float sum = 0f;
        int count = 0;

        // Every genetic trait the mod counts for the animal now; the yield one has no meaning for a kind with nothing
        // to gather — the same list the mod's own mean goes by.
        foreach (var geneticTrait in AgApi.GetGeneticTraits())
        {
            if (AgApi.IsYieldGeneticTrait(geneticTrait) && (pawn.def == null || !AgApi.IsGatherable(pawn.def)))
            {
                continue;
            }

            // An unreadable value — no finite number in the record — is the norm: no deviation.
            float value = AgApi.TryGetGeneticTraitValue(pawn, geneticTrait, out var read) ? read : 1f;
            sum += GetDeviation(value, AgApi.IsGeneticTraitInverted(geneticTrait));
            count++;
        }

        // No genetic trait the mod counts for the animal: no data, the norm.
        float mean = count == 0 ? 0f : sum / count;

        return mean;
    }

    // The genetic trait's deviation from the norm in norms, cut to the range of the signal. Of an inverted genetic trait
    // (the wildness) the value is the one the mod itself counts by — 1 / max(значение, 0.1), as in its
    // MarketValueCalculator —, so a larger value of the record is the better one; the deviation is taken from that value
    // by the common rule.
    private static float GetDeviation(float value, bool inverted) =>
        inverted ? Math.Max(-1f, Math.Min(1f, 1f / Math.Max(value, 0.1f) - 1f)) : Math.Max(-1f, Math.Min(1f, value - 1f));
}
