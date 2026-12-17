using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The pregnancy condition option of the special lists' add-condition menu — offered for a kind whose animals can
/// get pregnant; a kind without sexes or one whose animals never get pregnant gets no entry at all, gray or plain.
/// Named by both variants of the condition (ConditionMenuLabelHelper), the option adds the «pregnant» one.
/// </summary>
public sealed class PregnancyConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        // A rule that cannot match an animal of the kind is not offered.
        if (KindSexHelper.CanGetPregnant(animalDef))
        {
            options.Add(new FloatMenuOption(ConditionMenuLabelHelper.GetLabel(ASMKeys.CondPregnantHas.Translate(), ASMKeys.CondPregnantMissing.Translate()), () => addCondition(new PregnancyCondition { has = true })));
        }
    }
}
