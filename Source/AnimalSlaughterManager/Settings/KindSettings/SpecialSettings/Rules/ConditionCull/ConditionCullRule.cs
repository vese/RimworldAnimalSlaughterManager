using System;
using Verse;

namespace ASM;

/// <summary>
/// A force-cull rule: the animals of the kind that meet the condition, of the rule's age group and sex, are
/// slaughtered regardless of the limits.
/// </summary>
public class ConditionCullRule : ConditionSpecialRule
{
    public ConditionCullRule()
    {
    }

    public ConditionCullRule(ConditionCullRulePreset preset)
    {
        condition = preset.Condition?.ToCondition();
        ageScope = preset.AgeScope;
        genderScope = preset.GenderScope;
    }

    public override ISpecialRule Copy() => new ConditionCullRule { condition = condition?.Clone(), ageScope = ageScope, genderScope = genderScope };

    public override BaseSpecialRulePreset ToPreset() => new ConditionCullRulePreset
    {
        Condition = condition?.ToPreset(),
        AgeScope = ageScope,
        GenderScope = genderScope
    };
}
