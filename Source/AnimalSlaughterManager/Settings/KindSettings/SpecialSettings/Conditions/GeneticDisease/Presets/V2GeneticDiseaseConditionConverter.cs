namespace ASM;

/// <summary>The V2 file conversion of the genetic disease condition.</summary>
public class V2GeneticDiseaseConditionConverter : V2ConditionConverter<GeneticDiseaseConditionPreset, V2GeneticDiseaseConditionPreset>
{
    protected override V2GeneticDiseaseConditionPreset ToFileModel(GeneticDiseaseConditionPreset dto) => new() { Has = dto.Has };

    protected override GeneticDiseaseConditionPreset ToDto(V2GeneticDiseaseConditionPreset file) => new() { Has = file.Has };
}
