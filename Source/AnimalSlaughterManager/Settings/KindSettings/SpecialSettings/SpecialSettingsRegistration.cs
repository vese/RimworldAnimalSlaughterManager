using Verse;

namespace ASM;

/// <summary>
/// Self-registration of the core's special lists: the source of the rules by condition — the add entries and the
/// rows —, the core's conditions with their add entries and V2 file conversions, and the reader of an earlier build's
/// conditions join the registry through the same contracts the integrations use.
/// </summary>
[StaticConstructorOnStartup]
public static class SpecialSettingsRegistration
{
    static SpecialSettingsRegistration()
    {
        ServiceRegistry.Add<ISpecialRulesSource>(new ConditionSpecialRulesSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new BondConditionOptionsSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new PregnancyConditionOptionsSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new DiseaseConditionOptionsSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new TrainingConditionOptionsSource());
#pragma warning disable CS0612, CS0618
        ServiceRegistry.Add<ILegacyConditionReader>(new EarlierConditionReaders());
#pragma warning restore CS0612, CS0618
        RuleConverters.Add<IV2ConditionConverter>(new V2BondConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2PregnancyConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2DiseaseConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2DiseaseAnyConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2TrainingConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2TrainingGeneralConditionConverter());
        RuleConverters.Add<IV2SpecialRuleConverter>(new V2ConditionCullRuleConverter());
        RuleConverters.Add<IV2SpecialRuleConverter>(new V2ConditionProtectRuleConverter());
    }
}
