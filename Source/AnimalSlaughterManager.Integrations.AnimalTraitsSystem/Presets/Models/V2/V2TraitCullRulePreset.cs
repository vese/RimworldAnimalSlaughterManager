using System.Xml.Serialization;

namespace ASM;

/// <summary>The version-2 file model of the force-cull trait rule, mirroring the Settings
/// TraitCullRulePreset.</summary>
[System.Xml.Serialization.XmlType("TraitCull")]
public class V2TraitCullRulePreset : V2SpecialRulePreset
{
    [XmlAttribute]
    public string? trait;

    [XmlAttribute]
    public string ageScope = nameof(AgeScope.Both);

    [XmlAttribute]
    public string genderScope = nameof(GenderScope.Any);
}
