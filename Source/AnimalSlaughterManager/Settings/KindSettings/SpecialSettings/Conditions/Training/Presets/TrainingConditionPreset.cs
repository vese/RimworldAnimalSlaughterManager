using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the trainable condition.</summary>
[XmlRoot("TrainingCondition")]
public class TrainingConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; set; }

    public string? Trainable { get; set; }

    public override SpecialListCondition ToCondition() => new TrainingCondition(this);
}
