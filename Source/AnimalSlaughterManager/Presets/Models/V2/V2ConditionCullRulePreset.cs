using System.Xml.Serialization;

namespace ASM;

/// <summary>
/// The version-2 file model of the condition rule of the force-cull list: the condition — a condition's file model
/// under its own type name — and the rule's scope.
/// </summary>
[XmlType("ConditionCull")]
public class V2ConditionCullRulePreset : V2SpecialRulePreset
{
    public V2ConditionPreset? Condition;

    // The scope as the names of AgeScope and GenderScope.
    [XmlAttribute]
    public string? AgeScope;

    [XmlAttribute]
    public string? GenderScope;
}
