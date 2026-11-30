namespace ASM;

/// <summary>The V2 file conversion of the positive/negative-trait priority rule.</summary>
public class V2PriorityTraitGeneralRuleConverter : V2PriorityRuleConverter<PriorityTraitGeneralRulePreset, V2PriorityTraitGeneralRulePreset>
{
    protected override V2PriorityTraitGeneralRulePreset ToFileModel(PriorityTraitGeneralRulePreset dto) => new()
    {
        Has = dto.Has,
        Type = dto.Type,
        Inheritability = dto.Inheritability,
    };

    protected override PriorityTraitGeneralRulePreset ToDto(V2PriorityTraitGeneralRulePreset file) => new()
    {
        Has = file.Has,
        Type = file.Type,
        Inheritability = file.Inheritability,
    };
}
