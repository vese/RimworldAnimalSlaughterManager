using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the age threshold condition: the direction and the threshold in whole years.</summary>
[XmlRoot("AgeThresholdCondition")]
public class AgeThresholdConditionPreset : SpecialListConditionPreset
{
    public bool AtLeast { get; set; } = true;

    public int Years { get; set; } = AgeThresholdCondition.DefaultThresholdYears;

    public override SpecialListCondition ToCondition() => new AgeThresholdCondition(this);
}
