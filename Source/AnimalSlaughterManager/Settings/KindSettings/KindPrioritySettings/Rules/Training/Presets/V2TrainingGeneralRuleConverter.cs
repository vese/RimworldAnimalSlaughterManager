namespace ASM;

/// <summary>The V2 file conversion of the TrainingGeneral priority rule.</summary>
public class V2TrainingGeneralRuleConverter : V2PriorityRuleConverter<TrainingGeneralRulePreset, V2TrainingGeneralRulePreset>
{
    protected override V2TrainingGeneralRulePreset ToFileModel(TrainingGeneralRulePreset dto) => new() { Type = dto.Type };

    protected override TrainingGeneralRulePreset ToDto(V2TrainingGeneralRulePreset file) => new() { Type = file.Type };
}
