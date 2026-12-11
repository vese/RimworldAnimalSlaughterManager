using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>The submenu of the diseases that make sick; the chosen one goes to add.</summary>
internal static class DiseaseSubmenu
{
    private static readonly DefListCache<HediffDef> sickDefs = new();

    public static void Open(Action<HediffDef> add)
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

            options.Add(new FloatMenuOption(ASMKeys.CondHasSub.Translate(label), () => add(def)));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }
}
