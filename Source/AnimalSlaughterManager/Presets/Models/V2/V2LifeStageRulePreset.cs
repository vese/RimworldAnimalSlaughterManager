namespace ASM;

/// <summary>The version-2 file model of the life-stage priority rule.</summary>
[System.Xml.Serialization.XmlType("LifeStage")]
public class V2LifeStageRulePreset : V2RulePreset
{
    public bool Has;

    public string? LifeStage;
}
