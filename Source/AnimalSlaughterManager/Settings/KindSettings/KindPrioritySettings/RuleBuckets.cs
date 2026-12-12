using Verse;

namespace ASM;

/// <summary>The buckets of RuleBucket: which ones a kind has, which one an animal is in, its age group.</summary>
public static class RuleBuckets
{
    /// <summary>True for one of the two buckets of a kind without sexes.</summary>
    public static bool Sexless(RuleBucket bucket) => bucket is RuleBucket.AdultSexless or RuleBucket.YoungSexless;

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
