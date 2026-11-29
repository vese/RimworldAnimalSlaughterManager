namespace ASM;

/// <summary>The Settings-side preset model of one special rule (an element of the protection
/// or force-cull list): each integration's subclass knows its rule. Mirrors
/// BasePriorityRulePreset.</summary>
public abstract class BaseSpecialRulePreset
{
    public abstract ISpecialRule ToRule();
}
