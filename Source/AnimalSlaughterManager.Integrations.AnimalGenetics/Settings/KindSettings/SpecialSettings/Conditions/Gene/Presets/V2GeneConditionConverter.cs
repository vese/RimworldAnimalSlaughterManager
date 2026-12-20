namespace ASM;

/// <summary>The V2 file conversion of the condition of an Animal Genetics genetic trait.</summary>
public class V2GeneConditionConverter : V2ConditionConverter<GeneConditionPreset, V2GeneConditionPreset>
{
    protected override V2GeneConditionPreset ToFileModel(GeneConditionPreset dto) => new() { Above = dto.Above, Threshold = dto.Threshold, Gene = dto.Gene };

    protected override GeneConditionPreset ToDto(V2GeneConditionPreset file) => new() { Above = file.Above, Threshold = file.Threshold, Gene = file.Gene };
}
