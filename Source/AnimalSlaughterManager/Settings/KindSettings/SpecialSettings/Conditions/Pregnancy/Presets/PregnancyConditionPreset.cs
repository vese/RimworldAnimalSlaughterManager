using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the pregnancy condition.</summary>
[XmlRoot("PregnancyCondition")]
public class PregnancyConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; init; }

    public override SpecialListCondition ToCondition() => new PregnancyCondition(this);
}
