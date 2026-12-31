using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>Disease condition options of the special lists' add-condition menu: a specific disease (submenu) and any
/// disease at all — the latter named by the common name of what its condition checks, not by a variant.</summary>
public sealed class DiseaseConditionOptionsSource : IConditionOptionsSource
{
    private static readonly DefListCache<HediffDef> sickDefs = new();

    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        // «Disease...» is left out where its submenu would be empty: the impossible diseases are not shown, and the
        // game brings none to the kind — as «Implant...» is in the hediff source.
        if (ImpossibleItemsHelper.IsDiseaseSubmenuOffered(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondAddDisease.Translate(),
                () => OpenDiseaseSubmenu(animalDef, addCondition)));
        }

        options.Add(new FloatMenuOption(ASMKeys.CondGeneralAnyDisease.Translate(), () => addCondition(new DiseaseAnyCondition { has = true })));
    }

    // The submenu of the diseases that make sick, offered as the implants are: the ones the game lets the kind's
    // animals catch first (white), the others below (gray) — while the mod's setting shows them, as the rules' menu
    // offers them; the chosen one is the condition of a new rule. A gray one is one the condition's row would mark:
    // the game brings the disease to no animal of the kind. It can still be chosen.
    private static void OpenDiseaseSubmenu(ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        var options = new List<FloatMenuOption>();
        var sorted = sickDefs.Get(() => [.. DefDatabase<HediffDef>.AllDefs.Where(d => d.makesSickThought).OrderBy(d => d.LabelCap.ToString())]);
        HashSet<string> namesakes = [.. sorted.GroupBy(d => d.LabelCap.ToString()).Where(g => g.Count() > 1).Select(g => g.Key)];
        var entries = sorted
            .Select(def => (def, available: HediffApplicabilityHelper.IsApplicableToKind(def, animalDef)))
            .OrderByDescending(entry => entry.available)
            .Where(entry => ImpossibleItemsHelper.IsShown(entry.available));
        foreach (var (def, available) in entries)
        {
            var label = def.LabelCap.ToString();
            if (namesakes.Contains(label))
            {
                label = $"{label} ({def.defName})";
            }
            options.Add(available ?
                new FloatMenuOption(ASMKeys.CondHasSub.Translate(label), () => addCondition(new DiseaseCondition { has = true, disease = def })) :
                new GrayFloatMenuOption(ASMKeys.CondHasSub.Translate(label), () => addCondition(new DiseaseCondition { has = true, disease = def }), null, Color.gray, Color.gray));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }
}
