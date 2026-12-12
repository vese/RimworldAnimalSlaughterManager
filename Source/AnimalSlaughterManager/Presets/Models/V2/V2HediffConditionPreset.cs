namespace ASM;

/// <summary>The version-2 file model of the condition by one hediff that is not a disease — an injury, an
/// implant, an effect.</summary>
[System.Xml.Serialization.XmlType("HediffCondition")]
public class V2HediffConditionPreset : V2ConditionPreset
{
    public bool Has;

    public string? Hediff;
}
