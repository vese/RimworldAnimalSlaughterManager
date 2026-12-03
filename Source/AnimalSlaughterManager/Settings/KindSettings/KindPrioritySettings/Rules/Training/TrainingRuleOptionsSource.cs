using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>Training rule options of the add-rule menu: a specific trainable (submenu,
/// availability depends on the kind) and the general training-level rule.</summary>
public sealed class TrainingRuleOptionsSource : IRuleOptionsSource
{
    private static readonly DefListCache<TrainableDef> trainables = new();

    public void AddRuleOptions(List<FloatMenuOption> options, bool male, bool adult, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondAddTraining.Translate(),
            () => OpenTrainingSubmenu(animalDef, addRule)));
        options.Add(new FloatMenuOption(ASMKeys.CondTrainingLevel.Translate(),
            () => addRule(new TrainingGeneralPriorityRule { type = TrainingGeneralType.None })));
    }

    // Training submenu: available trainables for this kind first (white), unavailable below (gray).
    private static void OpenTrainingSubmenu(ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        var trainability = animalDef.race?.trainability;

        var options = new List<FloatMenuOption>();

        bool IsAvailable(TrainableDef td) => trainability != null && td.requiredTrainability != null &&
            td.requiredTrainability.intelligenceOrder <= trainability.intelligenceOrder;

        // The label order is cached; the availability split depends on the kind and is made per opening.
        foreach (var def in trainables.Get(() => [.. DefDatabase<TrainableDef>.AllDefs.OrderBy(t => t.LabelCap.ToString())]).OrderByDescending(IsAvailable))
        {
            var avail = IsAvailable(def);
            var icon = string.IsNullOrEmpty(def.icon) ? null : def.Icon;
            var col = avail ? Color.white : Color.gray;
            var label = ASMKeys.CondTrainingLearnedSub.Translate(def.LabelCap);

            options.Add(avail ?
                new FloatMenuOption(label, () => addRule(new TrainingPriorityRule { has = true, trainable = def }), icon, col) :
                new GrayFloatMenuOption(label, () => addRule(new TrainingPriorityRule { has = true, trainable = def }), icon, col, col));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }
}
