using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>Training rule options of the add-rule menu: a specific trainable (submenu,
/// availability depends on the kind) and the general training-level rule — its option is named by the
/// common name of what the rule checks; no level of the rule is named in it.</summary>
public sealed class TrainingRuleOptionsSource : IRuleOptionsSource
{
    private static readonly DefListCache<TrainableDef> trainables = new();

    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        // «Training...» is left out where its submenu would be empty: the impossible skills are not shown, and the
        // game trains the kind in none.
        if (ImpossibleItemsHelper.IsSkillSubmenuOffered(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondAddTraining.Translate(),
                () => OpenTrainingSubmenu(animalDef, addRule)));
        }

        options.Add(new FloatMenuOption(ASMKeys.CondTrainingLevel.Translate(),
            () => addRule(new TrainingGeneralPriorityRule { type = TrainingGeneralType.None })));
    }

    // Training submenu: available trainables for this kind first (white), unavailable below (gray) — while the mod's
    // setting shows them.
    private static void OpenTrainingSubmenu(ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        var options = new List<FloatMenuOption>();

        // The label order is cached; the availability split depends on the kind and is made per opening.
        // An unavailable trainable is one the rule rows would mark: the kind can't be trained in it.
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
                new FloatMenuOption(label, () => addRule(new TrainingPriorityRule { has = true, trainable = def }), icon, col) :
                new GrayFloatMenuOption(label, () => addRule(new TrainingPriorityRule { has = true, trainable = def }), icon, col, col));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }
}
