namespace ASM;

/// <summary>The V2 file conversion of the age threshold condition.</summary>
public class V2AgeThresholdConditionConverter : V2ConditionConverter<AgeThresholdConditionPreset, V2AgeThresholdConditionPreset>
{
    protected override V2AgeThresholdConditionPreset ToFileModel(AgeThresholdConditionPreset dto) => new() { AtLeast = dto.AtLeast, Years = dto.Years };

    protected override AgeThresholdConditionPreset ToDto(V2AgeThresholdConditionPreset file) => new() { AtLeast = file.AtLeast, Years = file.Years };
}
