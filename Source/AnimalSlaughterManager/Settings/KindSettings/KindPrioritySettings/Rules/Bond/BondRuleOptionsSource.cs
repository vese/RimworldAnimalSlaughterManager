using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The bond rule option of the add-rule menu: named by the common name of what the rule checks — the
/// bond — not by a variant, it adds the «bonded» one.</summary>
public sealed class BondRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondGeneralBond.Translate(), () => addRule(new BondPriorityRule { has = true })));
    }
}
