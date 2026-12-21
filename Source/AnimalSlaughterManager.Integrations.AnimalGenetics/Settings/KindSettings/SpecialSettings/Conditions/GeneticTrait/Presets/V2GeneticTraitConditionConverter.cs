namespace ASM;

/// <summary>The V2 file conversion of the condition of an Animal Genetics genetic trait.</summary>
public class V2GeneticTraitConditionConverter : V2ConditionConverter<GeneticTraitConditionPreset, V2GeneticTraitConditionPreset>
{
    protected override V2GeneticTraitConditionPreset ToFileModel(GeneticTraitConditionPreset dto) => new() { Above = dto.Above, Threshold = dto.Threshold, GeneticTrait = dto.GeneticTrait };

    protected override GeneticTraitConditionPreset ToDto(V2GeneticTraitConditionPreset file) => new() { Above = file.Above, Threshold = file.Threshold, GeneticTrait = file.GeneticTrait };
}
