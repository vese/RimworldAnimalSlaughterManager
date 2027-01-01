namespace ASM;

/// <summary>The V2 file conversion of the condition by the hybrid quality.</summary>
public class V2HybridQualityConditionConverter : V2ConditionConverter<HybridQualityConditionPreset, V2HybridQualityConditionPreset>
{
    protected override V2HybridQualityConditionPreset ToFileModel(HybridQualityConditionPreset dto) => new() { Above = dto.Above, Quality = dto.Quality };

    protected override HybridQualityConditionPreset ToDto(V2HybridQualityConditionPreset file) => new() { Above = file.Above, Quality = file.Quality };
}
