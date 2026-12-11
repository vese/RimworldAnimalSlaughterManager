using System;
using System.Xml.Serialization;

namespace ASM;

/// <summary>
/// The preset model of the force-cull rule by a trait — the form the V2 presets had before the condition rules, which
/// are still read: what it creates is the condition rule with that trait.
/// </summary>
public class TraitCullRulePreset : BaseSpecialRulePreset
{
    [XmlAttribute]
    public string? trait;

    [XmlAttribute]
    public string ageScope = nameof(AgeScope.Both);

    [XmlAttribute]
    public string genderScope = nameof(GenderScope.Any);

    public override ISpecialRule ToRule()
    {
        Enum.TryParse(ageScope, out AgeScope age);
        Enum.TryParse(genderScope, out GenderScope gender);

        return new ConditionCullRule(new ConditionCullRulePreset
        {
            Condition = new RuleConditionPreset(new PriorityTraitRulePreset { Has = true, Trait = trait }),
            AgeScope = age,
            GenderScope = gender
        });
    }
}
