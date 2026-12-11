using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>The age×sex buckets of the PriorityList scope and their folder names (the version-1 layout keeps
/// them). A kind without a sex keeps its two lists in the not-male folders, AdultFemale and YoungFemale.</summary>
public static class PriorityPresetBuckets
{
    private static readonly Dictionary<(bool Male, bool Adult), string> bucketsMap = new()
    {
        [(true, true)] = "AdultMale",
        [(true, false)] = "YoungMale",
        [(false, true)] = "AdultFemale",
        [(false, false)] = "YoungFemale",
    };

    private static readonly Dictionary<string, (bool Male, bool Adult)> keysMap = bucketsMap.ToDictionary(kv => kv.Value, kv => kv.Key);

    /// <summary>The age×sex bucket's folder name.</summary>
    public static string GetBucket((bool Male, bool Adult) bucket) => bucketsMap[bucket];

    /// <summary>The age×sex keys of a folder name; null when the folder is not one of the buckets.</summary>
    public static (bool Male, bool Adult)? GetKey(string? folder) =>
        folder != null && keysMap.TryGetValue(folder, out var keys) ? keys : null;
}
