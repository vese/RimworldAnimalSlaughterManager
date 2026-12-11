using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the disease condition.</summary>
[XmlRoot("DiseaseCondition")]
public class DiseaseConditionPreset : SpecialRuleConditionPreset
{
    public bool Has { get; set; }

    public string? Disease { get; set; }

    public override SpecialRuleCondition ToCondition() => new DiseaseCondition(this);
}
