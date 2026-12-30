using System.Xml.Serialization;

namespace ASM;

[XmlRoot("Training")]
public class TrainingRulePreset : BasePriorityRulePreset
{
    public bool Has { get; init; }
    public string? Trainable { get; init; }

    public override BasePriorityRule ToSetting() => new TrainingPriorityRule(this);
}
