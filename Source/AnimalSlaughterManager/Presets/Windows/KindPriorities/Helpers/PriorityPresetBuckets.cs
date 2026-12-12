using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>The buckets of the PriorityList scope and their folder names (the version-1 layout keeps the four of a
/// kind with sexes); a kind without sexes has two folders of its own.</summary>
public static class PriorityPresetBuckets
{
    private static readonly Dictionary<RuleBucket, string> bucketsMap = new()
    {
        [RuleBucket.AdultMale] = "AdultMale",
        [RuleBucket.YoungMale] = "YoungMale",
        [RuleBucket.AdultFemale] = "AdultFemale",
        [RuleBucket.YoungFemale] = "YoungFemale",
        [RuleBucket.AdultSexless] = "AdultSexless",
        [RuleBucket.YoungSexless] = "YoungSexless"
    };

    private static readonly Dictionary<string, RuleBucket> keysMap = bucketsMap.ToDictionary(kv => kv.Value, kv => kv.Key);

    /// <summary>The bucket's folder name.</summary>
    public static string GetBucket(RuleBucket bucket) => bucketsMap[bucket];

    /// <summary>The bucket of a folder name; null when the folder is not one of the buckets.</summary>
    public static RuleBucket? GetKey(string? folder) =>
        folder != null && keysMap.TryGetValue(folder, out var bucket) ? bucket : null;
}
