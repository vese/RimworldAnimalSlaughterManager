using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The bond rule option of the add-rule menu: named by both variants of the rule
/// (RuleMenuLabelHelper), it adds the «bonded» one.</summary>
public sealed class BondRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        options.Add(new FloatMenuOption(RuleMenuLabelHelper.Variants(ASMKeys.CondBondHas.Translate(), ASMKeys.CondBondMissing.Translate()), () => addRule(new BondPriorityRule { has = true })));
    }
}
