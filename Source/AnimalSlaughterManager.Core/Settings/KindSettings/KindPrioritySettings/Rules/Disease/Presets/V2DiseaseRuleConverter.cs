namespace ASM;

/// <summary>The V2 file conversion of the disease priority rule.</summary>
public class V2DiseaseRuleConverter : V2PriorityRuleConverter<DiseaseRulePreset, V2DiseaseRulePreset>
{
    protected override V2DiseaseRulePreset ToFileModel(DiseaseRulePreset dto) => new() { Has = dto.Has, Disease = dto.Disease };

    protected override DiseaseRulePreset ToDto(V2DiseaseRulePreset file) => new() { Has = file.Has, Disease = file.Disease };
}
