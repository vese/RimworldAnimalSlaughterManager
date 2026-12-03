using System.Xml.Serialization;

namespace ASM;

/// <summary>The version-2 file model of the keep-trait rule, mirroring the Settings
/// TraitProtectRulePreset.</summary>
[System.Xml.Serialization.XmlType("TraitProtect")]
public class V2TraitProtectRulePreset : V2SpecialRulePreset
{
    [XmlAttribute]
    public string? trait;

    [XmlAttribute]
    public int keepCount = 1;

    [XmlAttribute]
    public string ageScope = nameof(AgeScope.Both);

    [XmlAttribute]
    public string genderScope = nameof(GenderScope.Any);
}
