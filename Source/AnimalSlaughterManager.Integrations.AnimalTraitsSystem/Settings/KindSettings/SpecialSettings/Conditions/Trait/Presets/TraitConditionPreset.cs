using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the condition of one concrete trait.</summary>
[XmlRoot("TraitCondition")]
public class TraitConditionPreset : SpecialRuleConditionPreset
{
    public bool Has { get; set; }

    public string? Trait { get; set; }

    public override SpecialRuleCondition ToCondition() => new TraitCondition(this);
}
