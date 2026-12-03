using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the concrete-trait priority rule.</summary>
[XmlRoot("Trait")]
public class PriorityTraitRulePreset : BasePriorityRulePreset
{
    public bool Has { get; set; }
    public string? Trait { get; set; }

    public override BasePriorityRule ToSetting() => new TraitPriorityRule(this);
}
