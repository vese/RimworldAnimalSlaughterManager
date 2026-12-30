using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the disease condition.</summary>
[XmlRoot("DiseaseCondition")]
public class DiseaseConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; init; }

    public string? Disease { get; init; }

    public override SpecialListCondition ToCondition() => new DiseaseCondition(this);
}
