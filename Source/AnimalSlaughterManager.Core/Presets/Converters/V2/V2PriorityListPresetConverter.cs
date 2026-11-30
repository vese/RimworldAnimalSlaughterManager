using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>The version-2 conversion of a priority rule list (the Settings rule DTOs).</summary>
public class V2PriorityListPresetConverter : IV2PresetConverter<PriorityListPreset>
{
    public PresetFile ToFile(PriorityListPreset model, PresetScope scope, string? bucket = null) => new()
    {
        Version = PresetFormat.CurrentVersion,
        Scope = scope,
        Bucket = bucket,
        Type = V2PriorityListPreset.FileTypeName,
        Content = PresetSerializer.SerializeContent(new V2PriorityListPreset { Rules = [.. model.Rules.Select(V2RuleConversion.ToFile).OfType<V2RulePreset>()] })
    };

    public PriorityListPreset? ToModel(PresetFile file, ThingDef? targetDef = null) =>
        PresetSerializer.DeserializeContent<V2PriorityListPreset>(file, V2PriorityListPreset.FileTypeName) is { } content
            ? new PriorityListPreset { Rules = [.. content.Rules.Select(V2RuleConversion.ToModel).OfType<BasePriorityRulePreset>()] }
            : null;
}
