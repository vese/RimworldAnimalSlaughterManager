namespace ASM;

/// <summary>The version-2 file model of the trainable condition.</summary>
[System.Xml.Serialization.XmlType("TrainingCondition")]
public class V2TrainingConditionPreset : V2ConditionPreset
{
    public bool Has;
    public string? Trainable;
}
