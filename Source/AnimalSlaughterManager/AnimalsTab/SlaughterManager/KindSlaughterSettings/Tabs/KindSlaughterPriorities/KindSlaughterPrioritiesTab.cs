using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

public class KindSlaughterPrioritiesTab(ThingDef animalDef, KindSettings settings) : BaseSettingsTab
{
    private const int ListsCountInRow = 2;

    // The kind's buckets — four, or two for a kind without a sex — and the rows their lists take.
    private IReadOnlyList<(bool Male, bool Adult)> Buckets => KindPrioritySettings.GetBuckets(animalDef);
    private float ListsRowsCount => Mathf.Ceil(Buckets.Count / (float)ListsCountInRow);
    private float ListsRowsGapYSum => (ListsRowsCount - 1) * 2 * UIConstants.GapY;

    private static List<BasePriorityRule>? clipboard;

    public override TaggedString Name => ASMKeys.TabPriorities.Translate();

    protected override List<(string Text, Action<ISettingsProvider, ThingDef, KindSettings> Action)> HeaderButtons { get; } =
    [
        (ASMKeys.KindPresets, OpenKindPresetsWindow),
        (ASMKeys.ResetPriorities, ResetTabSettings),
        (ASMKeys.ResetKind, ResetAllSettings),
    ];

    private bool HasClipboard => clipboard != null && clipboard.Count > 0;

    private readonly PreferenceSettingsEditor preferenceSettingsPanel = new(settings.preferenceSettings, settings.preferenceSettings.Set, ASMKeys.PriorityHelp, animalDef);

    private readonly List<ReorderableListState> listsStates = [.. KindPrioritySettings.GetBuckets(animalDef).Select(x => new ReorderableListState())];

    protected override void DrawTabContent(float x, float y, float width, float contentHeight, KindSettings _settings, ISettingsProvider _comp, ThingDef _animalDef)
    {
        var top = preferenceSettingsPanel.Draw(x, y, width);

        top += UIConstants.GapY;

        top = DrawDoubleDivider(x, top, width);

        top += UIConstants.GapY;

        var rulesSectionsHeight = contentHeight - (top - y);

        DrawRuleSections(x, top, width, rulesSectionsHeight);
    }

    private void DrawRuleSections(float x, float y, float width, float contentHeight)
    {
        var top = y;
        var gapBetweenLists = 2 * UIConstants.GapX;
        var listWidth = (width - (ListsCountInRow - 1) * gapBetweenLists) / ListsCountInRow;
        var listHeight = MathF.Max(UIConstants.ListMinHeight, (contentHeight - ListsRowsGapYSum) / ListsRowsCount);
        var verticalDividerTop = top;

        for (var i = 0; i < Buckets.Count; i += ListsCountInRow)
        {
            if (i > 0)
            {
                top += listHeight + UIConstants.GapY;

                DrawDivider(x, top, width);

                top += UIConstants.GapY;
            }

            var left = x;

            for (var column = 0; column < ListsCountInRow && i + column < Buckets.Count; column++)
            {
                var key = Buckets[i + column];
                var title = KindPrioritySettings.GetTitle(animalDef, key);
                var setting = settings.prioritySettings.Get(key.Male, key.Adult);
                var listState = listsStates[i + column];

                DrawRuleSection(left, top, listWidth, listHeight, title, setting, ref listState, key.Male, key.Adult);

                left += listWidth + gapBetweenLists;
            }
        }

        for (var column = 1; column < ListsCountInRow; column++)
        {
            DrawVerticalDivider(x + column * (listWidth + gapBetweenLists) - UIConstants.GapX, verticalDividerTop, contentHeight);
        }
    }

    private void DrawRuleSection(float x, float y, float listWidth, float listHeight, TaggedString title,
        List<BasePriorityRule> list, ref ReorderableListState listState, bool male, bool adult)
    {
        var left = x;
        var top = y;

        top += DrawRuleSectionHeader(x, y, title, list, male, adult);

        top += UIConstants.GapY;

        top += DrawButtons(left, top, list, male, adult);

        top += UIConstants.GapY;

        // The list takes what the header and the buttons left of the section's height: given all of it, its scroll
        // view runs over the section below.
        DrawRuleList(left, top, listWidth, listHeight - (top - y), list, ref listState, male, adult);
    }

    private float DrawRuleSectionHeader(float x, float y, TaggedString title, List<BasePriorityRule> rules, bool male, bool adult)
    {
        var color = GUI.color;
        GUI.color = Color.white;

        (var titleWidth, var height) = DrawRuleSectionHeaderTitle(x, y, title);
        DrawRuleSectionHeaderButtons(x + titleWidth, y, height, rules, male, adult);

        GUI.color = color;

        return height;
    }

