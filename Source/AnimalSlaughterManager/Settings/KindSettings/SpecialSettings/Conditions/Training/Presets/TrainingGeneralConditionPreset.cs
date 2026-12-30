using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the general training level condition.</summary>
[XmlRoot("TrainingGeneralCondition")]
public class TrainingGeneralConditionPreset : SpecialListConditionPreset
{
    public string Type { get; init; } = null!;

    public override SpecialListCondition ToCondition() => new TrainingGeneralCondition(this);
}
