using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>Disease condition options of the special lists' add-condition menu: a specific disease (submenu) and any disease at all.</summary>
public sealed class DiseaseConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialRuleCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondAddDisease.Translate(),
            () => DiseaseSubmenu.Open(disease => addCondition(new DiseaseCondition { has = true, disease = disease }))));
        options.Add(new FloatMenuOption(ASMKeys.CondDiseaseAnyHas.Translate(), () => addCondition(new DiseaseAnyCondition { has = true })));
    }
}
