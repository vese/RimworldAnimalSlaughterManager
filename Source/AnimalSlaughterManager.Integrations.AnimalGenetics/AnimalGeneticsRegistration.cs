using Verse;

namespace ASM;

/// <summary>
/// Self-registration of the Animal Genetics integration: the converter of the file form of the genetic trait rule
/// registers unconditionally; the rule's options source — the «Genetic trait...» item of the add-rule menu — and the
/// source of the slaughter signals by the genetic traits — only with Animal Genetics active. The core resolves them
/// through the registry contracts only.
/// </summary>
[StaticConstructorOnStartup]
public static class AnimalGeneticsRegistration
{
    static AnimalGeneticsRegistration()
    {
        // Unconditional: the rule type lives in this assembly, so a save of main still loads its genetic trait rules with
        // Animal Genetics off (the core prunes the rules whose stat the mod defined), and a preset's genetic trait rules
        // convert whatever the mod's state.
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityGeneRuleConverter());

        if (!ModsConfig.IsActive(AgApi.PackageId))
        {
            return;
        }

        ServiceRegistry.Add<IRuleOptionsSource>(new GeneRuleOptionsSource());
        ServiceRegistry.Add<IPawnSlaughterSignals>(new GeneSlaughterSignals());
    }
}
