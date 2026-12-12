namespace ASM;

/// <summary>The version-2 file model of the general trait condition.</summary>
[System.Xml.Serialization.XmlType("TraitGeneralCondition")]
public class V2TraitGeneralConditionPreset : V2ConditionPreset
{
    public bool Has;
    public string Type = null!;
    public string Inheritability = null!;
}