    private (float width, float height) DrawRuleSectionHeaderTitle(float x, float y, TaggedString title)
    {
        var font = Text.Font;
        var anchor = Text.Anchor;
        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.UpperLeft;

        var rectWidth = Text.CalcSize(title).x + UIConstants.GapX;
        var rectHeight = Text.LineHeight + UIConstants.TextPaddingY;

        Widgets.Label(new Rect(x, y, rectWidth, rectHeight), title);

        Text.Font = font;
        Text.Anchor = anchor;

        return (rectWidth, rectHeight);
    }

    private void DrawRuleSectionHeaderButtons(float x, float y, float height, List<BasePriorityRule> list, bool male, bool adult)
    {
        var font = Text.Font;
        var anchor = Text.Anchor;
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;

        var left = x;
        var copyButtonRect = new Rect(left, y, height, height);

        if (Widgets.ButtonImage(copyButtonRect, TexButton.Copy, tooltip: ASMKeys.CopyConditions.Translate()))
        {
            clipboard = [.. list.Select(c => c.Clone())];
        }

        left += height + UIConstants.GapX;

        if (HasClipboard)
        {
            var pasteButtonRect = new Rect(left, y, height, height);

            if (Widgets.ButtonImage(pasteButtonRect, TexButton.Paste, tooltip: ASMKeys.PasteConditions.Translate()))
            {
                settings.prioritySettings.ReplaceAll(male, adult, [.. clipboard!.Select(c => c.Clone())]);
            }
        }

        Text.Font = font;
        Text.Anchor = anchor;
    }

    private float DrawButtons(float x, float y, List<BasePriorityRule> list, bool male, bool adult)
    {
        var color = GUI.color;
        var font = Text.Font;
        var anchor = Text.Anchor;
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleLeft;

        var left = x;
        var height = UIConstants.ButtonHeight;

        var addButtonText = ASMKeys.AddCondition.Translate();
        var addButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(addButtonText).x + UIConstants.ButtonPaddingX);
        var addBtn = new Rect(left, y, addButtonWidth, height);
        left += addButtonWidth + UIConstants.GapX;

        if (Widgets.ButtonText(addBtn, addButtonText))
        {
            settings.prioritySettings.OpenAddRuleMenu(male, adult, animalDef);
        }

