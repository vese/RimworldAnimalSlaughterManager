using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>Adds the gene rule option to the add-rule menu: the «Gene...» item opens the submenu of the genes
/// of Animal Genetics, named as the mod names them, in its order; a chosen one adds the «below» rule with the
/// threshold of the norm. A gene the kind's animals cannot have — the yield gene of a kind with nothing to
/// gather — is left out: the rule itself answers for the kind (BasePriorityRule.WorksForKind), so a preset
/// applied to the kind leaves out the same rule the menu does not offer.</summary>
public sealed class GeneRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        var offered = AgApi.GetGenes().Where(gene => new GenePriorityRule { gene = gene }.WorksForKind(animalDef)).ToList();

        if (offered.Count == 0)
        {
            return;
        }

        options.Add(new FloatMenuOption(ASMKeys.CondAddGene.Translate(), () => OpenGeneMenu(offered, addRule)));
    }

    // Every option is named by the rule it adds — «{gene} below 100 %», the variant of the rule.
    private static void OpenGeneMenu(List<StatDef> genes, Action<BasePriorityRule> addRule)
    {
        var options = genes.Select(gene => new FloatMenuOption(
            new GenePriorityRule { gene = gene }.Label,
            () => addRule(new GenePriorityRule { gene = gene }))).ToList();

        Find.WindowStack.Add(new FloatMenu(options));
    }
}
