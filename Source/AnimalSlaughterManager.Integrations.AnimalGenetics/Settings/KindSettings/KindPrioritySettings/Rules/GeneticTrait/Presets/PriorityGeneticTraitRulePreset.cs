using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the genetic trait priority rule: the genetic trait by the defName of its stat, the direction
/// and the threshold as a share of the norm.</summary>
[XmlRoot("GeneticTrait")]
public class PriorityGeneticTraitRulePreset : BasePriorityRulePreset
{
    public bool Above { get; set; }

    public float Threshold { get; set; } = GeneticTraitPriorityRule.DefaultThreshold;

    public string? GeneticTrait { get; set; }

    public override BasePriorityRule ToSetting() => new GeneticTraitPriorityRule(this);
}
