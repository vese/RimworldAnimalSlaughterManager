using Verse;

namespace ASM;

/// <summary>
/// A kind's slice of a version-1 file, brought to the kind's own buckets. Every version-1 file was written before a
/// kind without sexes had buckets of its own: what its slice keeps in the females' lists and directions were that
/// kind's working lists and directions. For such a kind — told by the animal the slice names — they go into its two,
/// where a file of the current version keeps them; the males' lists and directions, that never applied to the kind, go.
/// A kind with sexes, or one the game no longer has, is left as read.
/// </summary>
internal static class V1KindSlicesHelper
{
    public static KindPreset ToOwnBuckets(KindPreset slice)
    {
        var animal = (ThingDef?)GenDefDatabase.GetDef(typeof(ThingDef), slice.AnimalDefName, false);

        if (!KindSexHelper.IsSexless(animal))
        {
            return slice;
        }

        foreach (var (own, females) in RuleBuckets.SexlessWithFemales)
        {
            slice.Preferences.SetBucket(own, slice.Preferences.GetBucket(females));
            slice.Priorities.SetBucket(own, slice.Priorities.GetBucket(females));
            slice.Preferences.SetBucket(females, SlaughterPreference.OldestFirst);
            slice.Priorities.SetBucket(females, []);
        }

        foreach (var bucket in new[] { RuleBucket.AdultMale, RuleBucket.YoungMale })
        {
            slice.Preferences.SetBucket(bucket, SlaughterPreference.OldestFirst);
            slice.Priorities.SetBucket(bucket, []);
        }

        return slice;
    }
}
