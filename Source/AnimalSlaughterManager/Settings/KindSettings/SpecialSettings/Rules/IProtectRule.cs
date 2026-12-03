using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// A protection-list element that selects its own stock: the animals it picks are never slaughtered (it overrides even
/// force-cull) and count toward the limits.
/// </summary>
public interface IProtectRule : ISpecialRule
{
    /// <summary>
    /// The animals this rule keeps among the kind's pawns, which come most worth keeping first (by the age
    /// preferences).
    /// </summary>
    List<Pawn> SelectProtected(List<Pawn> kindPawns);
}
