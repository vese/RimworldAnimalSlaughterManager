using System.Xml.Serialization;

namespace ASM;

/// <summary>
/// The version-2 file model of the condition rule of the protection list: the condition — a condition's file model
/// under its own type name —, the keep count and the rule's scope.
/// </summary>
[XmlType("ConditionProtect")]
public class V2ConditionProtectRulePreset : V2SpecialRulePreset
{
    public V2ConditionPreset? Condition;

    [XmlAttribute]
    public int KeepCount = 1;

    // The scope as the names of AgeScope and GenderScope.
    [XmlAttribute]
    public string? AgeScope;

    [XmlAttribute]
    public string? GenderScope;
}
