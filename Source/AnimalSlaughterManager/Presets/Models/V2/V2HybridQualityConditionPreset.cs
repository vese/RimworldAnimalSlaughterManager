using RimWorld;

namespace ASM;

/// <summary>The version-2 file model of the condition by the hybrid quality of Vanilla Genetics Expanded, inside a rule of
/// a special list. A file without the level gives the normal quality.</summary>
[System.Xml.Serialization.XmlType("HybridQualityCondition")]
public class V2HybridQualityConditionPreset : V2ConditionPreset
{
    public bool Above = true;

    public QualityCategory Quality = QualityCategory.Normal;
}
