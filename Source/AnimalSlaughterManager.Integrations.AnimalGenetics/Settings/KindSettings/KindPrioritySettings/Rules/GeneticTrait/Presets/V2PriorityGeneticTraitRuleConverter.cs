namespace ASM;

/// <summary>The V2 file conversion of the genetic trait priority rule.</summary>
public class V2PriorityGeneticTraitRuleConverter : V2PriorityRuleConverter<PriorityGeneticTraitRulePreset, V2PriorityGeneticTraitRulePreset>
{
    protected override V2PriorityGeneticTraitRulePreset ToFileModel(PriorityGeneticTraitRulePreset dto) => new() { Above = dto.Above, Threshold = dto.Threshold, GeneticTrait = dto.GeneticTrait };

    protected override PriorityGeneticTraitRulePreset ToDto(V2PriorityGeneticTraitRulePreset file) => new() { Above = file.Above, Threshold = file.Threshold, GeneticTrait = file.GeneticTrait };
}
