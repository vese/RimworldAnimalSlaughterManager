using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The pregnancy rule option of the add-rule menu; only the adult-female bucket can
/// hold it.</summary>
public sealed class PregnancyRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, bool male, bool adult, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        if (!male && adult)
        {
            options.Add(new FloatMenuOption(ASMKeys.CondPregnantHas.Translate(), () => addRule(new PregnancyPriorityRule { has = true })));
        }
    }
}
