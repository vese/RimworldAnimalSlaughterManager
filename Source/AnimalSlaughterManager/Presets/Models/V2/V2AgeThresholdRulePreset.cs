namespace ASM;

/// <summary>The version-2 file model of the age threshold rule. A file without the threshold gives the new rule's one:
/// «not less than», one year.</summary>
[System.Xml.Serialization.XmlType("AgeThreshold")]
public class V2AgeThresholdRulePreset : V2RulePreset
{
    public bool AtLeast = true;

    public int Years = 1;
}
