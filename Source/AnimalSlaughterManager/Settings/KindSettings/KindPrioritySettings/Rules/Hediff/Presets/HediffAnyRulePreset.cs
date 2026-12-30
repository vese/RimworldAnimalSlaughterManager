using System.Xml.Serialization;

namespace ASM;

[XmlRoot("HediffAny")]
public class HediffAnyRulePreset : BasePriorityRulePreset
{
    public bool Has { get; init; }
    public string Kind { get; init; } = nameof(HediffAnyKind.Injury);

    public override BasePriorityRule ToSetting() => new HediffAnyPriorityRule(this);
}
