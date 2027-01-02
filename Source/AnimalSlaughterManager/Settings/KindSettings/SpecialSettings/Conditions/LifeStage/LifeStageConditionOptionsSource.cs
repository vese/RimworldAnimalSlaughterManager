using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>The life-stage condition entry of the special lists' add-condition menu: named by the common
/// name of what the condition checks — the life stage — and opening a submenu of the kind's selectable
/// stages, in the race list's order. No entry without selectable stages and without a kind; the chosen
/// stage is added as the «has» variant. Both special lists take it: the entry goes to the menu of the
/// protection and of the force-cull list alike.</summary>
public sealed class LifeStageConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        var stages = KindLifeStageHelper.GetSelectableStages(animalDef);

        if (stages.Count == 0)
        {
            return;
        }

        var submenu = stages.Select(stage => new FloatMenuOption(stage.LabelCap, () => addCondition(new LifeStageCondition { has = true, stage = stage }))).ToList();

        options.Add(new FloatMenuOption(ASMKeys.CondAddLifeStage.Translate(), () => Find.WindowStack.Add(new FloatMenu(submenu))));
    }
}
