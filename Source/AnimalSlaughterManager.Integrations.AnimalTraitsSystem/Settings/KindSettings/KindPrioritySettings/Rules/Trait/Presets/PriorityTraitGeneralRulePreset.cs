using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the positive/negative-trait priority rule.</summary>
[XmlRoot("TraitGeneral")]
public class PriorityTraitGeneralRulePreset : BasePriorityRulePreset
{
    public bool Has { get; init; }
    public string Type { get; init; } = null!;
    public string Inheritability { get; init; } = null!;

    public override BasePriorityRule ToSetting() => new TraitGeneralPriorityRule(this);
}
