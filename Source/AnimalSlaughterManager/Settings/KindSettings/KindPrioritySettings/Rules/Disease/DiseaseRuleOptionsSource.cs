using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>Disease rule options of the add-rule menu: a specific disease (submenu) and any
/// disease at all.</summary>
public sealed class DiseaseRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, bool male, bool adult, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondAddDisease.Translate(),
            () => DiseaseSubmenu.Open(disease => addRule(new DiseasePriorityRule { has = true, disease = disease }))));
        options.Add(new FloatMenuOption(ASMKeys.CondDiseaseAnyHas.Translate(), () => addRule(new DiseaseAnyPriorityRule { has = true })));
    }
}
