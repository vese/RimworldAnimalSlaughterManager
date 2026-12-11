namespace ASM;

/// <summary>
/// The preset model of a special rule's condition (RuleCondition.ToPreset): the preset model of the priority rule
/// the condition holds. The special rules' preset models hold a condition with this class; the rule's own model is
/// what the format layer writes (V2RuleConversion.ToFile).
/// </summary>
public sealed class RuleConditionPreset
{
    /// <summary>The rule's preset model; for the format layer.</summary>
    internal BasePriorityRulePreset Rule { get; }

    public RuleConditionPreset(BasePriorityRulePreset rule)
    {
        Rule = rule;
    }

    /// <summary>The condition filled from the model.</summary>
    public RuleCondition ToCondition() => new(Rule.ToSetting());
}
