namespace ASM;

/// <summary>The version-2 file model of the life-stage condition.</summary>
[System.Xml.Serialization.XmlType("LifeStageCondition")]
public class V2LifeStageConditionPreset : V2ConditionPreset
{
    public bool Has;

    public string? LifeStage;
}
