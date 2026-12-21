using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the condition of an Animal Genetics genetic trait: the genetic trait by the defName of
/// its stat, the direction and the threshold as a share of the norm.</summary>
[XmlRoot("GeneticTraitCondition")]
public class GeneticTraitConditionPreset : SpecialListConditionPreset
{
    public bool Above { get; set; }

    public float Threshold { get; set; } = GeneticTraitCondition.DefaultThreshold;

    public string? GeneticTrait { get; set; }

    public override SpecialListCondition ToCondition() => new GeneticTraitCondition(this);
}
