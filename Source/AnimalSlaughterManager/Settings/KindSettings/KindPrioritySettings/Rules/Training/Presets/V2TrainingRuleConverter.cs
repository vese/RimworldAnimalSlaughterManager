namespace ASM;

/// <summary>The V2 file conversion of the training priority rule.</summary>
public class V2TrainingRuleConverter : V2PriorityRuleConverter<TrainingRulePreset, V2TrainingRulePreset>
{
    protected override V2TrainingRulePreset ToFileModel(TrainingRulePreset dto) => new() { Has = dto.Has, Trainable = dto.Trainable };

    protected override TrainingRulePreset ToDto(V2TrainingRulePreset file) => new() { Has = file.Has, Trainable = file.Trainable };
}
