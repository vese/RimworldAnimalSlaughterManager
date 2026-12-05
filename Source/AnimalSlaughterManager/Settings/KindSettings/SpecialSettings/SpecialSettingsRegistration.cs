using Verse;

namespace ASM;

/// <summary>
/// Self-registration of the core's special rules: their source — the add entries and the rows of the condition
/// rules — and their V2 file conversions join the registry through the same contracts the integrations use.
/// </summary>
[StaticConstructorOnStartup]
public static class SpecialSettingsRegistration
{
    static SpecialSettingsRegistration()
    {
        ServiceRegistry.Add<ISpecialRulesSource>(new ConditionSpecialRulesSource());
        RuleConverters.Add<IV2SpecialRuleConverter>(new V2ConditionCullRuleConverter());
        RuleConverters.Add<IV2SpecialRuleConverter>(new V2ConditionProtectRuleConverter());
    }
}