        var presetButtonText = ASMKeys.CondPresets.Translate();
        var presetButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(presetButtonText).x + UIConstants.ButtonPaddingX);
        var presetBtn = new Rect(left, y, presetButtonWidth, height);
        left += presetButtonWidth + UIConstants.GapX;

        if (Widgets.ButtonText(presetBtn, presetButtonText))
        {
            Find.WindowStack.Add(new Dialog_KindPrioritiesListPresetBrowser(animalDef, male, adult, settings.prioritySettings));
        }

        var clearButtonText = ASMKeys.ClearList.Translate();
        var clearButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(clearButtonText).x + UIConstants.ButtonPaddingX);
        var clearBtn = new Rect(left, y, clearButtonWidth, height);

        GUI.enabled = list.Count > 0;

        if (Widgets.ButtonText(clearBtn, clearButtonText))
        {
            settings.prioritySettings.Clear(male, adult);
        }

        GUI.enabled = true;

        GUI.color = color;
        Text.Font = font;
        Text.Anchor = anchor;

        return height;
    }

    // The problems are taken here, not higher up: by now a header button of the same section (paste, clear) may
    // have changed the list, and the cached problems follow the change at once.
    private void DrawRuleList(float x, float y, float listWidth, float listHeight,
        List<BasePriorityRule> list, ref ReorderableListState listState, bool male, bool adult)
    {
        var validation = settings.prioritySettings.Validate(male, adult);

        ReorderableList.Draw(x, y, listWidth, listHeight, list.Count, listState,
            (from, to) => settings.prioritySettings.Move(male, adult, from, to),
            (row, i) => DrawRuleRow(row, list, i, validation, male, adult));
    }

    private void DrawRuleRow(Rect row, List<BasePriorityRule> list, int index, List<List<string>> validation, bool male, bool adult)
    {
        // A button of an earlier row may have removed this one: the row is gone with the list it was drawn for.
        if (index >= list.Count)
        {
            return;
        }

        var rowValidation = index < validation.Count ? validation[index] : null;

        if (rowValidation is not null && rowValidation.Count > 0)
        {
            var prevColor = GUI.color;
            GUI.color = UIConstants.ValidationProblemTint;
            GUI.DrawTexture(row, BaseContent.WhiteTex);
            GUI.color = prevColor;
            TooltipHandler.TipRegion(row, string.Join("\n", rowValidation));
        }

        var left = row.x;
        var top = row.y;

        left += ReorderableList.DrawGrip(left, top, row.height);
        left += UIConstants.GapX;

        var rule = list[index];

        // One icon for the validation problems and the kind's notice: the problems first, when there are any.
        string? warnTip = rowValidation is not null && rowValidation.Count > 0
            ? ASMKeys.CondProblemTip.Translate(rule.Label).Resolve()
            : null;
        var kindWarning = rule.GetKindWarning(animalDef);

        if (kindWarning != null)
        {
            warnTip = warnTip == null ? kindWarning : warnTip + "\n\n" + kindWarning;
        }

        // Right-side icon group: copy and remove, with the warning to their left when there is one — the place the
        // special rules give a notice; the label — the variant toggle — takes what is left of the row.
        var copyRect = new Rect(
            row.xMax - UIConstants.IconSize - UIConstants.GapX - UIConstants.IconSize,
            row.y + (row.height - UIConstants.IconSize) / 2f,
            UIConstants.IconSize,
            UIConstants.IconSize);
        var groupLeft = copyRect.x;

        if (warnTip != null)
        {
            groupLeft -= UIConstants.IconSize;
        }

        var labelWidth = groupLeft - UIConstants.GapX - left;

        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = Color.white;

        var buttonHeight = UIConstants.ButtonHeight;
        top = row.y + (row.height - buttonHeight) / 2f;
        var labelButtonRect = new Rect(left, top, labelWidth, buttonHeight);

        Widgets.DrawHighlightIfMouseover(labelButtonRect);

        if (Widgets.ButtonInvisible(labelButtonRect))
        {
            // A composite has no variant to switch: its label opens the editor of its conditions instead.
            if (rule is CompositePriorityRule composite)
            {
                Find.WindowStack.Add(new Dialog_CompositeCondition(composite, animalDef));
            }
            else
            {
                settings.prioritySettings.ChangeVariant(male, adult, index);
            }
        }

        var wrap = Text.WordWrap;
        Text.WordWrap = false;

        var labelRect = new Rect(
            labelButtonRect.x + ReorderableList.RowPaddingX,
            labelButtonRect.y,
            labelButtonRect.width - ReorderableList.RowPaddingX,
            labelButtonRect.height);
        Widgets.Label(labelRect, rule.Label);

        Text.WordWrap = wrap;

        Text.Anchor = TextAnchor.UpperLeft;

        TooltipHandler.TipRegion(labelButtonRect, rule is CompositePriorityRule
            ? ASMKeys.CompositeEditTip.Translate(rule.Label)
            : ASMKeys.CondToggleTip.Translate());

        TooltipHandler.TipRegion(copyRect, ASMKeys.Copy.Translate());

        if (Widgets.ButtonImage(copyRect, TexButton.Copy))
        {
            settings.prioritySettings.CopyAt(male, adult, index);
        }

        if (warnTip != null)
        {
            var warnRect = new Rect(copyRect.x - UIConstants.IconSize, copyRect.y, UIConstants.IconSize, UIConstants.IconSize);

            GUI.DrawTexture(warnRect, UIIcons.Warning);

            TooltipHandler.TipRegion(warnRect, warnTip);
        }

        top = row.y + (row.height - UIConstants.IconSize) / 2f;
        left = row.xMax - UIConstants.IconSize;
        var removeButtonRect = new Rect(left, top, UIConstants.IconSize, UIConstants.IconSize);

        if (ReorderableList.RemoveButton(removeButtonRect, ASMKeys.RemoveTrait))
        {
            settings.prioritySettings.RemoveAt(male, adult, index);
        }
    }

    private static void OpenKindPresetsWindow(ISettingsProvider comp, ThingDef animalDef, KindSettings _)
    {
        Find.WindowStack.Add(new Dialog_KindSettingsPresetBrowser(animalDef, comp.GetKindSettings(animalDef)));
    }

    private static void ResetTabSettings(ISettingsProvider comp, ThingDef animalDef, KindSettings settings)
    {
        settings.preferenceSettings.Reset(comp.GlobalSettings.preferenceSettings);
        settings.prioritySettings.Reset();
    }

    private static void ResetAllSettings(ISettingsProvider comp, ThingDef animalDef, KindSettings settings)
    {
        settings.Reset(comp.GlobalSettings);
    }

}
