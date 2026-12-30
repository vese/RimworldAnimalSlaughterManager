using System.Xml.Serialization;

namespace ASM;

[XmlRoot("Hediff")]
public class HediffRulePreset : BasePriorityRulePreset
{
    public bool Has { get; init; }

    public string? Hediff { get; init; }

    public override BasePriorityRule ToSetting() => new HediffPriorityRule(this);
}
