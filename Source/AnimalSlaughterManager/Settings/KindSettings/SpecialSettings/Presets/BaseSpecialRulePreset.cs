namespace ASM;

/// <summary>
/// The Settings-side preset model of one special rule; each integration's subclass knows its rule. Mirrors
/// BasePriorityRulePreset.
/// </summary>
public abstract class BaseSpecialRulePreset
{
    public abstract ISpecialRule ToRule();
}
