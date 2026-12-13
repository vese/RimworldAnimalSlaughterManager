using System;

namespace ASM;

/// <summary>The V2 file conversion of the trait protection rule as the presets had it before the condition rules.
/// Delete together with the rest of the Legacy folder.</summary>
[Obsolete]
public class V2TraitProtectRuleConverter : V2SpecialRuleConverter<TraitProtectRulePreset, V2TraitProtectRulePreset>
{
    protected override V2TraitProtectRulePreset ToFileModel(TraitProtectRulePreset dto) => new()
    {
        trait = dto.trait,
        keepCount = dto.keepCount,
        ageScope = dto.ageScope,
        genderScope = dto.genderScope,
    };

    protected override TraitProtectRulePreset ToDto(V2TraitProtectRulePreset file) => new()
    {
        trait = file.trait,
        keepCount = file.keepCount,
        ageScope = file.ageScope,
        genderScope = file.genderScope,
    };
}
