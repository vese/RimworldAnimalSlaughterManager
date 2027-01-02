namespace ASM;

/// <summary>The V2 file conversion of the life-stage priority rule.</summary>
public class V2LifeStageRuleConverter : V2PriorityRuleConverter<LifeStageRulePreset, V2LifeStageRulePreset>
{
    protected override V2LifeStageRulePreset ToFileModel(LifeStageRulePreset dto) => new() { Has = dto.Has, LifeStage = dto.LifeStage };

    protected override LifeStageRulePreset ToDto(V2LifeStageRulePreset file) => new() { Has = file.Has, LifeStage = file.LifeStage };
}
