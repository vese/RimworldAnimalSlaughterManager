using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the any disease condition.</summary>
[XmlRoot("DiseaseAnyCondition")]
public class DiseaseAnyConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; init; }

    public override SpecialListCondition ToCondition() => new DiseaseAnyCondition(this);
}
