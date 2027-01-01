namespace ASM;

/// <summary>The V2 file conversion of the age threshold rule.</summary>
public class V2AgeThresholdRuleConverter : V2PriorityRuleConverter<AgeThresholdRulePreset, V2AgeThresholdRulePreset>
{
    protected override V2AgeThresholdRulePreset ToFileModel(AgeThresholdRulePreset dto) => new() { AtLeast = dto.AtLeast, Years = dto.Years };

    protected override AgeThresholdRulePreset ToDto(V2AgeThresholdRulePreset file) => new() { AtLeast = file.AtLeast, Years = file.Years };
}
