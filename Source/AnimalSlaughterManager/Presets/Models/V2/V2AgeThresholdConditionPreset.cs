namespace ASM;

/// <summary>The version-2 file model of the age threshold condition, inside a rule of a special list. A file without the
/// threshold gives the new condition's one: «not less than», one year.</summary>
[System.Xml.Serialization.XmlType("AgeThresholdCondition")]
public class V2AgeThresholdConditionPreset : V2ConditionPreset
{
    public bool AtLeast = true;

    public int Years = 1;
}
