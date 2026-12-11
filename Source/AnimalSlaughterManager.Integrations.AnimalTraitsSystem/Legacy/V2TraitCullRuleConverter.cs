using System;

namespace ASM;

/// <summary>The V2 file conversion of the trait force-cull rule as the presets had it before the condition rules.
/// Delete together with the rest of the Legacy folder.</summary>
[Obsolete]
public class V2TraitCullRuleConverter : V2SpecialRuleConverter<TraitCullRulePreset, V2TraitCullRulePreset>
{
    protected override V2TraitCullRulePreset ToFileModel(TraitCullRulePreset dto) => new()
    {
        trait = dto.trait,
        ageScope = dto.ageScope,
        genderScope = dto.genderScope,
    };

    protected override TraitCullRulePreset ToDto(V2TraitCullRulePreset file) => new()
    {
        trait = file.trait,
        ageScope = file.ageScope,
        genderScope = file.genderScope,
    };
}
