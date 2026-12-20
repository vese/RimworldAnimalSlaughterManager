using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>Adds the genetic trait rule option to the add-rule menu: the «Genetic trait...» item opens the submenu of the genetic traits
/// of Animal Genetics, each named as the mod names the trait, in its order; a chosen one adds the «below» rule with the
/// threshold of the norm. A genetic trait the kind's animals cannot have — the yield genetic trait of a kind with nothing to
/// gather — is left out: the rule itself answers for the kind (BasePriorityRule.WorksForKind), so a preset
/// applied to the kind leaves out the same rule the menu does not offer.</summary>
public sealed class GeneticTraitRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        var offered = AgApi.GetGeneticTraits().Where(geneticTrait => new GeneticTraitPriorityRule { geneticTrait = geneticTrait }.WorksForKind(animalDef)).ToList();

        if (offered.Count == 0)
        {
            return;
        }

        options.Add(new FloatMenuOption(ASMKeys.CondAddGeneticTrait.Translate(), () => OpenGeneticTraitMenu(offered, addRule)));
    }

    // Every option is named as the mod names the genetic trait — without the direction and the threshold;
        // the rule a chosen one adds is the «{genetic trait} below 100 %» variant.
    private static void OpenGeneticTraitMenu(List<StatDef> geneticTraits, Action<BasePriorityRule> addRule)
    {
        var options = geneticTraits.Select(geneticTrait => new FloatMenuOption(
            AgApi.GetGeneticTraitLabel(geneticTrait),
            () => addRule(new GeneticTraitPriorityRule { geneticTrait = geneticTrait }))).ToList();

        Find.WindowStack.Add(new FloatMenu(options));
    }
}
