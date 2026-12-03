using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The bond rule option of the add-rule menu.</summary>
public sealed class BondRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, bool male, bool adult, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondBondHas.Translate(), () => addRule(new BondPriorityRule { has = true })));
    }
}
