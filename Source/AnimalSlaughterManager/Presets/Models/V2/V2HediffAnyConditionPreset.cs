namespace ASM;

/// <summary>The version-2 file model of the condition by any hediff of a group: Group is the name of a group,
/// Injury or Implant.</summary>
[System.Xml.Serialization.XmlType("HediffAnyCondition")]
public class V2HediffAnyConditionPreset : V2ConditionPreset
{
    public bool Has;

    public string? Group;
}
