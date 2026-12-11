using System.Xml.Serialization;

namespace ASM;

[XmlRoot("HediffAny")]
public class HediffAnyRulePreset : BasePriorityRulePreset
{
    public bool Has { get; set; }
    public string Kind { get; set; } = nameof(HediffAnyKind.Injury);

    public override BasePriorityRule ToSetting() => new HediffAnyPriorityRule(this);
}
