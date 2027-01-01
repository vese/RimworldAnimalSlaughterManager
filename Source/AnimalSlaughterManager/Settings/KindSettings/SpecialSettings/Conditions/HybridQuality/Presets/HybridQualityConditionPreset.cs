using System.Xml.Serialization;
using RimWorld;

namespace ASM;

/// <summary>The preset model of the condition by the hybrid quality of Vanilla Genetics Expanded: the direction and the
/// level — one of the game's grades.</summary>
[XmlRoot("HybridQualityCondition")]
public class HybridQualityConditionPreset : SpecialListConditionPreset
{
    public bool Above { get; set; } = true;

    public QualityCategory Quality { get; set; } = HybridQualityCondition.DefaultLevel;

    public override SpecialListCondition ToCondition() => new HybridQualityCondition(this);
}
