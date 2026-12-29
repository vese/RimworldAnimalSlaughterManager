using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The hediff condition options of the special lists' add-condition menu, by the kinds of hediffs: an injury — a
/// condition by one of them, by any wound that still heals or by any lasting injury; an implant — a condition by
/// one of them or by any; an effect — a condition by one. One option per condition: each adds the «has» variant,
/// the «has not» one is reached by clicking the condition's label in the row. A condition by any of a kind has no
/// hediff to be named by, so its option is named by the common name of what the condition checks — the presence
/// of an injury, of a lasting injury, of an implant — never by one of its variants (the spec rule «Названия
/// пунктов общих условий»); the other variant is reached in the row.
/// </summary>
public sealed class HediffConditionOptionsSource : IConditionOptionsSource
{
    public void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        options.Add(new FloatMenuOption(ASMKeys.CondAddInjury.Translate(), () => OpenSubmenu(HediffConditionKind.Injury, animalDef, hediff => addCondition(new HediffCondition { has = true, hediff = hediff }))));
        options.Add(new FloatMenuOption(ASMKeys.CondGeneralAnyInjury.Translate(), () => addCondition(new HediffAnyCondition { has = true, kind = HediffAnyConditionKind.Injury })));
        options.Add(new FloatMenuOption(ASMKeys.CondGeneralAnyLastingInjury.Translate(), () => addCondition(new HediffAnyCondition { has = true, kind = HediffAnyConditionKind.LastingInjury })));

        // «Implant...» is left out where its submenu would be empty: the impossible implants are not shown, and the
        // game lets none be given to the kind.
        if (ImpossibleItemsHelper.IsImplantSubmenuOffered(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondAddImplant.Translate(), () => OpenSubmenu(HediffConditionKind.Implant, animalDef, hediff => addCondition(new HediffCondition { has = true, hediff = hediff }))));
        }

        options.Add(new FloatMenuOption(ASMKeys.CondGeneralAnyImplant.Translate(), () => addCondition(new HediffAnyCondition { has = true, kind = HediffAnyConditionKind.Implant })));
        options.Add(new FloatMenuOption(ASMKeys.CondAddEffect.Translate(), () => OpenSubmenu(HediffConditionKind.Effect, animalDef, hediff => addCondition(new HediffCondition { has = true, hediff = hediff }))));
    }

    // The hediffs of the kind, by label, each adding a condition by it. The implants are offered as the skills are —
    // see AddImplantOptions; the other kinds have no rule of the kind in the game and are offered as they are.
    private static void OpenSubmenu(HediffConditionKind kind, ThingDef animalDef, Action<HediffDef> addBy)
    {
        var options = new List<FloatMenuOption>();

        if (kind == HediffConditionKind.Implant)
        {
            AddImplantOptions(options, animalDef, addBy);
            Find.WindowStack.Add(new FloatMenu(options));
            return;
        }

        foreach (var hediff in HediffConditionDefs.Get(kind))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondHasSub.Translate(HediffConditionLabels.GetLabel(hediff)), () => addBy(hediff)));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    // Implant submenu: the implants the game lets be given to the kind's animals first (white), the others below
    // (gray) — while the mod's setting shows them. A gray one is one the condition's row would mark: the game lets
    // the implant not be given to the kind. It can still be chosen, as a gray skill can.
    private static void AddImplantOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<HediffDef> addBy)
    {
        var entries = HediffConditionDefs.Get(HediffConditionKind.Implant)
            .Select(hediff => (hediff, available: HediffApplicabilityHelper.IsApplicableToKind(hediff, animalDef)))
            .OrderByDescending(entry => entry.available)
            .Where(entry => ImpossibleItemsHelper.IsShown(entry.available));

        foreach (var (hediff, available) in entries)
        {
            var label = ASMKeys.CondHasSub.Translate(HediffConditionLabels.GetLabel(hediff));

            options.Add(available ?
                new FloatMenuOption(label, () => addBy(hediff)) :
                new GrayFloatMenuOption(label, () => addBy(hediff), null, Color.gray, Color.gray));
        }
    }
}
