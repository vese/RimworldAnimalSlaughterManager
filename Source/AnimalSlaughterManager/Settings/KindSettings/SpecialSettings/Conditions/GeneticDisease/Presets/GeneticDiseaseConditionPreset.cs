using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the genetic disease condition.</summary>
[XmlRoot("GeneticDiseaseCondition")]
public class GeneticDiseaseConditionPreset : SpecialListConditionPreset
{
    public bool Has { get; set; }

    public override SpecialListCondition ToCondition() => new GeneticDiseaseCondition(this);
}
