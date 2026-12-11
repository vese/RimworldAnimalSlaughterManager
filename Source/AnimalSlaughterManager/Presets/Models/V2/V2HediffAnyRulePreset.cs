namespace ASM;

/// <summary>The version-2 file model of the rule by any hediff of a kind: Kind is the name of a HediffAnyKind.</summary>
[System.Xml.Serialization.XmlType("HediffAny")]
public class V2HediffAnyRulePreset : V2RulePreset
{
    public bool Has;
    public string? Kind;
}
