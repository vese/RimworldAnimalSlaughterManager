using System;
using Verse;

namespace ASM;

/// <summary>
/// The version-1 conversion of one kind's Settings model: the old formats through Legacy; the file's scope and the
/// target def carry the slicing (the saved kind is the source, the target def the destination).
/// </summary>
public class V1KindPresetConverter : IV1PresetConverter<KindPreset>
{
    public PresetFile ToFile(KindPreset model, PresetScope scope, string? bucket = null) =>
        throw new NotSupportedException("The version-1 formats are read-only.");

    public KindPreset? ToModel(PresetFile file, ThingDef? targetDef = null)
    {
#pragma warning disable CS0612, CS0618
        var model = LegacyPresets.TryReadKind(file.Scope, file.Content, targetDef!, file.Source);
#pragma warning restore CS0612, CS0618

        // Every version-1 file was written before a kind without sexes had buckets of its own: what it has for such a
        // kind stood in the females' lists and directions — they are the kind's own here.
        return model is null ? null : V1KindSlicesHelper.ToOwnBuckets(model);
    }
}
