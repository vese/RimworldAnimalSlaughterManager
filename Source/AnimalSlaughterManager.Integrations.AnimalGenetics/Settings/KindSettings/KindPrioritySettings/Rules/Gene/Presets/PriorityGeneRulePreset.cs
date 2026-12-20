using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the genetic trait priority rule: the genetic trait by the defName of its stat, the direction
/// and the threshold as a share of the norm.</summary>
[XmlRoot("Gene")]
public class PriorityGeneRulePreset : BasePriorityRulePreset
{
    public bool Above { get; set; }

    public float Threshold { get; set; } = GenePriorityRule.DefaultThreshold;

    public string? Gene { get; set; }

    public override BasePriorityRule ToSetting() => new GenePriorityRule(this);
}
