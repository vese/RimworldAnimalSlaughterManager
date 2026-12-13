namespace ASM;

/// <summary>The version-2 file model of the condition of one concrete trait.</summary>
[System.Xml.Serialization.XmlType("TraitCondition")]
public class V2TraitConditionPreset : V2ConditionPreset
{
    public bool Has;
    public string? Trait;
}
