using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The life-stage entry of the add-rule menu: named by the common name of what the rule checks —
/// the life stage — and opening a submenu of the kind's selectable stages. The entry stands only where its
/// submenu would not be empty: the stages of the bucket's age group alone, in the race list's order; a kind
/// without selectable stages gets no entry in any list. The chosen stage is added as the «has» variant.</summary>
public sealed class LifeStageRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        var submenu = GetStageOptions(animalDef, RuleBuckets.IsAdult(bucket), addRule);

        if (submenu.Count == 0)
        {
            return;
        }

        options.Add(new FloatMenuOption(ASMKeys.CondAddLifeStage.Translate(), () => Find.WindowStack.Add(new FloatMenu(submenu))));
    }

    // The kind's selectable stages of the bucket's age group — the submenu's entries; empty — no entry.
    internal static List<FloatMenuOption> GetStageOptions(ThingDef animalDef, bool adult, Action<BasePriorityRule> addRule)
    {
        var options = new List<FloatMenuOption>();

        foreach (var stage in KindLifeStageHelper.GetSelectableStages(animalDef))
        {
            if (stage.reproductive == adult)
            {
                options.Add(new FloatMenuOption(stage.LabelCap, () => addRule(new LifeStagePriorityRule { has = true, stage = stage })));
            }
        }

        return options;
    }
}
