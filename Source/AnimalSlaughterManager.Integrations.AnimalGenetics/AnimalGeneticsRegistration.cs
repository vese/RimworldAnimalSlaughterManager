using Verse;

namespace ASM;

/// <summary>
/// Self-registration of the Animal Genetics integration: the converters of the file form of the genetic trait rule
/// and of the genetic trait condition of the special lists, and the special-rules source that explains the missing
/// mod, register unconditionally; the options sources — the «Genetic trait...» items of the add-rule and
/// add-condition menus — and the source of the slaughter signals by the genetic traits — only with Animal Genetics
/// active. The core resolves them through the registry contracts only.
/// </summary>
[StaticConstructorOnStartup]
public static class AnimalGeneticsRegistration
{
    static AnimalGeneticsRegistration()
    {
        // Unconditional: the rule type lives in this assembly, so a save of main still loads its genetic trait rules with
        // Animal Genetics off (the core prunes the rules whose stat the mod defined), and a preset's genetic trait rules
        // convert whatever the mod's state.
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityGeneticTraitRuleConverter());

        // Unconditional, the same way: the condition type lives in this assembly too — a save loads its special rules by
        // genetic traits with the mod off (the core prunes the rules whose stat the mod defined), a preset's special rules
        // convert whatever the mod's state —, and the source of the special-rules lists stays to show its notice.
        RuleConverters.Add<IV2ConditionConverter>(new V2GeneticTraitConditionConverter());
        ServiceRegistry.Add<ISpecialRulesSource>(new GeneticTraitSpecialRulesSource());

        if (!ModsConfig.IsActive(AgApi.PackageId))
        {
            return;
        }

        ServiceRegistry.Add<IRuleOptionsSource>(new GeneticTraitRuleOptionsSource());
        ServiceRegistry.Add<IPawnSlaughterSignals>(new GeneticTraitSlaughterSignals());
        ServiceRegistry.Add<IConditionOptionsSource>(new GeneticTraitConditionOptionsSource());
    }
}
