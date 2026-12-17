using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The hediff condition options of the special lists' add-condition menu, by the kinds of hediffs: an injury — a
/// condition by one of them, by any wound that still heals or by any lasting injury; an implant — a condition by
/// one of them or by any; an effect — a condition by one. One option per condition: each adds the «has» variant,
/// the «has not» one is reached by clicking the condition's label in the row. A condition by any of a kind has no
/// hediff to be named by, so its option is named by both its variants (ConditionMenuLabelHelper): the «has not»
/// one is seen before the condition is added.
/// </summary>
public sealed class HediffConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondAddInjury.Translate(), () => OpenSubmenu(HediffConditionKind.Injury, hediff => addCondition(new HediffCondition { has = true, hediff = hediff }))));
        options.Add(new FloatMenuOption(ConditionMenuLabelHelper.GetLabel(ASMKeys.CondInjuryAnyHas.Translate(), ASMKeys.CondInjuryAnyMissing.Translate()), () => addCondition(new HediffAnyCondition { has = true, kind = HediffAnyConditionKind.Injury })));
        options.Add(new FloatMenuOption(ConditionMenuLabelHelper.GetLabel(ASMKeys.CondInjuryLastingHas.Translate(), ASMKeys.CondInjuryLastingMissing.Translate()), () => addCondition(new HediffAnyCondition { has = true, kind = HediffAnyConditionKind.LastingInjury })));
        options.Add(new FloatMenuOption(ASMKeys.CondAddImplant.Translate(), () => OpenSubmenu(HediffConditionKind.Implant, hediff => addCondition(new HediffCondition { has = true, hediff = hediff }))));
        options.Add(new FloatMenuOption(ConditionMenuLabelHelper.GetLabel(ASMKeys.CondImplantAnyHas.Translate(), ASMKeys.CondImplantAnyMissing.Translate()), () => addCondition(new HediffAnyCondition { has = true, kind = HediffAnyConditionKind.Implant })));
        options.Add(new FloatMenuOption(ASMKeys.CondAddEffect.Translate(), () => OpenSubmenu(HediffConditionKind.Effect, hediff => addCondition(new HediffCondition { has = true, hediff = hediff }))));
    }

    // The hediffs of the kind, by label, each adding a condition by it.
    private static void OpenSubmenu(HediffConditionKind kind, Action<HediffDef> addBy)
    {
        var options = new List<FloatMenuOption>();

        foreach (var hediff in HediffConditionDefs.Get(kind))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondHasSub.Translate(HediffConditionLabels.GetLabel(hediff)), () => addBy(hediff)));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }
}
