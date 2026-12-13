namespace ASM;

/// <summary>The version-2 file model of the condition by any hediff of a kind: Kind is the name of a HediffAnyConditionKind.</summary>
[System.Xml.Serialization.XmlType("HediffAnyCondition")]
public class V2HediffAnyConditionPreset : V2ConditionPreset
{
    public bool Has;
    public string? Kind;
}
