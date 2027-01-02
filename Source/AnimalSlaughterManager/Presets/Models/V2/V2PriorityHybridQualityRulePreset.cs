using RimWorld;

namespace ASM;

/// <summary>The version-2 file model of the rule by the hybrid quality of Vanilla Genetics Expanded. A file without the
/// level gives the normal quality — the quality the mod gives a hybrid it made itself.</summary>
[System.Xml.Serialization.XmlType("HybridQuality")]
public class V2PriorityHybridQualityRulePreset : V2RulePreset
{
    public bool Above = true;

    public QualityCategory Quality = QualityCategory.Normal;
}
