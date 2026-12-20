using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Adds the genetic trait condition's option to the add-condition menu of the special lists — protection and force-cull:
/// the «Genetic trait...» item opens the submenu of the genetic traits of Animal Genetics, each named as the mod names
/// the trait, in its order; a chosen one adds the «below» condition with the threshold of the norm. A genetic trait the
/// kind's animals cannot have — the yield genetic trait of a kind with nothing to gather — is left out: the condition
/// itself answers for the kind (SpecialListCondition.WorksForKind), so a preset applied to the kind leaves out the same
/// rule the menu does not offer.
/// </summary>
public sealed class GeneConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        var offered = AgApi.GetGenes().Where(gene => new GeneCondition { gene = gene }.WorksForKind(animalDef)).ToList();

        if (offered.Count == 0)
        {
            return;
        }

        options.Add(new FloatMenuOption(ASMKeys.CondAddGene.Translate(), () => OpenGeneMenu(offered, addCondition)));
    }

    // Every option is named as the mod names the genetic trait — without the direction and the threshold;
    // the condition a chosen one adds is the «{genetic trait} below 100 %» variant.
    private static void OpenGeneMenu(List<StatDef> genes, Action<SpecialListCondition> addCondition)
    {
        var options = genes.Select(gene => new FloatMenuOption(
            AgApi.GetGeneLabel(gene),
            () => addCondition(new GeneCondition { gene = gene }))).ToList();

        Find.WindowStack.Add(new FloatMenu(options));
    }
}
