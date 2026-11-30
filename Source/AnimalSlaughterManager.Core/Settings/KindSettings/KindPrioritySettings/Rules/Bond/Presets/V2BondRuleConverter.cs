namespace ASM;

/// <summary>The V2 file conversion of the Bond priority rule.</summary>
public class V2BondRuleConverter : V2PriorityRuleConverter<BondRulePreset, V2BondRulePreset>
{
    protected override V2BondRulePreset ToFileModel(BondRulePreset dto) => new() { Has = dto.Has };

    protected override BondRulePreset ToDto(V2BondRulePreset file) => new() { Has = file.Has };
}
