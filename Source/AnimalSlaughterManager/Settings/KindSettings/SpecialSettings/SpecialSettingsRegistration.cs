using Verse;

namespace ASM;

/// <summary>
/// Self-registration of the core's conditions of the special lists: their add entries and their V2 file conversions
/// join the registry through the same contracts the integrations use. The rules by condition themselves — the
/// source of their rows — register from the tab's side (SpecialSettingsTabRegistration).
/// </summary>
[StaticConstructorOnStartup]
public static class SpecialSettingsRegistration
{
    static SpecialSettingsRegistration()
    {
        ServiceRegistry.Add<IConditionOptionsSource>(new PregnancyConditionOptionsSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new BondConditionOptionsSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new GeneticDiseaseConditionOptionsSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new DiseaseConditionOptionsSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new HediffConditionOptionsSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new TrainingConditionOptionsSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new UnconditionalConditionOptionsSource());
        ServiceRegistry.Add<IConditionDefsSource>(new PregnancyConditionDefsSource());
        RuleConverters.Add<IV2ConditionConverter>(new V2BondConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2GeneticDiseaseConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2PregnancyConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2DiseaseConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2DiseaseAnyConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2HediffConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2HediffAnyConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2TrainingConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2TrainingGeneralConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2UnconditionalConditionConverter());
        RuleConverters.Add<IV2SpecialRuleConverter>(new V2ConditionCullRuleConverter());
        RuleConverters.Add<IV2SpecialRuleConverter>(new V2ConditionProtectRuleConverter());
    }
}
