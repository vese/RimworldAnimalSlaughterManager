using System.Linq;
using Verse;

namespace ASM;

/// <summary>The version-2 conversion of a special-rules list (the Settings-side typed
/// model).</summary>
public class V2SpecialListPresetConverter : IV2PresetConverter<SpecialListPreset>
{
    public PresetFile ToFile(SpecialListPreset model, PresetScope scope, string? bucket = null) => new()
    {
        Version = PresetFormat.CurrentVersion,
        Scope = scope,
        Bucket = bucket,
        Type = V2SpecialListPreset.FileTypeName,
        Content = PresetSerializer.SerializeContent(new V2SpecialListPreset
        {
            List = model.List,
            Rules = [.. model.Rules.Select(V2RuleConversion.ToFile).OfType<V2SpecialRulePreset>()]
        })
    };

    public SpecialListPreset? ToModel(PresetFile file, ThingDef? targetDef = null)
    {
        if (PresetSerializer.DeserializeContent<V2SpecialListPreset>(file, V2SpecialListPreset.FileTypeName) is not { } content)
        {
            return null;
        }

        return new SpecialListPreset
        {
            List = content.List,
            Rules = [.. content.Rules.Select(V2RuleConversion.ToModel).OfType<BaseSpecialRulePreset>()]
        };
    }
}
