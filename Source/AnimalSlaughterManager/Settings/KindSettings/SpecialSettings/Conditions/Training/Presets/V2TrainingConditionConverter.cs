namespace ASM;

/// <summary>The V2 file conversion of the trainable condition.</summary>
public class V2TrainingConditionConverter : V2ConditionConverter<TrainingConditionPreset, V2TrainingConditionPreset>
{
    protected override V2TrainingConditionPreset ToFileModel(TrainingConditionPreset dto) => new() { Has = dto.Has, Trainable = dto.Trainable };

    protected override TrainingConditionPreset ToDto(V2TrainingConditionPreset file) => new() { Has = file.Has, Trainable = file.Trainable };
}
