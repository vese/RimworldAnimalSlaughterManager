using Verse;

namespace ASM;

/// <summary>
/// Tie-breaker signals of one animal for the bucket sort (cull earlier: fewer good, more bad); the core sums every
/// implementation's.
/// </summary>
public interface IPawnSlaughterSignals
{
    (int Good, int Bad) GetSignals(Pawn pawn);
}
