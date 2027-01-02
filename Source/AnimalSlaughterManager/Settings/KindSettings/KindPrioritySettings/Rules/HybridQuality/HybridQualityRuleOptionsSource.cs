using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The hybrid quality rule option of the add-rule menu: offered in every bucket of the list — the two of a kind without
/// sexes too — and only for a kind whose animals have the hybrid quality; the animals of the game and of other mods get
/// no entry at all, gray or plain. Named by the common name of what the rule checks — the hybrid quality — not by a
/// variant, the option adds the «not below normal» one. Both answers are asked of the rule itself, so a preset applied
/// to a list leaves out the same rule the menu of it does not offer.
/// </summary>
public sealed class HybridQualityRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        var offered = new HybridQualityPriorityRule();

        // A rule that cannot match an animal of the kind is not offered — the mod is off, or the kind is not a hybrid.
        if (offered.IsSuitableFor(bucket) && offered.WorksForKind(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondGeneralHybridQuality.Translate(), () => addRule(offered)));
        }
    }
}
