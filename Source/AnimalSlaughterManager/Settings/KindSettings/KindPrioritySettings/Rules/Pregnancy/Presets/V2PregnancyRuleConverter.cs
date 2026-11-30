namespace ASM;

/// <summary>The V2 file conversion of the Pregnancy priority rule.</summary>
public class V2PregnancyRuleConverter : V2PriorityRuleConverter<PregnancyRulePreset, V2PregnancyRulePreset>
{
    protected override V2PregnancyRulePreset ToFileModel(PregnancyRulePreset dto) => new() { Has = dto.Has };

    protected override PregnancyRulePreset ToDto(V2PregnancyRulePreset file) => new() { Has = file.Has };
}
