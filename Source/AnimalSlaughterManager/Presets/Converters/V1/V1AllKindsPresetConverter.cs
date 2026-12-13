using System;
using Verse;

namespace ASM;

/// <summary>
/// The version-1 conversion of the all-kinds Settings model: the old formats through Legacy, the raw text being the
/// file's content.
/// </summary>
public class V1AllKindsPresetConverter : IV1PresetConverter<AllKindsPreset>
{
    public PresetFile ToFile(AllKindsPreset model, PresetScope scope, string? bucket = null) =>
        throw new NotSupportedException("The version-1 formats are read-only.");

    public AllKindsPreset? ToModel(PresetFile file, ThingDef? targetDef = null)
    {
#pragma warning disable CS0612, CS0618
        var model = LegacyPresets.TryReadAll(file.Content, file.Source);
#pragma warning restore CS0612, CS0618

        // Every version-1 file was written before a kind without sexes had buckets of its own: what it has for such a
        // kind stood in the females' lists and directions — they are the kind's own here.
        if (model != null)
        {
            foreach (var kind in model.Kinds)
            {
                V1KindSlicesHelper.ToOwnBuckets(kind);
            }
        }

        return model;
    }
}
