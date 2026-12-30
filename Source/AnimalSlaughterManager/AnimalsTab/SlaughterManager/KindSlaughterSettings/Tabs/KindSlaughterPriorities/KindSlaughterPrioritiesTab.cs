using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

public class KindSlaughterPrioritiesTab(ThingDef animalDef, KindSettings settings) : BaseSettingsTab
{
    private const int ListsCountInRow = 2;

    // The kind's buckets — four, or two for a kind without a sex — and the rows their lists take; the general
    // priority list takes a row of its own below them.
    private IReadOnlyList<RuleBucket> Buckets => KindPrioritySettings.GetBuckets(animalDef);
    private float ListsRowsCount => Mathf.Ceil(Buckets.Count / (float)ListsCountInRow) + 1;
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

    private readonly ReorderableListState generalListState = new();
    private IReadOnlyList<GeneralPriorityEntry> displayOrder = [];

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
                var setting = settings.prioritySettings.Get(key);
                var listState = listsStates[i + column];

                DrawRuleSection(left, top, listWidth, listHeight, title, setting, ref listState, key);

                left += listWidth + gapBetweenLists;
            }
        }

        // The vertical dividers part the buckets' columns alone; the general priority list below them takes the whole width.
        var gridBottom = top + listHeight;

        for (var column = 1; column < ListsCountInRow; column++)
        {
            DrawVerticalDivider(x + column * (listWidth + gapBetweenLists) - UIConstants.GapX, verticalDividerTop, gridBottom - verticalDividerTop);
        }

        top = gridBottom + UIConstants.GapY;

        DrawDivider(x, top, width);

        top += UIConstants.GapY;

        DrawGeneralSection(x, top, width, contentHeight - (top - y));
    }

    private void DrawRuleSection(float x, float y, float listWidth, float listHeight, TaggedString title,
        List<BasePriorityRule> list, ref ReorderableListState listState, RuleBucket bucket)
    {
        var left = x;
        var top = y;

        top += DrawRuleSectionHeader(x, y, title, list, bucket);

        top += UIConstants.GapY;

        top += DrawButtons(left, top, list, bucket);

        top += UIConstants.GapY;

        // The list takes what the header and the buttons left of the section's height: given all of it, its scroll
        // view runs over the section below.
        DrawRuleList(left, top, listWidth, listHeight - (top - y), list, ref listState, bucket);
    }

    private float DrawRuleSectionHeader(float x, float y, TaggedString title, List<BasePriorityRule> rules, RuleBucket bucket)
    {
        var color = GUI.color;
        GUI.color = Color.white;

        (var titleWidth, var height) = DrawRuleSectionHeaderTitle(x, y, title);
        DrawRuleSectionHeaderButtons(x + titleWidth, y, height, rules, bucket);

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

    private void DrawRuleSectionHeaderButtons(float x, float y, float height, List<BasePriorityRule> list, RuleBucket bucket)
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
                settings.prioritySettings.Paste(bucket, clipboard!, animalDef);
            }
        }

        Text.Font = font;
        Text.Anchor = anchor;
    }

    private float DrawButtons(float x, float y, List<BasePriorityRule> list, RuleBucket bucket)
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
            settings.prioritySettings.OpenAddRuleMenu(bucket, animalDef);
        }

        var presetButtonText = ASMKeys.CondPresets.Translate();
        var presetButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(presetButtonText).x + UIConstants.ButtonPaddingX);
        var presetBtn = new Rect(left, y, presetButtonWidth, height);
        left += presetButtonWidth + UIConstants.GapX;

        if (Widgets.ButtonText(presetBtn, presetButtonText))
        {
            Find.WindowStack.Add(new Dialog_KindPrioritiesListPresetBrowser(animalDef, bucket, settings.prioritySettings));
        }

        var clearButtonText = ASMKeys.ClearList.Translate();
        var clearButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(clearButtonText).x + UIConstants.ButtonPaddingX);
        var clearBtn = new Rect(left, y, clearButtonWidth, height);

        GUI.enabled = list.Count > 0;

        if (Widgets.ButtonText(clearBtn, clearButtonText))
        {
            settings.prioritySettings.Clear(bucket);
        }

        GUI.enabled = true;

        GUI.color = color;
        Text.Font = font;
        Text.Anchor = anchor;

        return height;
    }

    // The general priority list: the title with its tip and the «Default order» button — on while the order is
    // set —, then the rows: one per rule of the kind's lists, dragged into the order the total limit goes by.
    private void DrawGeneralSection(float x, float y, float width, float height)
    {
        var general = settings.prioritySettings.general;

        // The rows follow the lists as they are by now — a header button above may have changed them.
        displayOrder = general.GetDisplayOrder(settings.prioritySettings, animalDef);

        var top = y;
        var color = GUI.color;
        GUI.color = Color.white;

        (var titleWidth, var headerHeight) = DrawRuleSectionHeaderTitle(x, y, ASMKeys.GeneralPriorityTitle.Translate());

        TooltipHandler.TipRegion(new Rect(x, y, titleWidth, headerHeight), ASMKeys.GeneralPriorityTip.Translate());

        DrawDefaultOrderButton(x + titleWidth + UIConstants.GapX, y, headerHeight, general);

        GUI.color = color;
        top += headerHeight + UIConstants.GapY;

        ReorderableList.Draw(x, top, width, height - (top - y), displayOrder.Count, generalListState,
            (from, to) => general.Move(from, to, settings.prioritySettings, animalDef),
            DrawGeneralRow);
    }

    // «Default order» drops the player's order; on only while there is one.
    private void DrawDefaultOrderButton(float x, float y, float headerHeight, GeneralPriorityList general)
    {
        var color = GUI.color;
        var font = Text.Font;
        var anchor = Text.Anchor;
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleLeft;

        var buttonText = ASMKeys.GeneralPriorityDefaultOrder.Translate();
        var buttonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(buttonText).x + UIConstants.ButtonPaddingX);
        var buttonRect = new Rect(x, y + (headerHeight - UIConstants.ButtonHeight) / 2f, buttonWidth, UIConstants.ButtonHeight);

        GUI.enabled = general.IsCustomized;

        if (Widgets.ButtonText(buttonRect, buttonText))
        {
            general.ResetOrder();
        }

        GUI.enabled = true;

        TooltipHandler.TipRegion(buttonRect, ASMKeys.GeneralPriorityDefaultOrderTip.Translate());

        GUI.color = color;
        Text.Font = font;
        Text.Anchor = anchor;
    }

    // A row of the general priority list: the grip, the rule's label in the rule's color, the bucket's title at the
    // right. Its tip names the bucket, then through a blank line what the rule tells of itself.
    private void DrawGeneralRow(Rect row, int index)
    {
        // A button of an earlier frame may have changed the lists: the row is gone with the order it was drawn for.
        if (index >= displayOrder.Count)
        {
            return;
        }

        var entry = displayOrder[index];
        var bucketTitle = KindPrioritySettings.GetTitle(animalDef, entry.bucket).Resolve();

        var left = row.x;
        left += ReorderableList.DrawGrip(left, row.y, row.height);
        left += UIConstants.GapX;

        var color = GUI.color;
        var font = Text.Font;
        var anchor = Text.Anchor;
        var wrap = Text.WordWrap;
        Text.Font = GameFont.Small;
        Text.WordWrap = false;
        GUI.color = Color.white;

        Text.Anchor = TextAnchor.MiddleRight;
        var titleWidth = Text.CalcSize(bucketTitle).x;
        var titleRect = new Rect(row.xMax - ReorderableList.RowPaddingX - titleWidth, row.y, titleWidth, row.height);
        Widgets.Label(titleRect, bucketTitle);

        Text.Anchor = TextAnchor.MiddleLeft;
        var labelRect = new Rect(left, row.y, titleRect.x - UIConstants.GapX - left, row.height);
        // The label alone takes the rule's color, as in the row of its own list.
        GUI.color = entry.rule.LabelColor;
        Widgets.Label(labelRect, entry.rule.Label);
        GUI.color = color;

        Text.Font = font;
        Text.Anchor = anchor;
        Text.WordWrap = wrap;

        TooltipHandler.TipRegion(row, GetGeneralRowTip(entry.rule, bucketTitle));
    }

    /// <summary>The general row's tip: the bucket it stands for, then through a blank line what the rule tells of
    /// itself (<see cref="BasePriorityRule.GetInfoTip"/>); the bucket alone when the rule has nothing to tell.</summary>
    private static string GetGeneralRowTip(BasePriorityRule rule, string bucketTitle)
    {
        string tip = string.Format(ASMKeys.GeneralPriorityRowTip.Translate(), bucketTitle);
        // The line breaks of the rule's own text are the game's, as in the row of its list (GetLabelTip).
        string? info = rule.GetInfoTip();

        return info is not { Length: > 0 } ? tip : tip + "\n\n" + info.Replace("\r\n", "\n");
    }

    // The problems are taken here, not higher up: by now a header button of the same section (paste, clear) may
    // have changed the list, and the cached problems follow the change at once.
    private void DrawRuleList(float x, float y, float listWidth, float listHeight,
        List<BasePriorityRule> list, ref ReorderableListState listState, RuleBucket bucket)
    {
        var validation = settings.prioritySettings.Validate(bucket, animalDef);

        ReorderableList.Draw(x, y, listWidth, listHeight, list.Count, listState,
            (from, to) => settings.prioritySettings.Move(bucket, from, to),
            (row, i) => DrawRuleRow(row, list, i, validation, bucket));
    }

    private void DrawRuleRow(Rect row, List<BasePriorityRule> list, int index, List<List<string>> validation, RuleBucket bucket)
    {
        // A button of an earlier row may have removed this one: the row is gone with the list it was drawn for.
        if (index >= list.Count)
        {
            return;
        }

        var rule = list[index];
        var rowValidation = index < validation.Count ? validation[index] : null;
        var problems = GetRowTip(rowValidation);

        // One icon for the validation problems and the kind's notice: its tip is the problems, then the notice.
        var warnTip = GetIconTip(rowValidation, rule.GetKindWarning(animalDef));

        // Right-side icon group: copy and remove, with the warning to their left when there is one — the place the
        // special rules give a notice; the label — the variant toggle — takes what is left of the row.
        var copyRect = new Rect(
            row.xMax - UIConstants.IconSize - UIConstants.GapX - UIConstants.IconSize,
            row.y + (row.height - UIConstants.IconSize) / 2f,
            UIConstants.IconSize,
            UIConstants.IconSize);
        // A row with problems always has the warning (GetIconTip): the row's tip is cut by its square without a check.
        var warnRect = new Rect(copyRect.x - UIConstants.IconSize, copyRect.y, UIConstants.IconSize, UIConstants.IconSize);
        var groupLeft = warnTip != null ? warnRect.x : copyRect.x;

        if (problems != null)
        {
            var prevColor = GUI.color;
            GUI.color = UIConstants.ValidationProblemTint;
            GUI.DrawTexture(row, BaseContent.WhiteTex);
            GUI.color = prevColor;

            // One message about the problems wherever the mouse is: under the icon the tip is the icon's own.
            var (beforeIcon, afterIcon) = GetRowTipAreas(row, warnRect);
            TooltipHandler.TipRegion(beforeIcon, problems);
            TooltipHandler.TipRegion(afterIcon, problems);
        }

        var left = row.x;
        var top = row.y;

        left += ReorderableList.DrawGrip(left, top, row.height);
        left += UIConstants.GapX;

        var labelWidth = groupLeft - UIConstants.GapX - left;

        // The rule's own field — the threshold of a genetic trait rule — stands left of the icons; the label takes what is left.
        var fieldWidth = rule.GetRowFieldWidth();

        if (fieldWidth > 0f)
        {
            var fieldRect = new Rect(groupLeft - UIConstants.GapX - fieldWidth, top + (row.height - UIConstants.ButtonHeight) / 2f, fieldWidth, UIConstants.ButtonHeight);
            rule.DrawRowField(fieldRect);
            labelWidth = fieldRect.x - UIConstants.GapX - left;
        }

        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = Color.white;

        var buttonHeight = UIConstants.ButtonHeight;
        top = row.y + (row.height - buttonHeight) / 2f;
        var labelButtonRect = new Rect(left, top, labelWidth, buttonHeight);

        Widgets.DrawHighlightIfMouseover(labelButtonRect);

        if (Widgets.ButtonInvisible(labelButtonRect))
        {
            settings.prioritySettings.ChangeVariant(bucket, index);
        }

        var wrap = Text.WordWrap;
        Text.WordWrap = false;

        var labelRect = new Rect(
            labelButtonRect.x + ReorderableList.RowPaddingX,
            labelButtonRect.y,
            labelButtonRect.width - ReorderableList.RowPaddingX,
            labelButtonRect.height);
        // The label alone takes the rule's color — a trait's is green or red; the icons and the highlights are drawn
        // as in every row.
        GUI.color = rule.LabelColor;
        Widgets.Label(labelRect, rule.Label);
        GUI.color = Color.white;

        Text.WordWrap = wrap;

        Text.Anchor = TextAnchor.UpperLeft;

        TooltipHandler.TipRegion(labelButtonRect, GetLabelTip(rule));

        TooltipHandler.TipRegion(copyRect, ASMKeys.Copy.Translate());

        if (Widgets.ButtonImage(copyRect, TexButton.Copy))
        {
            settings.prioritySettings.CopyAt(bucket, index);
        }

        if (warnTip != null)
        {
            GUI.DrawTexture(warnRect, UIIcons.Warning);

            TooltipHandler.TipRegion(warnRect, warnTip);
        }

        top = row.y + (row.height - UIConstants.IconSize) / 2f;
        left = row.xMax - UIConstants.IconSize;
        var removeButtonRect = new Rect(left, top, UIConstants.IconSize, UIConstants.IconSize);

        if (ReorderableList.RemoveButton(removeButtonRect, ASMKeys.RemoveTrait))
        {
            settings.prioritySettings.RemoveAt(bucket, index);
        }
    }

    private static void OpenKindPresetsWindow(ISettingsProvider comp, ThingDef animalDef, KindSettings _)
    {
        Find.WindowStack.Add(new Dialog_KindSettingsPresetBrowser(animalDef, comp.GetKindSettings(animalDef)));
    }

    private static void ResetTabSettings(ISettingsProvider comp, ThingDef animalDef, KindSettings settings)
    {
        ResetConfirmationHelper.Ask(settings.IsPrioritiesCustomized(animalDef, comp.GlobalSettings), ASMKeys.ConfirmResetPriorities.Translate(animalDef.LabelCap), () =>
        {
            settings.preferenceSettings.Reset(comp.GlobalSettings.preferenceSettings);
            settings.prioritySettings.Reset();
        });
    }

    private static void ResetAllSettings(ISettingsProvider comp, ThingDef animalDef, KindSettings settings)
    {
        ResetConfirmationHelper.Ask(settings.HasSomethingToReset(animalDef, comp.GlobalSettings), ASMKeys.ConfirmResetKind.Translate(animalDef.LabelCap), () => settings.Reset(comp.GlobalSettings));
    }

    /// <summary>The row's tip: the problems, one per line; null without them — the row has no tip then.</summary>
    private static string? GetRowTip(IReadOnlyList<string>? problems) =>
        problems is { Count: > 0 } ? string.Join("\n", problems) : null;

    /// <summary>
    /// The label's tip: the line about the click, then through a blank line what the rule tells about itself
    /// (<see cref="BasePriorityRule.GetInfoTip"/>); the line alone when the rule has nothing to tell. The line
    /// breaks of the whole tip are the game's own, as of the row's other tips.
    /// </summary>
    private static string GetLabelTip(BasePriorityRule rule)
    {
        var click = ASMKeys.CondToggleTip.Translate().Resolve();
        var info = rule.GetInfoTip()?.Replace("\r\n", "\n");

        return info is { Length: > 0 } ? click + "\n\n" + info : click;
    }

    /// <summary>
    /// The warning icon's tip: the problems, a blank line, then the rule's notice about the kind — what there is
    /// of them; null when there is neither, as the row has no icon then. A row with problems always has the icon:
    /// the tip is not null whatever the notice.
    /// </summary>
    private static string? GetIconTip(IReadOnlyList<string>? problems, string? kindNotice)
    {
        var tip = GetRowTip(problems);

        if (kindNotice == null)
        {
            return tip;
        }

        return tip == null ? kindNotice : tip + "\n\n" + kindNotice;
    }

    /// <summary>
    /// The parts of the row that carry the row's tip: the row without the icon's square — under the icon the tip
    /// is the icon's own, so the problems are not shown twice. The square is the row's warning icon, which a row
    /// with problems always has (GetIconTip).
    /// </summary>
    private static (Rect BeforeIcon, Rect AfterIcon) GetRowTipAreas(Rect row, Rect icon) =>
        (
            new Rect(row.x, row.y, icon.x - row.x, row.height),
            new Rect(icon.xMax, row.y, row.xMax - icon.xMax, row.height));

}
