using System.Xml.Serialization;

namespace ASM;

/// <summary>The version-2 file model of a row of the kind's general priority list: the bucket's name and the rule.</summary>
public class V2GeneralPriorityEntry
{
    [XmlAttribute("Bucket")]
    public RuleBucket Bucket;

    public V2RulePreset Rule = null!;
}
