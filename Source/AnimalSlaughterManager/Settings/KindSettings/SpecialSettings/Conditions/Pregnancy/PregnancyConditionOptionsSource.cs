using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The pregnancy condition option of the special lists' add-condition menu — offered for every kind, a special
/// rule's scope being its own; gray for a kind whose animals never get pregnant.
/// </summary>
public sealed class PregnancyConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        var label = ASMKeys.CondPregnantHas.Translate();
        var add = () => addCondition(new PregnancyCondition { has = true });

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
