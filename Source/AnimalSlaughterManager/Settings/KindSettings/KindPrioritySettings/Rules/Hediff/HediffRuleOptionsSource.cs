using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The hediff rules of the add-rule menu, by the kinds of hediffs: a disease — its own rule, by one disease or by
/// any; an injury — a rule by one of them, by any wound that still heals or by any lasting injury; an implant — a
/// rule by one of them or by any; an effect — a rule by one. One option per rule: each adds the «has» variant, the
/// «has not» one is reached by clicking the rule's label in the row. A rule by any of a kind has no hediff to be
/// named by, so its option is named by the common name of what the rule checks — the presence of a disease, of
/// an injury that still heals, of a lasting injury, of an implant — never by one of its variants (the spec rule
/// «Названия пунктов общих правил»); the other variant is reached in the row.
/// </summary>
public sealed class HediffRuleOptionsSource : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        // «Disease...» is left out where its submenu would be empty: the impossible diseases are not shown, and the
        // game brings none to the kind — as «Implant...» is below.
        if (ImpossibleItemsHelper.IsDiseaseSubmenuOffered(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondAddDisease.Translate(), () => OpenSubmenu(HediffKind.Disease, animalDef, disease => addRule(new DiseasePriorityRule { has = true, disease = disease }))));
        }

        AddOption(options, ASMKeys.CondGeneralAnyDisease.Translate(), () => addRule(new DiseaseAnyPriorityRule { has = true }));
        options.Add(new FloatMenuOption(ASMKeys.CondAddInjury.Translate(), () => OpenSubmenu(HediffKind.Injury, animalDef, hediff => addRule(new HediffPriorityRule { has = true, hediff = hediff }))));
        AddOption(options, ASMKeys.CondGeneralAnyInjury.Translate(), () => addRule(new HediffAnyPriorityRule { has = true, kind = HediffAnyKind.Injury }));
        AddOption(options, ASMKeys.CondGeneralAnyLastingInjury.Translate(), () => addRule(new HediffAnyPriorityRule { has = true, kind = HediffAnyKind.LastingInjury }));

        // «Implant...» is left out where its submenu would be empty: the impossible implants are not shown, and the
        // game lets none be given to the kind.
        if (ImpossibleItemsHelper.IsImplantSubmenuOffered(animalDef))
        {
            options.Add(new FloatMenuOption(ASMKeys.CondAddImplant.Translate(), () => OpenSubmenu(HediffKind.Implant, animalDef, hediff => addRule(new HediffPriorityRule { has = true, hediff = hediff }))));
        }

        AddOption(options, ASMKeys.CondGeneralAnyImplant.Translate(), () => addRule(new HediffAnyPriorityRule { has = true, kind = HediffAnyKind.Implant }));
        options.Add(new FloatMenuOption(ASMKeys.CondAddEffect.Translate(), () => OpenSubmenu(HediffKind.Effect, animalDef, hediff => addRule(new HediffPriorityRule { has = true, hediff = hediff }))));
    }

    // The hediffs of the kind, by label, each adding a rule by it. The implants and the diseases are offered as the
    // skills are — see AddOptionsByApplicability; the other kinds have no rule of the kind in the game and are offered
    // as they are.
    private static void OpenSubmenu(HediffKind kind, ThingDef animalDef, Action<HediffDef> addBy)
    {
        var options = new List<FloatMenuOption>();

        if (kind is HediffKind.Implant or HediffKind.Disease)
        {
            AddOptionsByApplicability(options, HediffMenuDefs.Get(kind), animalDef, addBy);
            Find.WindowStack.Add(new FloatMenu(options));
            return;
        }

        foreach (var hediff in HediffMenuDefs.Get(kind))
        {
            AddOption(options, ASMKeys.CondHasSub.Translate(HediffDisplay.GetLabel(hediff)), () => addBy(hediff));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    // The submenu of the implants and of the diseases: the ones the game lets the kind's animals have first (white),
    // the others below (gray) — while the mod's setting shows them. A gray one is one the rule's row would mark: the
    // game lets the implant not be given to the kind, or brings the disease to no animal of it. It can still be
    // chosen, as a gray skill can.
    private static void AddOptionsByApplicability(List<FloatMenuOption> options, IEnumerable<HediffDef> hediffs, ThingDef animalDef, Action<HediffDef> addBy)
    {
        var entries = hediffs
            .Select(hediff => (hediff, available: HediffApplicabilityHelper.IsApplicableToKind(hediff, animalDef)))
            .OrderByDescending(entry => entry.available)
            .Where(entry => ImpossibleItemsHelper.IsShown(entry.available));

        foreach (var (hediff, available) in entries)
        {
            var label = ASMKeys.CondHasSub.Translate(HediffDisplay.GetLabel(hediff));

            options.Add(available ?
                new FloatMenuOption(label, () => addBy(hediff)) :
                new GrayFloatMenuOption(label, () => addBy(hediff), null, Color.gray, Color.gray));
        }
    }

    private static void AddOption(List<FloatMenuOption> options, TaggedString label, Action action)
    {
        options.Add(new FloatMenuOption(label, action));
    }
}
