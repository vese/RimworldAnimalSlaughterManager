using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>The version-2 file model of a priority-list preset: the ordered rules
/// (V2RulePreset items — the serializer knows every registered rule type).</summary>
[XmlRoot("PriorityList")]
public class V2PriorityListPreset
{
    /// <summary>The model's name in the envelope's Type field — a format constant, not the class name.</summary>
    public const string FileTypeName = "PriorityList";
    [XmlArrayItem("Rule")]
    public List<V2RulePreset> Rules = [];
}
