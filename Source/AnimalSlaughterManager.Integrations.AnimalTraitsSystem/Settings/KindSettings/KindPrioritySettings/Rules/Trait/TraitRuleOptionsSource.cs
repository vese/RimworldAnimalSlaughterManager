using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>Adds the trait rule options to the add-rule menu: concrete traits via the trait
/// picker and the general «any trait» rule.</summary>
public sealed class TraitRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, bool male, bool adult, ThingDef animalDef, Action<BasePriorityRule> addRule)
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
                    addRule(new TraitPriorityRule { has = true, trait = def });
                }
            }))));

        options.Add(new FloatMenuOption(ASMKeys.CondTraitHas.Translate(),
            () => addRule(new TraitGeneralPriorityRule { has = true, type = TraitType.Both })));
    }
}
