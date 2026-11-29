using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the keep-trait rule (the protection list's element).</summary>
public class TraitProtectRulePreset : BaseProtectRulePreset
{
    [XmlAttribute]
    public string? trait;

    [XmlAttribute]
    public int keepCount = 1;

    [XmlAttribute]
    public string ageScope = nameof(AgeScope.Both);

    [XmlAttribute]
    public string genderScope = nameof(GenderScope.Any);

    public override IProtectRule ToProtectRule() => new TraitProtectRule(this);
}
