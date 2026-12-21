using Verse;

namespace ASM;

/// <summary>
/// One dimension of the slaughter tie-breaker signal of an animal for the bucket sort: a source gives the animal's
/// value of its dimension, from -1 (cull first) to 1 (cull last); the core counts the animal's signal as the mean of
/// the values of every registered source (Specs/slaughter-list.md, «Сигнал животного»). A source without data gives 0.
/// </summary>
public interface IPawnSlaughterSignals
{
    /// <summary>
    /// The source's short name: the log of the cull choice names the source's part of the animal's signal by it.
    /// </summary>
    string Name { get; }

    /// <summary>The animal's value of the source's dimension, from -1 to 1; 0 when the source has no data for it.</summary>
    float GetSignals(Pawn pawn);
}
