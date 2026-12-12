using System.Xml.Serialization;

namespace ASM;

[XmlRoot("Hediff")]
public class HediffRulePreset : BasePriorityRulePreset
{
    public bool Has { get; set; }

    public string? Hediff { get; set; }

    public override BasePriorityRule ToSetting() => new HediffPriorityRule(this);
}
