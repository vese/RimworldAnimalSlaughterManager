using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The genetic disease condition option of the special lists' add-condition menu — offered for a kind whose animals can
/// get a genetic disease, the hybrids of Vanilla Genetics Expanded; every other kind gets no entry at all, gray or plain.
/// Named by the common name of what the condition checks — the genetic disease — not by a variant, the option adds
/// the «has» one.
/// </summary>
public sealed class GeneticDiseaseConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        // A condition that cannot match an animal of the kind is not offered.
        if (GeneticDiseaseHelper.CanGetGeneticDiseases(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondGeneralGeneticDisease.Translate(), () => addCondition(new GeneticDiseaseCondition { has = true })));
        }
    }
}
