using Verse;

namespace ASM;

/// <summary>
/// One dimension of the slaughter tie-breaker signal of an animal for the bucket sort: a source gives the animal's
/// value of its dimension, from -1 (cull first) to 1 (cull last); the core counts the animal's signal as the weighted
/// mean of the measurements — every registered source under its dimension and the diseases — by the weights of the mod's
/// settings (Specs/slaughter-list.md, «Сигнал животного», «Веса измерений в настройках мода»). A source without data gives 0.
/// </summary>
public interface IPawnSlaughterSignals
{
    /// <summary>
    /// The source's short name: the log of the cull choice names the source's part of the animal's signal by it.
    /// </summary>
    string Name { get; }

    /// <summary>The dimension the source measures: the core takes its weight from the mod's settings by it. A source
    /// built against the former contract — without this member — is read as a failed one: no data, 0.</summary>
    SlaughterSignalDimension Dimension { get; }

    /// <summary>The animal's value of the source's dimension, from -1 to 1; 0 when the source has no data for it.</summary>
    float GetSignals(Pawn pawn);
}
