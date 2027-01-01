using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The genetic disease rule option of the add-rule menu: offered for a kind whose animals can get a genetic disease —
/// the hybrids of Vanilla Genetics Expanded — alone; every other kind gets no entry at all, gray or plain. Named by the
/// common name of what the rule checks — the genetic disease — not by a variant, the option adds the «has» one. The
/// question is asked of the rule itself, so a preset applied to a list leaves out the same rule the menu does not offer.
/// </summary>
public sealed class GeneticDiseaseRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        var offered = new GeneticDiseasePriorityRule { has = true };

        // A rule that cannot match an animal of the kind is not offered.
        if (offered.IsSuitableFor(bucket) && offered.WorksForKind(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondGeneralGeneticDisease.Translate(), () => addRule(offered)));
        }
    }
}
