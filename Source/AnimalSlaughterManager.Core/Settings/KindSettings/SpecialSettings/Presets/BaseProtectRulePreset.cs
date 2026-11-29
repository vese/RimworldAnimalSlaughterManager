namespace ASM;

/// <summary>The Settings-side preset model of one protection rule: an element of the
/// protection list, which creates its IProtectRule. Mirrors BaseSpecialRulePreset.</summary>
public abstract class BaseProtectRulePreset : BaseSpecialRulePreset
{
    public sealed override ISpecialRule ToRule() => ToProtectRule();

    public abstract IProtectRule ToProtectRule();
}
