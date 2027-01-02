namespace ASM;

/// <summary>The V2 file conversion of the rule by the hybrid quality.</summary>
public class V2HybridQualityRuleConverter : V2PriorityRuleConverter<HybridQualityRulePreset, V2PriorityHybridQualityRulePreset>
{
    protected override V2PriorityHybridQualityRulePreset ToFileModel(HybridQualityRulePreset dto) => new() { Above = dto.Above, Quality = dto.Quality };

    protected override HybridQualityRulePreset ToDto(V2PriorityHybridQualityRulePreset file) => new() { Above = file.Above, Quality = file.Quality };
}
