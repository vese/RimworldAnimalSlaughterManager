using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>Disease rule options of the add-rule menu: a specific disease (submenu) and any
/// disease at all.</summary>
public sealed class DiseaseRuleOptionsSource : IRuleOptionsSource
{
    private static readonly DefListCache<HediffDef> sickDefs = new();

    public void AddRuleOptions(List<FloatMenuOption> options, bool male, bool adult, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondAddDisease.Translate(),
            () => OpenDiseaseSubmenu(addRule)));
        AddOption(options, ASMKeys.CondDiseaseAnyHas.Translate(), () => new DiseaseAnyPriorityRule { has = true }, addRule);
    }

    private static void OpenDiseaseSubmenu(Action<BasePriorityRule> addRule)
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

            AddOption(options, ASMKeys.CondHasSub.Translate(label), () => new DiseasePriorityRule { has = true, disease = def }, addRule);
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void AddOption(List<FloatMenuOption> options, TaggedString label, Func<BasePriorityRule> factory, Action<BasePriorityRule> addRule)
    {
        options.Add(new FloatMenuOption(label, () => addRule(factory())));
    }
}
