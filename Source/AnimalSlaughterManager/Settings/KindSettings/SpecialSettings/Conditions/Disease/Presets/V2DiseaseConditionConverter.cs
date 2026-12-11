namespace ASM;

/// <summary>The V2 file conversion of the disease condition.</summary>
public class V2DiseaseConditionConverter : V2ConditionConverter<DiseaseConditionPreset, V2DiseaseConditionPreset>
{
    protected override V2DiseaseConditionPreset ToFileModel(DiseaseConditionPreset dto) => new() { Has = dto.Has, Disease = dto.Disease };

    protected override DiseaseConditionPreset ToDto(V2DiseaseConditionPreset file) => new() { Has = file.Has, Disease = file.Disease };
}
