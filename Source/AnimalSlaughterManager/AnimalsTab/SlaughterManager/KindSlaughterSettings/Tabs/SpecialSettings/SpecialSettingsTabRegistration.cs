using Verse;

namespace ASM;

/// <summary>
/// Registers the source of the mod's own special rules — the rules by condition (ConditionSpecialRulesSource) — from
/// the tab's side: the settings layer does not name a type of the tab.
/// </summary>
[StaticConstructorOnStartup]
public static class SpecialSettingsTabRegistration
{
    static SpecialSettingsTabRegistration()
    {
        ServiceRegistry.Add<ISpecialRulesSource>(new ConditionSpecialRulesSource());
    }
}
