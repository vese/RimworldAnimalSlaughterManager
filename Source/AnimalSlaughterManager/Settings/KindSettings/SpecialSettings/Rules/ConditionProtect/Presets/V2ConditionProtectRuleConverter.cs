using System;

namespace ASM;

/// <summary>The V2 file conversion of the protection condition rule.</summary>
public class V2ConditionProtectRuleConverter : V2SpecialRuleConverter<ConditionProtectRulePreset, V2ConditionProtectRulePreset>
{
    protected override V2ConditionProtectRulePreset ToFileModel(ConditionProtectRulePreset dto) => new()
    {
        Condition = dto.Condition is { } condition ? V2RuleConversion.ToFile(condition) : null,
        KeepCount = dto.KeepCount,
        AgeScope = dto.AgeScope.ToString(),
        GenderScope = dto.GenderScope.ToString()
    };

    // An absent or unknown name of the file leaves the widest scope.
    protected override ConditionProtectRulePreset ToDto(V2ConditionProtectRulePreset file)
    {
        Enum.TryParse(file.AgeScope, out AgeScope ageScope);
        Enum.TryParse(file.GenderScope, out GenderScope genderScope);

        return new ConditionProtectRulePreset
        {
            Condition = file.Condition is { } condition ? V2RuleConversion.ToCondition(condition) : null,
            KeepCount = file.KeepCount,
            AgeScope = ageScope,
            GenderScope = genderScope
        };
    }
}
