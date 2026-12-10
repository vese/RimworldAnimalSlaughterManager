namespace ASM;

/// <summary>The preset model of the condition rule of the protection list.</summary>
public class ConditionProtectRulePreset : BaseProtectRulePreset
{
    public ISpecialRuleConditionPreset? Condition;

    public int KeepCount = 1;

    public AgeScope AgeScope;

    public GenderScope GenderScope;

    public override IProtectRule ToProtectRule() => new ConditionProtectRule(this);
}
