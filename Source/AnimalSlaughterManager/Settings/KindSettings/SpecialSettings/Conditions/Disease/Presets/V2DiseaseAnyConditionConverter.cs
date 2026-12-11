namespace ASM;

/// <summary>The V2 file conversion of the any disease condition.</summary>
public class V2DiseaseAnyConditionConverter : V2ConditionConverter<DiseaseAnyConditionPreset, V2DiseaseAnyConditionPreset>
{
    protected override V2DiseaseAnyConditionPreset ToFileModel(DiseaseAnyConditionPreset dto) => new() { Has = dto.Has };

    protected override DiseaseAnyConditionPreset ToDto(V2DiseaseAnyConditionPreset file) => new() { Has = file.Has };
}
