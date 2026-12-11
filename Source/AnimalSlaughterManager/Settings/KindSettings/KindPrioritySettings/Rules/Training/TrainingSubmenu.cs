using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>The submenu of the trainables — those available to the kind first; the chosen one goes to add.</summary>
internal static class TrainingSubmenu
{
    private static readonly DefListCache<TrainableDef> trainables = new();

    public static void Open(ThingDef animalDef, Action<TrainableDef> add)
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
                new FloatMenuOption(label, () => add(def), icon, col) :
                new GrayFloatMenuOption(label, () => add(def), icon, col, col));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }
}
