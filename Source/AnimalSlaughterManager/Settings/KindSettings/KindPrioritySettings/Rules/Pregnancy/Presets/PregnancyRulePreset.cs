using System.Xml.Serialization;

namespace ASM;

[XmlRoot("Pregnancy")]
public class PregnancyRulePreset : BasePriorityRulePreset
{
    public bool Has { get; init; }

    public override BasePriorityRule ToSetting() => new PregnancyPriorityRule(this);
}
