using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>The version-2 file model of the composite rule: the name of its mode and its conditions as the rules
/// they are.</summary>
[XmlType("Composite")]
public class V2CompositeRulePreset : V2RulePreset
{
    public string? Mode;

    [XmlArrayItem("Rule")]
    public List<V2RulePreset> Conditions = [];
}
