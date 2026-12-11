using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the trainable condition.</summary>
[XmlRoot("TrainingCondition")]
public class TrainingConditionPreset : SpecialRuleConditionPreset
{
    public bool Has { get; set; }

    public string? Trainable { get; set; }

    public override SpecialRuleCondition ToCondition() => new TrainingCondition(this);
}
