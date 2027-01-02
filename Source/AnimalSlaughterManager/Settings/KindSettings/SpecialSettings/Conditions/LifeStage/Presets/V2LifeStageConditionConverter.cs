namespace ASM;

/// <summary>The V2 file conversion of the life-stage condition.</summary>
public class V2LifeStageConditionConverter : V2ConditionConverter<LifeStageConditionPreset, V2LifeStageConditionPreset>
{
    protected override V2LifeStageConditionPreset ToFileModel(LifeStageConditionPreset dto) => new() { Has = dto.Has, LifeStage = dto.LifeStage };

    protected override LifeStageConditionPreset ToDto(V2LifeStageConditionPreset file) => new() { Has = file.Has, LifeStage = file.LifeStage };
}
