#pragma warning disable CS0612, CS0618
using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>XML-serializable form of a priority-rule list preset (stores defNames).</summary>
public class RulePresetDto
{
    [XmlAttribute]
    public string bucket = null!;
    [XmlElement("Rule")] public List<PriorityRuleDto> rules = new List<PriorityRuleDto>();
}
