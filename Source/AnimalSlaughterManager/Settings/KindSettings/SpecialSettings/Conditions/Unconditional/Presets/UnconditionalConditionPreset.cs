using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the condition without a trait: the type alone, without fields.</summary>
[XmlRoot("UnconditionalCondition")]
public class UnconditionalConditionPreset : SpecialListConditionPreset
{
    public override SpecialListCondition ToCondition() => new UnconditionalCondition(this);
}
