using Verse;

namespace ASM;

/// <summary>What the integration reads off a pawn: a trait is a hediff.</summary>
public static class PawnExtensions
{
    /// <summary>Whether the pawn carries the trait; a missing pawn or trait — no.</summary>
    public static bool HasTrait(this Pawn? pawn, HediffDef? trait) =>
        pawn != null && trait != null && (pawn.health?.hediffSet?.HasHediff(trait) ?? false);
}
