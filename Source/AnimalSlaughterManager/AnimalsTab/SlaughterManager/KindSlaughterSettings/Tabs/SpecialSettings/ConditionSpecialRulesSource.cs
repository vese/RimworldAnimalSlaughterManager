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
/// drawing for every condition: the condition's label — in the color the condition gives it (LabelColor), with its
/// tip — the line about the click, where the condition has a variant (SpecialListCondition.HasVariant), and what the
/// condition tells about itself; the condition's own field, when it asks
/// for one (SpecialListCondition.GetRowFieldWidth); the button replacing it and the rule's scope.
/// </summary>
public sealed class ConditionSpecialRulesSource : ISpecialRulesSource
{
    // The scope controls at the right end of a row, each a button wide with a gap after it: age and sex — and the
    // keep count before them in the protection list. A kind without sexes has the age button alone.
    private const float KeepWidth = UIConstants.ButtonMinWidth + UIConstants.GapX;
    private const float AgeWidth = UIConstants.ButtonMinWidth + UIConstants.GapX;
    private const float ScopeWidth = (UIConstants.ButtonMinWidth + UIConstants.GapX) * 2;

    // The replace button at the right end of the condition, with the notice icon to its left when there is one.
    private const float ReplaceWidth = UIConstants.IconSize;
    private const float NoticeWidth = UIConstants.IconSize + UIConstants.GapX;

    public bool Available => true;

    // Never asked for: a notice is shown for a source that is not available.
    public TaggedString MissingModNotice => default;

    // Whether the kind's rows have the sex control at all: a kind without sexes has none — its animals have no sex
    // for a rule to be about — so its lists have no sex column, in the titles or in the rows.
    internal static bool HasSexControl(ThingDef? kind) => !KindSexHelper.IsSexless(kind);

    // The width of the scope controls of a row: a kind without the sex control has the age button alone in theirs.
    internal static float ScopeControlsWidth(bool protect, ThingDef? kind) => (protect ? KeepWidth : 0f) + (HasSexControl(kind) ? ScopeWidth : AgeWidth);

    // The column titles over the rows' controls, laid out as the rows lay them out for the kind.
    public float DrawHeader(SpecialListKind list, ThingDef animalDef, float x, float y, float width)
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
        var controlsWidth = ScopeControlsWidth(list == SpecialListKind.Protect, animalDef);
        var conditionWidth = x + width - ReorderableList.RowButtonsWidth - controlsWidth - left;
        Widgets.Label(new Rect(left, y, conditionWidth, labelHeight), ASMKeys.Condition.Translate());
        left += conditionWidth;

