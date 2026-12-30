using System.Collections.Generic;

namespace ASM;

/// <summary>The map's full preset: every customized kind's slice. Built and read by
/// SlaughterSettings.ToPreset/FromPreset.</summary>
public class AllKindsPreset : BasePreset
{
    public List<KindPreset> Kinds { get; init; } = [];
}
