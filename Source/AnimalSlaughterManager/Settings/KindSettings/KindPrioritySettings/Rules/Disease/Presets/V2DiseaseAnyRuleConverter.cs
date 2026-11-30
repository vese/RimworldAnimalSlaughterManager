namespace ASM;

/// <summary>The V2 file conversion of the DiseaseAny priority rule.</summary>
public class V2DiseaseAnyRuleConverter : V2PriorityRuleConverter<DiseaseAnyRulePreset, V2DiseaseAnyRulePreset>
{
    protected override V2DiseaseAnyRulePreset ToFileModel(DiseaseAnyRulePreset dto) => new() { Has = dto.Has };

    protected override DiseaseAnyRulePreset ToDto(V2DiseaseAnyRulePreset file) => new() { Has = file.Has };
}
