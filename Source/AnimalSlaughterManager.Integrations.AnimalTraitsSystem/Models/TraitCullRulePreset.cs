using System.Xml.Serialization;

namespace ASM;

/// <summary>The preset model of the force-cull trait rule.</summary>
public class TraitCullRulePreset : BaseSpecialRulePreset
{
    [XmlAttribute]
    public string? trait;

    [XmlAttribute]
    public string ageScope = nameof(AgeScope.Both);

    [XmlAttribute]
    public string genderScope = nameof(GenderScope.Any);

    [XmlAttribute]
    public string inheritMode = nameof(TraitInheritability.Both);

    public override ISpecialRule ToRule() => new TraitCullRule(this);
}
