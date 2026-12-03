using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>One sex × age bucket of a kind's slaughter candidates: the vanilla limit (-1 =
/// unlimited), how much of it the protected animals already fill, and the candidates
/// themselves, ordered front = culled first.</summary>
internal sealed class CullBucket(Gender gender, bool adult, int limit)
{
    public List<Pawn> Pawns { get; } = [];
    public bool Male => gender == Gender.Male;
    public bool Adult => adult;
    public int Limit => limit;
    public int ProtectedCount { get; set; }

    /// <summary>Whether the animal belongs to this bucket: its sex, and as the age group
    /// whether it is reproductive.</summary>
    public bool Matches(Pawn pawn) =>
        gender == pawn.gender && adult == pawn.ageTracker.CurLifeStage.reproductive;
}
