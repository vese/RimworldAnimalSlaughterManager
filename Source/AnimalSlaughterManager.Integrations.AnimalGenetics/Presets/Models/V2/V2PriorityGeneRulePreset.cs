namespace ASM;

/// <summary>The version-2 file model of the genetic trait priority rule. A file without the threshold gives the norm.</summary>
[System.Xml.Serialization.XmlType("Gene")]
public class V2PriorityGeneRulePreset : V2RulePreset
{
    public bool Above;

    public float Threshold = 1f;

    public string? Gene;
}
