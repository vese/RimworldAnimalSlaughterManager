using System;
using Verse;

namespace ASM;

/// <summary>
/// Tie-breaker signals of the bucket sort by the animal's genetic traits of Animal Genetics (Specs/slaughter-list.md,
/// «Сигналы по генетическим чертам»): of the animals of one rank the one with the worse genetic traits is culled first.
/// Every genetic trait the mod counts gives its deviation from the norm (100 %) in norms — from -1 to 1 —, the wildness
/// the other way round (a larger value is the worse one); the source's value is their mean, one dimension of the animal's
/// signal, of the same range as the traits of Animal Traits System.
/// </summary>
public sealed class GeneSlaughterSignals : IPawnSlaughterSignals
{
    public string Name => "genetic traits";

    public float GetSignals(Pawn pawn)
    {
        float sum = 0f;
        int count = 0;

        // Every genetic trait the mod counts for the animal now; the yield one has no meaning for a kind with nothing
        // to gather — the same list the mod's own mean goes by.
        foreach (var gene in AgApi.GetGenes())
        {
            if (AgApi.IsYieldGene(gene) && (pawn.def == null || !AgApi.IsGatherable(pawn.def)))
            {
                continue;
            }

            // An unreadable value — no finite number in the record — is the norm: no deviation.
            float value = AgApi.TryGetGeneValue(pawn, gene, out var read) ? read : 1f;
            sum += GetDeviation(value, AgApi.IsGeneInverted(gene));
            count++;
        }

        // No genetic trait the mod counts for the animal: no data, the norm.
        float mean = count == 0 ? 0f : sum / count;

        return mean;
    }

    // The genetic trait's deviation from the norm in norms, cut to the range of the signal; of an inverted genetic
    // trait (the wildness) the sign is turned: its larger value is the worse one.
    private static float GetDeviation(float value, bool inverted) =>
        inverted ? Math.Max(-1f, Math.Min(1f, 1f - value)) : Math.Max(-1f, Math.Min(1f, value - 1f));
}
