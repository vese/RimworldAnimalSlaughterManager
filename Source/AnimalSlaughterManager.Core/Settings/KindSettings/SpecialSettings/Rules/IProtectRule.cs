using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>A protection-list element that selects its own reserved stock: the animals it
/// picks are never slaughtered (it overrides even force-cull) and count toward the cull
/// thresholds. The protection list's elements implement this, so the pipeline can reserve
/// their stock.</summary>
public interface IProtectRule : ISpecialRule
{
    /// <summary>The animals this rule reserves among the kind's pawns. They come most worth
    /// keeping first — by the kind's age preferences — so the rule takes its stock in that
    /// order.</summary>
    List<Pawn> SelectKeepReserved(List<Pawn> kindPawns);
}
