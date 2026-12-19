using Verse;

namespace ASM;

/// <summary>
/// Self-registration of the Animal Genetics integration: the converter of the file form of the gene rule
/// registers unconditionally, the rule's options source — the «Gene...» item of the add-rule menu — only with
/// Animal Genetics active. The core resolves them through the registry contracts only.
/// </summary>
[StaticConstructorOnStartup]
public static class AnimalGeneticsRegistration
{
    static AnimalGeneticsRegistration()
    {
        // Unconditional: the rule type lives in this assembly, so a save of main still loads its gene rules with
        // Animal Genetics off (the core prunes the rules whose stat the mod defined), and a preset's gene rules
        // convert whatever the mod's state.
        RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityGeneRuleConverter());

        if (!ModsConfig.IsActive(AgApi.PackageId))
        {
            return;
        }

        ServiceRegistry.Add<IRuleOptionsSource>(new GeneRuleOptionsSource());
    }
}
