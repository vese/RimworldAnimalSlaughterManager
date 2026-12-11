using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the bond condition.</summary>
[XmlRoot("BondCondition")]
public class BondConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; set; }

    public override SpecialListCondition ToCondition() => new BondCondition(this);
}
