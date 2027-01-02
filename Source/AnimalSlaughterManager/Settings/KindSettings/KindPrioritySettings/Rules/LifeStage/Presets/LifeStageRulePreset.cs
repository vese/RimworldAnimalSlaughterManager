using System.Xml.Serialization;

namespace ASM;

[XmlRoot("LifeStage")]
public class LifeStageRulePreset : BasePriorityRulePreset
{
    public bool Has { get; set; }
    public string? LifeStage { get; set; }

    public override BasePriorityRule ToSetting() => new LifeStagePriorityRule(this);
}
