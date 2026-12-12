using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>The pregnancy rule option of the add-rule menu; only the adult-female bucket can
/// hold it — for a kind without a sex, its adults list. Gray for a kind whose animals never get
/// pregnant.</summary>
public sealed class PregnancyRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        // The bucket of adult females — and of a kind without sexes, its adults: the two where the rule can lie.
        if (bucket is RuleBucket.AdultFemale or RuleBucket.AdultSexless)
        {
            var label = ASMKeys.CondPregnantHas.Translate();
            var add = () => addRule(new PregnancyPriorityRule { has = true });

            if (KindSexHelper.CanGetPregnant(animalDef))
            {
                options.Add(new FloatMenuOption(label, add));
            }
            else
            {
                // Still selectable — a preset brings such a rule too; the row then carries the notice.
                options.Add(new GrayFloatMenuOption(label, add, null, Color.white, Color.gray));
            }
        }
    }
}
