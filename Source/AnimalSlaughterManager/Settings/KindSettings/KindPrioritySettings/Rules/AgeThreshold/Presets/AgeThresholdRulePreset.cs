using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the age threshold rule: the direction and the threshold in whole years.</summary>
[XmlRoot("AgeThreshold")]
public class AgeThresholdRulePreset : BasePriorityRulePreset
{
    public bool AtLeast { get; set; } = true;

    public int Years { get; set; } = AgeThresholdPriorityRule.DefaultThresholdYears;

    public override BasePriorityRule ToSetting() => new AgeThresholdPriorityRule(this);
}