        if (list == SpecialListKind.Protect)
        {
            Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.Keep.Translate());
            left += KeepWidth;
        }

        Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.AgeScope.Translate());

        if (HasSexControl(animalDef))
        {
            left += UIConstants.ButtonMinWidth + UIConstants.GapX;
            Widgets.Label(new Rect(left, y, UIConstants.ButtonMinWidth, labelHeight), ASMKeys.GenderScope.Translate());
        }

        Text.WordWrap = wrap;
        Text.Anchor = anchor;
        Text.Font = font;
        GUI.color = color;

        return labelHeight;
    }

    public void AddRuleOptions(List<FloatMenuOption> options, SpecialListKind list, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> add) =>
        AddConditionOptions(options, list, animalDef, condition => add([ConditionSpecialRule.For(list, condition)]));

    public bool DrawRowContent(Rect content, ISpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace)
    {
        if (rule is not ConditionSpecialRule conditionRule)
        {
            return false;
        }

        DrawRow(content, conditionRule, animalDef, replace);

        return true;
    }

    private void DrawRow(Rect content, ConditionSpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace)
    {
        var anchor = Text.Anchor;
        var top = content.y + (content.height - UIConstants.ButtonHeight) / 2f;
        var left = content.x;
        var controlsWidth = ScopeControlsWidth(rule is ConditionProtectRule, animalDef);

        left += DrawCondition(new Rect(left, top, content.xMax - controlsWidth - left, UIConstants.ButtonHeight), rule, animalDef, replace);

        Text.Anchor = TextAnchor.UpperLeft;

        if (rule is ConditionProtectRule protect)
        {
            DrawKeepCount(new Rect(left, top, UIConstants.ButtonMinWidth, UIConstants.ButtonHeight), protect);
            left += KeepWidth;
        }

        left += Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.ageScope, rule.AgeScopes, val => val.Translate(), rule.SetAgeScope, rule.ScopeTip) + UIConstants.GapX;

        // The sex button only where the kind has a sex to choose: a kind without sexes takes Any alone (FitScope).
        if (HasSexControl(animalDef))
        {
            Dropdown.DrawEnum(left, top, UIConstants.ButtonMinWidth, rule.genderScope, rule.GenderScopes, val => val.Translate(), rule.SetGenderScope, rule.ScopeTip);
        }

        Text.Anchor = anchor;
    }

    // Every registered condition source's entries; each brings its condition through addCondition. The sources marked
    // IProtectOnlyConditionSource bring theirs to the protection list alone: the force-cull list does not ask them.
    private static void AddConditionOptions(List<FloatMenuOption> options, SpecialListKind list, ThingDef animalDef, Action<SpecialListCondition> addCondition)
    {
        foreach (var source in ServiceRegistry.GetServices<IConditionOptionsSource>())
        {
            // The protection list alone takes the sources marked so (IProtectOnlyConditionSource).
            if (list != SpecialListKind.Protect && source is IProtectOnlyConditionSource)
            {
                continue;
            }

            source.AddConditionOptions(options, animalDef, addCondition);
        }
    }

    // The condition of a rule's row: the label button, the notice icon when the condition cannot work for the kind
    // or every animal of the kind meets it (the text says which), and the button replacing the condition.
    // A click on the label switches the condition's variant where it has one.
    // Returns the width drawn.
    private float DrawCondition(Rect rect, ConditionSpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace)
    {
        var notice = rule.GetKindWarning(animalDef);
        var left = rect.xMax - ReplaceWidth;

        if (notice != null)
        {
            left -= NoticeWidth;
        }

        // The condition's own field — the threshold of a genetic trait condition — stands right of its label: the label
        // gives up its width and a gap.
        var fieldWidth = rule.GetRowFieldWidth();

        if (fieldWidth > 0f)
        {
            left -= fieldWidth + UIConstants.GapX;
        }

        var iconTop = rect.y + (rect.height - UIConstants.IconSize) / 2f;
        var button = new Rect(rect.x, rect.y, left - rect.x, rect.height);

        Widgets.DrawHighlightIfMouseover(button);

        // A condition without a variant (SpecialListCondition.HasVariant) takes no click: there is nothing to switch.
        if (Widgets.ButtonInvisible(button) && rule.condition is { HasNullDef: false } condition && condition.HasVariant)
        {
            condition.ChangeVariant();
            // A variant may take another age group or sex than the one before it: the rule follows its condition.
            rule.FitScope(animalDef);
        }

        var color = GUI.color;
        var wrap = Text.WordWrap;
        // The label alone takes the condition's color — a trait's is green or red; the notice icon and the replace
        // button after it are drawn as in every row.
        GUI.color = rule.LabelColor;
        Text.WordWrap = false;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(button.x + ReorderableList.RowPaddingX, button.y, button.width - ReorderableList.RowPaddingX, button.height), rule.Label);
        GUI.color = Color.white;
        Text.WordWrap = wrap;
        Text.Anchor = TextAnchor.UpperLeft;

        // A condition without a variant and nothing to tell has no tip at all.
        if (GetConditionTip(rule) is { Length: > 0 } tip)
        {
            TooltipHandler.TipRegion(button, tip);
        }

        // The field the condition asked for, as high as the label's button; without one the notice stands where the label ends.
        var fieldEnd = button.xMax;

        if (fieldWidth > 0f)
        {
            var fieldRect = new Rect(button.xMax + UIConstants.GapX, rect.y, fieldWidth, rect.height);
            rule.DrawRowField(fieldRect);
            fieldEnd = fieldRect.xMax;
        }

        if (notice != null)
        {
            var noticeRect = new Rect(fieldEnd + UIConstants.GapX, iconTop, UIConstants.IconSize, UIConstants.IconSize);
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

    // The condition label's tip: the line about the click, then through a blank line what the condition tells about
    // itself (SpecialListCondition.GetInfoTip); the line alone when the condition has nothing to tell.
    // A condition without a variant (SpecialListCondition.HasVariant) has no line about the click: what it tells about
    // itself alone, or nothing at all.
    // The line breaks of the whole tip are the game's own, as of the row's other tips.
    private static string? GetConditionTip(ConditionSpecialRule rule)
    {
        var info = rule.condition?.GetInfoTip()?.Replace("\r\n", "\n");

        // A condition without a variant has no line about the click: what it tells about itself alone, or nothing.
        if (rule.condition is { HasVariant: false })
        {
            return info;
        }

        var click = ASMKeys.CondToggleTip.Translate().Resolve();

        return info is { Length: > 0 } ? click + "\n\n" + info : click;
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

    // The same entries as the add menu of the rule's own list — the protection list alone takes the sources marked
    // IProtectOnlyConditionSource. A chosen condition takes a copy of the rule with the rule's age group and sex;
    // the choice may bring several — the trait picker lets more than one be picked — and all that came so far take
    // the rule's place together.
    private static void OpenReplaceMenu(ConditionSpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace)
    {
        var chosen = new List<SpecialListCondition>();
        var options = new List<FloatMenuOption>();
        AddConditionOptions(options, rule is ConditionProtectRule ? SpecialListKind.Protect : SpecialListKind.ForceCull, animalDef, condition =>
        {
            chosen.Add(condition);
            replace(rule.WithConditions(chosen, animalDef));
        });

        if (options.Count > 0)
        {
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
