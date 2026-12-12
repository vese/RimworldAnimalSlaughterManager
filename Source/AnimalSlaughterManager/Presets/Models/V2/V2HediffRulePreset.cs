namespace ASM;

/// <summary>The version-2 file model of the rule by one hediff that is not a disease — an injury, an implant, an
/// effect.</summary>
[System.Xml.Serialization.XmlType("Hediff")]
public class V2HediffRulePreset : V2RulePreset
{
    public bool Has;

    public string? Hediff;
}
