using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The pregnancy condition option of the special lists' add-condition menu; a special rule's scope is its own, so the option is offered for every kind.</summary>
public sealed class PregnancyConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialRuleCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondPregnantHas.Translate(), () => addCondition(new PregnancyCondition { has = true })));
    }
}
