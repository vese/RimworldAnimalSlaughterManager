namespace ASM;

/// <summary>
/// What a Load from a preset of a broader scope takes — the source of the slice applied to the window's target: the
/// kind of an All-scope preset whose slice is read (null: none is chosen — the preset's own kind), and the bucket
/// of that kind's slice a list window takes (null: the window has no buckets).
/// </summary>
public sealed class PresetLoadSource
{
    /// <summary>The defName of the kind of the preset whose slice is loaded; null — the preset's own kind.</summary>
    public string? KindDefName { get; set; }

    /// <summary>The bucket of the kind's slice a list window loads; null outside a list window.</summary>
    public RuleBucket? Bucket { get; set; }
}
