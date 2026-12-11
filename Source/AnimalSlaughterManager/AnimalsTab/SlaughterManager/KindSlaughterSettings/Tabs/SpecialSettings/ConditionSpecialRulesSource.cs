using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The mod's own contribution to the special-rules lists: the rules that test a condition of the priority lists
/// (ConditionSpecialRule). Their add entries are the priority lists' own — every registered IRuleOptionsSource —
/// and their rows are one drawing for every condition: the condition's label, the button replacing it and the
/// rule's scope.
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

    public void AddRuleOptions(List<FloatMenuOption> options, SpecialListKind list, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> add) =>
        AddConditionOptions(options, animalDef, condition => add([CreateRule(list, condition)]));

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

    /// <summary>A new rule of the list for the condition, with the widest age group and sex the condition takes.</summary>
    public static ConditionSpecialRule CreateRule(SpecialListKind list, RuleCondition condition)
    {
        ConditionSpecialRule rule = list == SpecialListKind.Protect
            ? new ConditionProtectRule { condition = condition }
            : new ConditionCullRule { condition = condition };

        rule.FitScope();

        return rule;
    }

    // The priority lists' add entries; each rule becomes a condition (RuleCondition) and comes through addCondition.
    private static void AddConditionOptions(List<FloatMenuOption> options, ThingDef animalDef, Action<RuleCondition> addCondition)
    {
        // The bucket flags open a source's widest menu: a special rule's scope is its own, not a bucket's.
        foreach (var source in ServiceRegistry.GetServices<IRuleOptionsSource>())
        {
            source.AddRuleOptions(options, male: false, adult: true, animalDef, rule => addCondition(new RuleCondition(rule)));
        }
    }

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

        left += Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.ageScope, rule.AgeScopes, val => val.Translate(), rule.SetAgeScope) + UIConstants.GapX;
        Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.genderScope, rule.GenderScopes, val => val.Translate(), rule.SetGenderScope);

        Text.Anchor = anchor;
    }

    // The condition as a label button — a click switches the condition's variant — the notice icon when the
    // condition cannot work for the kind, and the button replacing the condition. Returns the width drawn.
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

        Widgets.DrawHighlightIfMouseover(button);

        if (Widgets.ButtonInvisible(button) && rule.condition is { HasNullDef: false } condition)
        {
            condition.ChangeVariant();
        }

        var color = GUI.color;
        var wrap = Text.WordWrap;
        GUI.color = Color.white;
        Text.WordWrap = false;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(button.x + ReorderableList.RowPaddingX, button.y, button.width - ReorderableList.RowPaddingX, button.height), rule.Label);
        Text.WordWrap = wrap;
        Text.Anchor = TextAnchor.UpperLeft;

        TooltipHandler.TipRegion(button, ASMKeys.CondToggleTip.Translate());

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
    // the rule's place together.
    private static void OpenReplaceMenu(ConditionSpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace)
    {
        var chosen = new List<RuleCondition>();
        var options = new List<FloatMenuOption>();
        AddConditionOptions(options, animalDef, condition =>
        {
            chosen.Add(condition);
            replace(rule.WithConditions(chosen));
        });

        if (options.Count > 0)
        {
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
