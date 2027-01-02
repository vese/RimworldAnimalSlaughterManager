using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the dragon genome rule.</summary>
[XmlRoot("DragonGenome")]
public class DragonGenomeRulePreset : BasePriorityRulePreset
{
    public bool Has { get; set; }

    public override BasePriorityRule ToSetting() => new DragonGenomePriorityRule(this);
}
