using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>The version-2 file model of one kind's slice: the def name, the preferences, the
/// rule buckets and the special rules (V2RulePreset and V2SpecialRulePreset items) — the
/// content serializer knows every registered subtype.</summary>
public class V2KindPreset
{
    /// <summary>The model's name in the envelope's Type field — a format constant, not the class name.</summary>
    public const string FileTypeName = "Kind";
    [XmlAttribute]
    public string AnimalDefName = null!;

    public V2PreferenceSettings Preferences = new();

    [XmlArrayItem("Rule")]
    public List<V2RulePreset> PriorityRulesAdultMale = [];
    [XmlArrayItem("Rule")]
    public List<V2RulePreset> PriorityRulesYoungMale = [];
    [XmlArrayItem("Rule")]
    public List<V2RulePreset> PriorityRulesAdultFemale = [];
    [XmlArrayItem("Rule")]
    public List<V2RulePreset> PriorityRulesYoungFemale = [];

    [XmlArrayItem("Rule")]
    public List<V2SpecialRulePreset> ProtectRules = [];

    [XmlArrayItem("Rule")]
    public List<V2SpecialRulePreset> ForceCullRules = [];
}
