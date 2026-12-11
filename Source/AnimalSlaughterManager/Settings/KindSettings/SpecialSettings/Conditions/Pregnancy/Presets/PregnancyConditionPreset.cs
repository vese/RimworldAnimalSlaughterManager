using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the pregnancy condition.</summary>
[XmlRoot("PregnancyCondition")]
public class PregnancyConditionPreset : SpecialRuleConditionPreset
{
    public bool Has { get; set; }

    public override SpecialRuleCondition ToCondition() => new PregnancyCondition(this);
}
