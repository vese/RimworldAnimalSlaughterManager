using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The age threshold rule option of the add-rule menu: named by the common name of what the rule checks — the
/// age threshold — not by a variant, it adds the «not less than» one with the threshold of a new rule. Offered in every
/// bucket and to every kind, a kind without a sex among them.</summary>
public sealed class AgeThresholdRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondGeneralAgeThreshold.Translate(), () => addRule(new AgeThresholdPriorityRule())));
    }
}
