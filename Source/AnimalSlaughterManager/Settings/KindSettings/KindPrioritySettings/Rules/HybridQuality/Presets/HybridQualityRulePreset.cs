using System.Xml.Serialization;
using RimWorld;

namespace ASM;

/// <summary>The preset model of the rule by the hybrid quality of Vanilla Genetics Expanded: the direction and the level
/// — one of the game's grades.</summary>
[XmlRoot("HybridQuality")]
public class HybridQualityRulePreset : BasePriorityRulePreset
{
    public bool Above { get; set; } = true;

    public QualityCategory Quality { get; set; } = HybridQualityPriorityRule.DefaultLevel;

    public override BasePriorityRule ToSetting() => new HybridQualityPriorityRule(this);
}
