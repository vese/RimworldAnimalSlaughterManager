namespace ASM;

/// <summary>The preset model of the condition rule of the force-cull list.</summary>
public class ConditionCullRulePreset : BaseSpecialRulePreset
{
    public ISpecialRuleConditionPreset? Condition;

    public AgeScope AgeScope;

    public GenderScope GenderScope;

    public override ISpecialRule ToRule() => new ConditionCullRule(this);
}
