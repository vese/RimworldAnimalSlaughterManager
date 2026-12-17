using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>Disease condition options of the special lists' add-condition menu: a specific disease (submenu) and any
/// disease at all — the latter named by both variants of its condition (ConditionMenuLabelHelper).</summary>
public sealed class DiseaseConditionOptionsSource : IConditionOptionsSource
{
    private static readonly DefListCache<HediffDef> sickDefs = new();

    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondAddDisease.Translate(),
            () => OpenDiseaseSubmenu(addCondition)));
        options.Add(new FloatMenuOption(ConditionMenuLabelHelper.Variants(ASMKeys.CondDiseaseAnyHas.Translate(), ASMKeys.CondDiseaseAnyMissing.Translate()), () => addCondition(new DiseaseAnyCondition { has = true })));
    }

    // The submenu of the diseases that make sick; the chosen one is the condition of a new rule.
    private static void OpenDiseaseSubmenu(Action<SpecialListCondition> addCondition)
    {
        var options = new List<FloatMenuOption>();
        var sorted = sickDefs.Get(() => [.. DefDatabase<HediffDef>.AllDefs.Where(d => d.makesSickThought).OrderBy(d => d.LabelCap.ToString())]);
        HashSet<string> namesakes = [.. sorted.GroupBy(d => d.LabelCap.ToString()).Where(g => g.Count() > 1).Select(g => g.Key)];
        foreach (var def in sorted)
        {
            var label = def.LabelCap.ToString();
            if (namesakes.Contains(label))
            {
                label = $"{label} ({def.defName})";
            }
            options.Add(new FloatMenuOption(ASMKeys.CondHasSub.Translate(label), () => addCondition(new DiseaseCondition { has = true, disease = def })));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }
}
