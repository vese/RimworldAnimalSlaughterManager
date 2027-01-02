using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The dragon genome rule option of the add-rule menu: offered for a kind whose animals carry the dragon
/// genome alone — a kind without it gets no entry at all, gray or plain; in every list. Named by the common name of
/// what the rule checks — the dragon genome — not by a variant, the option adds the «with» one. The answer is asked
/// of the rule itself, so a preset applied to a list leaves out the same rule the menu of it does not offer.</summary>
public sealed class DragonGenomeRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        var offered = new DragonGenomePriorityRule { has = true };

        // A rule that cannot match an animal of the kind is not offered.
        if (offered.WorksForKind(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondGeneralDragonGenome.Translate(), () => addRule(offered)));
        }
    }
}
