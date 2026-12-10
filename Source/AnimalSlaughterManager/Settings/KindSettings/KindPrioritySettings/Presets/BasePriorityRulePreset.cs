namespace ASM;

/// <summary>The rule's preset model; ToSetting creates the rule filled from it.</summary>
public abstract class BasePriorityRulePreset : ISpecialRuleConditionPreset
{
    public abstract BasePriorityRule ToSetting();

    ISpecialRuleCondition ISpecialRuleConditionPreset.ToCondition() => ToSetting();
}
