using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The age threshold condition option of the special lists' add-condition menu: named by the common name of
/// what the condition checks — the age threshold — not by a variant, it adds the «not less than» one with the threshold
/// of a new condition. Offered in both lists and to every kind, a kind without a sex among them.</summary>
public sealed class AgeThresholdConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondGeneralAgeThreshold.Translate(), () => addCondition(new AgeThresholdCondition())));
    }
}
