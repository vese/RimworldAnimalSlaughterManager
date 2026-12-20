namespace ASM;

/// <summary>The V2 file conversion of the genetic trait priority rule.</summary>
public class V2PriorityGeneRuleConverter : V2PriorityRuleConverter<PriorityGeneRulePreset, V2PriorityGeneRulePreset>
{
    protected override V2PriorityGeneRulePreset ToFileModel(PriorityGeneRulePreset dto) => new() { Above = dto.Above, Threshold = dto.Threshold, Gene = dto.Gene };

    protected override PriorityGeneRulePreset ToDto(V2PriorityGeneRulePreset file) => new() { Above = file.Above, Threshold = file.Threshold, Gene = file.Gene };
}
