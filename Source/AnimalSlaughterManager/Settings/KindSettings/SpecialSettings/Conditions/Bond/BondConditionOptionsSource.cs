using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The bond condition option of the special lists' add-condition menu.</summary>
public sealed class BondConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondBondHas.Translate(), () => addCondition(new BondCondition { has = true })));
    }
}
