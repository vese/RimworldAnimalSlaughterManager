using System.Collections.Generic;

namespace ASM;

/// <summary>The two special lists as the buckets of the SpecialList scope and their folder names under SpecialList/
/// — the names of the lists' first release, kept so main's list presets are found where they lie.</summary>
public static class SpecialListPresetBuckets
{
    private static readonly Dictionary<SpecialListKind, string> buckets = new()
    {
        [SpecialListKind.Protect] = "Keep",
        [SpecialListKind.ForceCull] = "ForceCull",
    };

    /// <summary>The list's preset folder name.</summary>
    public static string GetBucket(SpecialListKind list) => buckets[list];
}
