using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The mod's own contribution to the special-rules lists: the rules that test a condition (ConditionSpecialRule).
/// Their add entries come from every registered condition source (IConditionOptionsSource), and their rows are one
/// drawing for every condition: the condition's label, the button replacing it and the rule's scope. A composite
/// condition (CompositeCondition) comes last in the menus and is made in its editor (Dialog_CompositeCondition).
/// </summary>
public sealed class ConditionSpecialRulesSource : ISpecialRulesSource
{
    // The scope controls at the right end of a row, each a button wide with a gap after it: age and sex — and the
    // keep count before them in the protection list.
    private const float KeepWidth = UIConstants.ButtonMinWidth + UIConstants.GapX;
    private const float ScopeWidth = (UIConstants.ButtonMinWidth + UIConstants.GapX) * 2;

    // The replace button at the right end of the condition, with the notice icon to its left when there is one.
    private const float ReplaceWidth = UIConstants.IconSize;
    private const float NoticeWidth = UIConstants.IconSize + UIConstants.GapX;

    public bool Available => true;

    // Never asked for: a notice is shown for a source that is not available.
    public TaggedString MissingModNotice => default;

    // The column titles over the rows' controls, laid out as the rows lay them out.
    public float DrawHeader(SpecialListKind list, float x, float y, float width)
    {
        var wrap = Text.WordWrap;
        var anchor = Text.Anchor;
        var font = Text.Font;
        var color = GUI.color;
        Text.WordWrap = false;
        Text.Anchor = TextAnchor.MiddleCenter;
        Text.Font = GameFont.Small;
        GUI.color = Color.white;

        var labelHeight = Text.LineHeight;
        var left = x + UIConstants.IconSize;
        var controlsWidth = ScopeControlsWidth(list == SpecialListKind.Protect);
        var conditionWidth = x + width - ReorderableList.RowButtonsWidth - controlsWidth - left;
        Widgets.Label(new Rect(left, y, conditionWidth, labelHeight), ASMKeys.Condition.Translate());
        left += conditionWidth;

        if (list == SpecialListKind.Protect)
        {
            Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.Keep.Translate());
            left += KeepWidth;
        }

        Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.AgeScope.Translate());
        left += UIConstants.ButtonMinWidth + UIConstants.GapX;
        Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.GenderScope.Translate());

        Text.WordWrap = wrap;
        Text.Anchor = anchor;
        Text.Font = font;
        GUI.color = color;

        return labelHeight;
    }

    public void AddRuleOptions(List<FloatMenuOption> options, SpecialListKind list, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> add)
    {
        AddConditionOptions(options, animalDef, condition => add([ConditionSpecialRule.For(list, condition)]));

        // The composite is made in its editor; the rule joins the list with its first condition.
        options.Add(new FloatMenuOption(ASMKeys.CompositeAdd.Translate(), () => OpenCompositeEditor(animalDef, composite => add([ConditionSpecialRule.For(list, composite)]))));
    }

    public bool DrawRowContent(Rect content, ISpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace)
    {
        if (rule is not ConditionSpecialRule conditionRule)
        {
            return false;
        }

        DrawRow(content, conditionRule, animalDef, replace);

        return true;
    }

    private static float ScopeControlsWidth(bool protect) => (protect ? KeepWidth : 0f) + ScopeWidth;

    // Every registered condition source's entries; each brings its condition through addCondition. The editor of a
    // composite condition (Dialog_CompositeCondition) builds its menu from them too.
    internal static void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        foreach (var source in ServiceRegistry.GetServices<IConditionOptionsSource>())
        {
            source.AddConditionOptions(options, animalDef, addCondition);
        }
    }

    // A new composite in its editor; onBuilt receives it once it holds a condition.
    private static void OpenCompositeEditor(ThingDef animalDef, Action<CompositeCondition> onBuilt) =>
        Find.WindowStack.Add(new Dialog_CompositeCondition(new CompositeCondition(), animalDef, onBuilt));

    private void DrawRow(Rect content, ConditionSpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace)
    {
        var anchor = Text.Anchor;
        var top = content.y + (content.height - UIConstants.ButtonHeight) / 2f;
        var left = content.x;
        var controlsWidth = ScopeControlsWidth(rule is ConditionProtectRule);

        left += DrawCondition(new Rect(left, top, content.xMax - controlsWidth - left, UIConstants.ButtonHeight), rule, animalDef, replace);

        Text.Anchor = TextAnchor.UpperLeft;

        if (rule is ConditionProtectRule protect)
        {
            DrawKeepCount(new Rect(left, top, UIConstants.ButtonMinWidth, UIConstants.ButtonHeight), protect);
            left += KeepWidth;
        }

        left += Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.ageScope, rule.AgeScopes, val => val.Translate(), rule.SetAgeScope, rule.ScopeTip) + UIConstants.GapX;
        Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.genderScope, rule.GenderScopes, val => val.Translate(), rule.SetGenderScope, rule.ScopeTip);

        Text.Anchor = anchor;
    }

    // The condition as a label button — a click switches a condition's variant and opens a composite's editor — the
    // notice icon when the condition cannot work for the kind, and the button replacing the condition. Returns the
    // width drawn.
    private float DrawCondition(Rect rect, ConditionSpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace)
    {
        var notice = rule.GetKindWarning(animalDef);
        var right = rect.xMax - ReplaceWidth;

        if (notice != null)
        {
            right -= NoticeWidth;
        }

        var iconTop = rect.y + (rect.height - UIConstants.IconSize) / 2f;
        var button = new Rect(rect.x, rect.y, right - rect.x, rect.height);
        var condition = rule.condition;
        var composite = condition as CompositeCondition;

        Widgets.DrawHighlightIfMouseover(button);

        if (Widgets.ButtonInvisible(button) && condition is { HasNullDef: false })
        {
            // A composite has no variant to switch and is too long for a row to show whole: its label opens the editor.
            if (composite != null)
            {
                Find.WindowStack.Add(new Dialog_CompositeCondition(composite, animalDef, onEdited: () => rule.FitScope()));
            }
            else
            {
                condition.ChangeVariant();
                // A variant may take another age group or sex than the one before it: the rule follows its condition.
                rule.FitScope();
            }
        }

        var color = GUI.color;
        var wrap = Text.WordWrap;
        GUI.color = Color.white;
        Text.WordWrap = false;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(button.x + ReorderableList.RowPaddingX, button.y, button.width - ReorderableList.RowPaddingX, button.height), composite?.ShortLabel ?? rule.Label);
        Text.WordWrap = wrap;
        Text.Anchor = TextAnchor.UpperLeft;

        TooltipHandler.TipRegion(button, composite != null ? ASMKeys.CompositeEditTip.Translate(composite.Label) : ASMKeys.CondToggleTip.Translate());

        if (notice != null)
        {
            var noticeRect = new Rect(button.xMax + UIConstants.GapX, iconTop, UIConstants.IconSize, UIConstants.IconSize);
            GUI.DrawTexture(noticeRect, UIIcons.Warning);
            TooltipHandler.TipRegion(noticeRect, notice);
        }

        var replaceRect = new Rect(rect.xMax - ReplaceWidth, iconTop, UIConstants.IconSize, UIConstants.IconSize);
        TooltipHandler.TipRegion(replaceRect, ASMKeys.ReplaceCondition.Translate());

        if (Widgets.ButtonImage(replaceRect, TexButton.Rename))
        {
            OpenReplaceMenu(rule, animalDef, replace);
        }

        GUI.color = color;

        return rect.width;
    }

    // The keep count field: a non-negative whole number.
    private static void DrawKeepCount(Rect rect, ConditionProtectRule rule)
    {
        TooltipHandler.TipRegion(rect, ASMKeys.KeepCountTip.Translate());

        var text = Widgets.TextField(rect, rule.keepCount.ToString());

        if (int.TryParse(text, out int count) && count >= 0 && count != rule.keepCount)
        {
            rule.SetKeepCount(count);
        }
    }

    // The same entries as the add menu. A chosen condition takes a copy of the rule with the rule's age group and sex;
    // the choice may bring several — the trait picker lets more than one be picked — and all that came so far take
    // the rule's place together. A composite takes the rule's place once its editor has given it a condition.
    private static void OpenReplaceMenu(ConditionSpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace)
    {
        var chosen = new List<SpecialListCondition>();
        var options = new List<FloatMenuOption>();
        AddConditionOptions(options, animalDef, condition =>
        {
            chosen.Add(condition);
            replace(rule.WithConditions(chosen));
        });
        options.Add(new FloatMenuOption(ASMKeys.CompositeAdd.Translate(), () => OpenCompositeEditor(animalDef, composite => replace(rule.WithConditions([composite])))));

        if (options.Count > 0)
        {
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
