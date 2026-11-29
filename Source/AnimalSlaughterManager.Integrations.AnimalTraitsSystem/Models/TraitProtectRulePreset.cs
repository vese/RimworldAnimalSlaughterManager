using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the keep-trait rule (the protection list's element).</summary>
public class TraitProtectRulePreset : BaseSpecialRulePreset
{
    [XmlAttribute]
    public string? trait;

    [XmlAttribute]
    public int keepCount = 1;

    [XmlAttribute]
    public string ageScope = nameof(AgeScope.Both);

    [XmlAttribute]
    public string genderScope = nameof(GenderScope.Any);

    [XmlAttribute]
    public string inheritMode = nameof(TraitInheritability.Both);

    public override ISpecialRule ToRule() => new TraitProtectRule(this);
}
