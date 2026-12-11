using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the disease condition.</summary>
[XmlRoot("DiseaseCondition")]
public class DiseaseConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; set; }

    public string? Disease { get; set; }

    public override SpecialListCondition ToCondition() => new DiseaseCondition(this);
}
