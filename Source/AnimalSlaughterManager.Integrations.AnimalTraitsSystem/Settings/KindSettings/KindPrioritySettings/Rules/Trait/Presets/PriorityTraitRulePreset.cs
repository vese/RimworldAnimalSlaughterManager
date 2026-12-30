using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the concrete-trait priority rule.</summary>
[XmlRoot("Trait")]
public class PriorityTraitRulePreset : BasePriorityRulePreset
{
    public bool Has { get; init; }
    public string? Trait { get; init; }

    public override BasePriorityRule ToSetting() => new TraitPriorityRule(this);
}
