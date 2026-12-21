namespace ASM;

/// <summary>The version-2 file model of the genetic trait priority rule. A file without the threshold gives the norm.</summary>
[System.Xml.Serialization.XmlType("GeneticTrait")]
public class V2PriorityGeneticTraitRulePreset : V2RulePreset
{
    public bool Above;

    public float Threshold = 1f;

    public string? GeneticTrait;
}
