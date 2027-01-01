using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the genetic disease rule.</summary>
[XmlRoot("GeneticDisease")]
public class GeneticDiseaseRulePreset : BasePriorityRulePreset
{
    public bool Has { get; set; }

    public override BasePriorityRule ToSetting() => new GeneticDiseasePriorityRule(this);
}
