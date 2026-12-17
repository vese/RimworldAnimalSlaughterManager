using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Adds the trait condition options to the special lists' add-condition menu: concrete traits via the trait picker
/// and the general «any trait» condition — its option is named by both of the condition's «has» and «has not»
/// variants (ConditionMenuLabelHelper); the trait type and the inheritability it cycles in the row are not named.
/// </summary>
public sealed class TraitConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        // Trait options only when ATS trait content is actually loaded.
        if (!AtsApi.HasAvailableTraits)
        {
            return;
        }

        options.Add(new FloatMenuOption(ASMKeys.CondAddTrait.Translate(),
            () => Find.WindowStack.Add(new Dialog_TraitPicker(animalDef, picked =>
            {
                foreach (var def in picked)
                {
                    addCondition(new TraitCondition { has = true, trait = def });
                }
            }))));
        options.Add(new FloatMenuOption(ConditionMenuLabelHelper.GetLabel(ASMKeys.CondTraitHas.Translate(), ASMKeys.CondTraitMissing.Translate()),
            () => addCondition(new TraitGeneralCondition { has = true, type = TraitType.Both })));
    }
}
