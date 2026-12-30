using System.Xml.Serialization;

namespace ASM;

[XmlRoot("Disease")]
public class DiseaseRulePreset : BasePriorityRulePreset
{
    public bool Has { get; init; }
    public string? Disease { get; init; }

    public override BasePriorityRule ToSetting() => new DiseasePriorityRule(this);
}
