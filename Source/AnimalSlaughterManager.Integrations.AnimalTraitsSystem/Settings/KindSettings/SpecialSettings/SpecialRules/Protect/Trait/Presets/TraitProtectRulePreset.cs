using System;
using System.Xml.Serialization;

namespace ASM;

/// <summary>
/// The preset model of the protection rule by a trait — the form the V2 presets had before the condition rules, which
/// are still read: what it creates is the condition rule with that trait.
/// </summary>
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

    public override IProtectRule ToProtectRule()
    {
        Enum.TryParse(ageScope, out AgeScope age);
        Enum.TryParse(genderScope, out GenderScope gender);

        return new ConditionProtectRule(new ConditionProtectRulePreset
        {
            Condition = new RuleConditionPreset(new PriorityTraitRulePreset { Has = true, Trait = trait }),
            KeepCount = keepCount,
            AgeScope = age,
            GenderScope = gender
        });
    }
}
