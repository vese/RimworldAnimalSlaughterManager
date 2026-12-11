using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the bond condition.</summary>
[XmlRoot("BondCondition")]
public class BondConditionPreset : SpecialRuleConditionPreset
{
    public bool Has { get; set; }

    public override SpecialRuleCondition ToCondition() => new BondCondition(this);
}
