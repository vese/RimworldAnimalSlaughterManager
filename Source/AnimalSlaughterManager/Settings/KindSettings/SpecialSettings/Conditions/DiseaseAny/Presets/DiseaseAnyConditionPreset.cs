using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the any disease condition.</summary>
[XmlRoot("DiseaseAnyCondition")]
public class DiseaseAnyConditionPreset : SpecialRuleConditionPreset
{
    public bool Has { get; set; }

    public override SpecialRuleCondition ToCondition() => new DiseaseAnyCondition(this);
}
