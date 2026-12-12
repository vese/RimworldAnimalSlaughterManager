namespace ASM;

/// <summary>The V2 file conversion of the general training level condition.</summary>
public class V2TrainingGeneralConditionConverter : V2ConditionConverter<TrainingGeneralConditionPreset, V2TrainingGeneralConditionPreset>
{
    protected override V2TrainingGeneralConditionPreset ToFileModel(TrainingGeneralConditionPreset dto) => new() { Type = dto.Type };

    protected override TrainingGeneralConditionPreset ToDto(V2TrainingGeneralConditionPreset file) => new() { Type = file.Type };
}
