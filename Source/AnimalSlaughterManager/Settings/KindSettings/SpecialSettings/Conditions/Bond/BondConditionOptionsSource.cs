using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The bond condition option of the special lists' add-condition menu: named by both variants of the
/// condition (ConditionMenuLabelHelper), it adds the «bonded» one.</summary>
public sealed class BondConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ConditionMenuLabelHelper.GetLabel(ASMKeys.CondBondHas.Translate(), ASMKeys.CondBondMissing.Translate()), () => addCondition(new BondCondition { has = true })));
    }
}
