using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>One sex × age bucket of a kind's slaughter candidates: the vanilla limit (-1 =
/// unlimited), how much of it the protected animals already fill, and the candidates
/// themselves, ordered front = culled first. The two not-male buckets of a kind without sexes
/// (KindSexHelper.IsSexless) are of Gender.None: each is a bucket of the kind's own (Rules), with
/// its own rule list and age preference.</summary>
internal sealed class CullBucket(Gender gender, bool adult, int limit)
{
    public List<Pawn> Pawns { get; } = [];
    public bool Male => gender == Gender.Male;
    /// <summary>Whether the bucket is one of a kind without sexes.</summary>
    public bool Sexless => gender == Gender.None;
    public bool Adult => adult;
    /// <summary>Whose rule list and age preference order the bucket: the kind's adults or young without sexes, or
    /// one of the four of a kind with sexes.</summary>
    public RuleBucket Rules => Sexless ? (adult ? RuleBucket.AdultSexless : RuleBucket.YoungSexless) : RuleBuckets.GetBucket(Male, adult);
    public int Limit => limit;
    public int ProtectedCount { get; set; }

    /// <summary>Whether the animal belongs to this bucket: its sex, and as the age group
    /// whether it is reproductive.</summary>
    public bool Matches(Pawn pawn) =>
        gender == pawn.gender && adult == pawn.ageTracker.CurLifeStage.reproductive;
}
