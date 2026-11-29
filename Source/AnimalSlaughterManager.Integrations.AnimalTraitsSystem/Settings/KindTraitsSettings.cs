namespace ASM;

/// <summary>The kind's trait rules of the core's special-rules lists: a view for the
/// slaughter queries and the tab section. Owns no data — the lists live in the core and are
/// scribed there.</summary>
public sealed class KindTraitsSettings
{
    public ProtectRuleSet protectRuleSet;
    public ForceCullRuleSet forceCullRuleSet;

    public KindTraitsSettings(KindSettings ks)
    {
        protectRuleSet = new ProtectRuleSet(ks.specialRules.protectRules);
        forceCullRuleSet = new ForceCullRuleSet(ks.specialRules.forceCullRules);
    }

    /// <summary>The kind's trait rules.</summary>
    public static KindTraitsSettings Of(KindSettings ks) => new(ks);

    public void Reset()
    {
        protectRuleSet.Clear();
        forceCullRuleSet.Clear();
    }
}
