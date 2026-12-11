using Verse;

namespace ASM;

/// <summary>
/// Self-registration of the Animal Traits System integration: the legacy readers, the converters of the
/// rules and conditions and the section source register unconditionally; the options sources of the
/// priority rules and of the conditions and the slaughter services only with ATS active. The core
/// resolves them through the registry contracts only.
/// </summary>
[StaticConstructorOnStartup]
public static class AnimalTraitsSystemRegistration
{
    public const string PackageId = "luved.animaltraits";

    static AnimalTraitsSystemRegistration()
    {
        // Unconditional: the rule types live in this assembly, so a save of main still loads its trait rules with
        // ATS off (the core prunes the rules whose trait def is missing), a preset's trait rules convert whatever
        // ATS's state, and the special-rules tab shows the source's notice instead of the conditions. The converters of
        // the two former file types read the presets written before the condition rules.
#pragma warning disable CS0612, CS0618
        ServiceRegistry.Add<ILegacySpecialRulesReader>(new LegacySpecialRules());
        ServiceRegistry.Add<ILegacyConditionConverter>(new LegacyTraitConditions());
        RuleConverters.Add<IV2SpecialRuleConverter>(new V2TraitProtectRuleConverter());
        RuleConverters.Add<IV2SpecialRuleConverter>(new V2TraitCullRuleConverter());
#pragma warning restore CS0612, CS0618
        ServiceRegistry.Add<ISpecialRulesSource>(new TraitSpecialRulesSource());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityTraitRuleConverter());
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityTraitGeneralRuleConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2TraitConditionConverter());
        RuleConverters.Add<IV2ConditionConverter>(new V2TraitGeneralConditionConverter());

        if (!ModsConfig.IsActive(PackageId))
        {
            return;
        }

        ServiceRegistry.Add<IRuleOptionsSource>(new TraitRuleOptionsSource());
        ServiceRegistry.Add<IRuleDefsSource>(new TraitRuleDefsSource());
        ServiceRegistry.Add<IConditionOptionsSource>(new TraitConditionOptionsSource());
        ServiceRegistry.Add<IConditionDefsSource>(new TraitConditionDefsSource());
        ServiceRegistry.Add<IPawnSlaughterSignals>(new TraitSlaughterSignals());
        ServiceRegistry.Add<IExternalForceCullSource>(new AtsExternalForceCullSource());
    }
}
