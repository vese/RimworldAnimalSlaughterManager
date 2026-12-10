namespace ASM;

/// <summary>The V2 file conversion of the rule by one hediff that is not a disease.</summary>
public class V2HediffRuleConverter : V2PriorityRuleConverter<HediffRulePreset, V2HediffRulePreset>
{
    protected override V2HediffRulePreset ToFileModel(HediffRulePreset dto) => new() { Has = dto.Has, Hediff = dto.Hediff };

    protected override HediffRulePreset ToDto(V2HediffRulePreset file) => new() { Has = file.Has, Hediff = file.Hediff };
}
