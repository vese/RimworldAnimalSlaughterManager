using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the general training level condition.</summary>
[XmlRoot("TrainingGeneralCondition")]
public class TrainingGeneralConditionPreset : SpecialRuleConditionPreset
{
    public string Type { get; set; } = null!;

    public override SpecialRuleCondition ToCondition() => new TrainingGeneralCondition(this);
}
