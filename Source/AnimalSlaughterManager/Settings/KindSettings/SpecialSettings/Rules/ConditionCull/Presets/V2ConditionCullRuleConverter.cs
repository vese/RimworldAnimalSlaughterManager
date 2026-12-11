using System;

namespace ASM;

/// <summary>The V2 file conversion of the force-cull condition rule.</summary>
public class V2ConditionCullRuleConverter : V2SpecialRuleConverter<ConditionCullRulePreset, V2ConditionCullRulePreset>
{
    protected override V2ConditionCullRulePreset ToFileModel(ConditionCullRulePreset dto) => new()
    {
        Condition = dto.Condition is { } condition ? V2RuleConversion.ToFile(condition) : null,
        AgeScope = dto.AgeScope.ToString(),
        GenderScope = dto.GenderScope.ToString()
    };

    // An absent or unknown name of the file leaves the widest scope.
    protected override ConditionCullRulePreset ToDto(V2ConditionCullRulePreset file)
    {
        Enum.TryParse(file.AgeScope, out AgeScope ageScope);
        Enum.TryParse(file.GenderScope, out GenderScope genderScope);

        return new ConditionCullRulePreset
        {
            Condition = file.Condition is { } condition ? V2RuleConversion.ToCondition(condition) : null,
            AgeScope = ageScope,
            GenderScope = genderScope
        };
    }
}
