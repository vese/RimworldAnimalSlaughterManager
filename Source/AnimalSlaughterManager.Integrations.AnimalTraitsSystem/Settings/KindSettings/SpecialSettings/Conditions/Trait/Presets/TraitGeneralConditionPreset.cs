using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the general trait condition.</summary>
[XmlRoot("TraitGeneralCondition")]
public class TraitGeneralConditionPreset : SpecialRuleConditionPreset
{
    public bool Has { get; set; }

    public string Type { get; set; } = null!;

    public string Inheritability { get; set; } = null!;

    public override SpecialRuleCondition ToCondition() => new TraitGeneralCondition(this);
}
