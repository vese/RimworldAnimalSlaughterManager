using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>Training condition options of the special lists' add-condition menu: a specific trainable (submenu, availability depends on the kind) and the general training level — its option is named by the common name of what the condition checks; no level of the condition is named in it.</summary>
public sealed class TrainingConditionOptionsSource : IConditionOptionsSource
{
    private static readonly DefListCache<TrainableDef> trainables = new();

    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        // «Training...» is left out where its submenu would be empty: the impossible skills are not shown, and the
        // game trains the kind in none.
        if (ImpossibleItemsHelper.IsSkillSubmenuOffered(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondAddTraining.Translate(),
                () => OpenTrainingSubmenu(animalDef, addCondition)));
        }

        options.Add(new FloatMenuOption(ASMKeys.CondTrainingLevel.Translate(),
            () => addCondition(new TrainingGeneralCondition { type = TrainingGeneralType.None })));
    }

    // The training submenu: the kind's available trainables first (white), unavailable below (gray) — while the
    // mod's setting shows them; the chosen one is the condition of a new rule.
    private static void OpenTrainingSubmenu(ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        var options = new List<FloatMenuOption>();
        // The label order is cached; the availability split depends on the kind and is made per opening.
        // An unavailable trainable is one the condition rows would mark: the kind can't be trained in it.
        var entries = trainables.Get(() => [.. DefDatabase<TrainableDef>.AllDefs.OrderBy(t => t.LabelCap.ToString())])
            .Select(trainable => (trainable, available: TrainingApplicabilityHelper.IsApplicableToKind(trainable, animalDef)))
            .OrderByDescending(entry => entry.available)
            .Where(entry => ImpossibleItemsHelper.IsShown(entry.available))
            .ToList();

        foreach (var (def, avail) in entries)
        {
            var icon = string.IsNullOrEmpty(def.icon) ? null : def.Icon;
            var col = avail ? Color.white : Color.gray;
            var label = ASMKeys.CondTrainingLearnedSub.Translate(def.LabelCap);
            options.Add(avail ?
                new FloatMenuOption(label, () => addCondition(new TrainingCondition { has = true, trainable = def }), icon, col) :
                new GrayFloatMenuOption(label, () => addCondition(new TrainingCondition { has = true, trainable = def }), icon, col, col));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }
}
