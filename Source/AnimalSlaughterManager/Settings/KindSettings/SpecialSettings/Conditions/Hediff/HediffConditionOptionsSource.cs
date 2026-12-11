using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The hediff condition options of the special lists' add-condition menu, by the groups of hediffs: an injury
/// and an implant — a condition by one of them or by any; an effect — a condition by one. One option per
/// condition: each adds the «has» variant, the «has not» one is reached by clicking the condition's label in
/// the row.
/// </summary>
public sealed class HediffConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondAddInjury.Translate(), () => OpenSubmenu(HediffGroup.Injury, hediff => addCondition(new HediffCondition { has = true, hediff = hediff }))));
        options.Add(new FloatMenuOption(ASMKeys.CondInjuryAnyHas.Translate(), () => addCondition(new HediffAnyCondition { has = true, group = HediffGroup.Injury })));
        options.Add(new FloatMenuOption(ASMKeys.CondAddImplant.Translate(), () => OpenSubmenu(HediffGroup.Implant, hediff => addCondition(new HediffCondition { has = true, hediff = hediff }))));
        options.Add(new FloatMenuOption(ASMKeys.CondImplantAnyHas.Translate(), () => addCondition(new HediffAnyCondition { has = true, group = HediffGroup.Implant })));
        options.Add(new FloatMenuOption(ASMKeys.CondAddEffect.Translate(), () => OpenSubmenu(HediffGroup.Effect, hediff => addCondition(new HediffCondition { has = true, hediff = hediff }))));
    }

    // The hediffs of the group, by label, each adding a condition by it.
    private static void OpenSubmenu(HediffGroup group, Action<HediffDef> addBy)
    {
        var options = new List<FloatMenuOption>();

        foreach (var hediff in HediffGroupDefs.Get(group))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondHasSub.Translate(HediffGroupLabels.Get(hediff)), () => addBy(hediff)));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }
}
