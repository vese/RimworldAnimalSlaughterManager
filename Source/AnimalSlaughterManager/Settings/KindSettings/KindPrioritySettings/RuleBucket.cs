using Verse;

namespace ASM;

/// <summary>
/// One of the buckets a kind's rule lists and age directions are kept by: adult males, young males, adult females,
/// young females — and, for a kind without sexes (KindSex.IsSexless), the kind's own two, its adults and young. Those
/// are buckets of their own, not the females': a kind without sexes has the two alone, and its males' and females'
/// buckets are not used; a kind with sexes has the four.
/// </summary>
public enum RuleBucket
{
    AdultMale,
    YoungMale,
    AdultFemale,
    YoungFemale,
    AdultSexless,
    YoungSexless
}

/// <summary>The sex a bucket is by: the kind's males, its females — or the kind itself, that has no sexes.</summary>
public enum BucketSex
{
    Female,
    Male,
    Sexless
}

public static class RuleBuckets
{
    /// <summary>The sex the bucket is by.</summary>
    public static BucketSex Sex(RuleBucket bucket) => bucket switch
    {
        RuleBucket.AdultMale or RuleBucket.YoungMale => BucketSex.Male,
        RuleBucket.AdultSexless or RuleBucket.YoungSexless => BucketSex.Sexless,
        _ => BucketSex.Female
    };

    /// <summary>The bucket's age group; adult means reproductive.</summary>
    public static bool Adult(RuleBucket bucket) => bucket is RuleBucket.AdultMale or RuleBucket.AdultFemale or RuleBucket.AdultSexless;

    /// <summary>
    /// The two buckets of a kind without sexes, each with the females' of the same age: a save or a file written before
    /// such a kind had buckets of its own kept its lists and directions in the females' ones.
    /// </summary>
    public static readonly (RuleBucket Own, RuleBucket Females)[] SexlessWithFemales =
    [
        (RuleBucket.AdultSexless, RuleBucket.AdultFemale),
        (RuleBucket.YoungSexless, RuleBucket.YoungFemale)
    ];

    /// <summary>One of the four buckets of a kind with sexes, by the keys the settings have always named them by.</summary>
    public static RuleBucket Of(bool male, bool adult) => (male, adult) switch
    {
        (true, true) => RuleBucket.AdultMale,
        (true, false) => RuleBucket.YoungMale,
        (false, true) => RuleBucket.AdultFemale,
        _ => RuleBucket.YoungFemale
    };

    /// <summary>
    /// The bucket an animal of the kind is in; null for an animal of a sex for a kind without sexes, which the kind's
    /// buckets don't have. An animal without a sex of a kind with sexes is put among its females, as it was before the
    /// kinds without sexes had buckets of their own.
    /// </summary>
    public static RuleBucket? Of(ThingDef kind, Pawn pawn)
    {
        var adult = pawn.ageTracker.CurLifeStage.reproductive;

        if (!KindSex.IsSexless(kind))
        {
            return Of(pawn.gender == Gender.Male, adult);
        }

        return pawn.gender == Gender.None ? (adult ? RuleBucket.AdultSexless : RuleBucket.YoungSexless) : null;
    }
}
