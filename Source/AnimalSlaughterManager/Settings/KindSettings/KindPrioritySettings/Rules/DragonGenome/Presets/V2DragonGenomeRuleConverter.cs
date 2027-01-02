namespace ASM;

/// <summary>The V2 file conversion of the Dragon Genome priority rule.</summary>
public class V2DragonGenomeRuleConverter : V2PriorityRuleConverter<DragonGenomeRulePreset, V2DragonGenomeRulePreset>
{
    protected override V2DragonGenomeRulePreset ToFileModel(DragonGenomeRulePreset dto) => new() { Has = dto.Has };

    protected override DragonGenomeRulePreset ToDto(V2DragonGenomeRulePreset file) => new() { Has = file.Has };
}
