using Verse;

namespace ASM;

/// <summary>
/// Self-registration of the core's own rules: their add-rule options and their V2 file conversions join the registry
/// through the same contracts the integrations use.
/// </summary>
[StaticConstructorOnStartup]
public static class KindPrioritySettingsRegistration
{
    static KindPrioritySettingsRegistration()
    {
        ServiceRegistry.Add<IRuleOptionsSource>(new PregnancyRuleOptionsSource());
        ServiceRegistry.Add<IRuleOptionsSource>(new BondRuleOptionsSource());
        ServiceRegistry.Add<IRuleOptionsSource>(new HediffRuleOptionsSource());
        ServiceRegistry.Add<IRuleOptionsSource>(new TrainingRuleOptionsSource());
        ServiceRegistry.Add<IRuleOptionsSource>(new DragonGenomeRuleOptionsSource());
        ServiceRegistry.Add<IRuleDefsSource>(new PregnancyRuleDefsSource());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2TrainingGeneralRuleConverter());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2DragonGenomeRuleConverter());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2BondRuleConverter());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2DiseaseRuleConverter());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2DiseaseAnyRuleConverter());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2HediffRuleConverter());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2HediffAnyRuleConverter());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2PregnancyRuleConverter());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2TrainingRuleConverter());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2TrainingGeneralRuleConverter());
    }
}
