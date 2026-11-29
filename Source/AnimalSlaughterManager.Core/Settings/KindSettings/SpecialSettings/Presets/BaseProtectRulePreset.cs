namespace ASM;

/// <summary>The preset model of one protection rule; creates its IProtectRule.</summary>
public abstract class BaseProtectRulePreset : BaseSpecialRulePreset
{
    public sealed override ISpecialRule ToRule() => ToProtectRule();

    public abstract IProtectRule ToProtectRule();
}
