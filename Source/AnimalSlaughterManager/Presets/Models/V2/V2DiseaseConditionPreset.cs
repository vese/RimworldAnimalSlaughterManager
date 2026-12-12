namespace ASM;

/// <summary>The version-2 file model of the disease condition.</summary>
[System.Xml.Serialization.XmlType("DiseaseCondition")]
public class V2DiseaseConditionPreset : V2ConditionPreset
{
    public bool Has;
    public string? Disease;
}
