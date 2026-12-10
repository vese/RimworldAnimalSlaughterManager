namespace ASM;

/// <summary>
/// The preset model of a condition rule's condition (ISpecialRuleCondition.ToPreset). The contract is the special
/// lists' own: the preset models of the priority lists' rules are conditions' models — BasePriorityRulePreset
/// implements it. The format layer writes and reads a condition's model with that priority rule's own converter.
/// </summary>
public interface ISpecialRuleConditionPreset
{
    /// <summary>The condition of a rule of the special list, filled from this model.</summary>
    ISpecialRuleCondition ToCondition();
}
