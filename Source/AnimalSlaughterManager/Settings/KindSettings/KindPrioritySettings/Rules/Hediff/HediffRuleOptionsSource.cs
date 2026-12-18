using System;
using System.Collections.Generic;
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
        options.Add(new FloatMenuOption(ASMKeys.CondAddDisease.Translate(), () => OpenSubmenu(HediffKind.Disease, disease => addRule(new DiseasePriorityRule { has = true, disease = disease }))));
        AddOption(options, ASMKeys.CondGeneralAnyDisease.Translate(), () => addRule(new DiseaseAnyPriorityRule { has = true }));
        options.Add(new FloatMenuOption(ASMKeys.CondAddInjury.Translate(), () => OpenSubmenu(HediffKind.Injury, hediff => addRule(new HediffPriorityRule { has = true, hediff = hediff }))));
        AddOption(options, ASMKeys.CondGeneralAnyInjury.Translate(), () => addRule(new HediffAnyPriorityRule { has = true, kind = HediffAnyKind.Injury }));
        AddOption(options, ASMKeys.CondGeneralAnyLastingInjury.Translate(), () => addRule(new HediffAnyPriorityRule { has = true, kind = HediffAnyKind.LastingInjury }));
        options.Add(new FloatMenuOption(ASMKeys.CondAddImplant.Translate(), () => OpenSubmenu(HediffKind.Implant, hediff => addRule(new HediffPriorityRule { has = true, hediff = hediff }))));
        AddOption(options, ASMKeys.CondGeneralAnyImplant.Translate(), () => addRule(new HediffAnyPriorityRule { has = true, kind = HediffAnyKind.Implant }));
        options.Add(new FloatMenuOption(ASMKeys.CondAddEffect.Translate(), () => OpenSubmenu(HediffKind.Effect, hediff => addRule(new HediffPriorityRule { has = true, hediff = hediff }))));
    }

    // The hediffs of the kind, by label, each adding a rule by it.
    private static void OpenSubmenu(HediffKind kind, Action<HediffDef> addBy)
    {
        var options = new List<FloatMenuOption>();

        foreach (var hediff in HediffMenuDefs.Get(kind))
        {
            AddOption(options, ASMKeys.CondHasSub.Translate(HediffDisplay.GetLabel(hediff)), () => addBy(hediff));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void AddOption(List<FloatMenuOption> options, TaggedString label, Action action)
    {
        options.Add(new FloatMenuOption(label, action));
    }
}
