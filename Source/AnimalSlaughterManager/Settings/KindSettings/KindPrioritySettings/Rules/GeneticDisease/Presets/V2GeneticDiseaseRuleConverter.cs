namespace ASM;

/// <summary>The V2 file conversion of the GeneticDisease priority rule.</summary>
public class V2GeneticDiseaseRuleConverter : V2PriorityRuleConverter<GeneticDiseaseRulePreset, V2GeneticDiseaseRulePreset>
{
    protected override V2GeneticDiseaseRulePreset ToFileModel(GeneticDiseaseRulePreset dto) => new() { Has = dto.Has };

    protected override GeneticDiseaseRulePreset ToDto(V2GeneticDiseaseRulePreset file) => new() { Has = file.Has };
}
