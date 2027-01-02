using System.Collections.Generic;

namespace ASM;

/// <summary>
/// What a Load from a preset of a broader scope takes — the source of the slice applied to the window's target: the
/// kind of an All-scope preset whose slice is read (null: none is chosen — the preset's own kind), the bucket of that
/// kind's slice a list window takes (null: the window has no buckets), the lists of the slice a kind's window takes
/// by their checkboxes, and the kinds with their lists the window of all settings takes by their checkboxes.
/// </summary>
public sealed class PresetLoadSource
{
    /// <summary>The defName of the kind of the preset whose slice is loaded; null — the preset's own kind.</summary>
    public string? KindDefName { get; set; }

    /// <summary>The bucket of the kind's slice a list window loads; null outside a list window.</summary>
    public RuleBucket? Bucket { get; set; }

    /// <summary>The lists of the chosen kind's slice a kind's window loads — the checkboxes on under the kind; the lists
    /// switched off are left as they are in the target. Null where the slice loads whole.</summary>
    public IReadOnlyCollection<RuleBucket>? Buckets { get; set; }

    /// <summary>The kinds the window of all settings loads from an All preset, by defName, with the lists of each that
    /// load — the checkboxes on under it; a kind switched off is left as it is, so are the lists switched off under a
    /// kind switched on. Null where the preset loads whole.</summary>
    public IReadOnlyDictionary<string, IReadOnlyCollection<RuleBucket>>? ListsOfKinds { get; set; }
}
