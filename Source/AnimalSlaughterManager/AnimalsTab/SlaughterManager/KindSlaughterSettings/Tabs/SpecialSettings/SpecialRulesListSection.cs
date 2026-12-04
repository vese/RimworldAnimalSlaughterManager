using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// One special-rules list of the kind — protection or force-cull — in the "Special rules" tab: the title, the buttons
/// (add from the integrations' entries, presets, clear), the help, the column titles and the rows. The rows' content
/// and the add entries are the integrations' (ISpecialRulesSource), which get the kind the list belongs to; the list
/// is the mod's.
/// </summary>
public sealed class SpecialRulesListSection<T>(SpecialRulesSet<T> rules, ThingDef animalDef) where T : class, ISpecialRule
{
    // The copy and remove buttons at the right of every row.
    private const float RowButtonsWidth = UIConstants.IconSize + UIConstants.GapX + UIConstants.IconSize;

    private readonly List<ISpecialRulesSource> sources = [.. ServiceRegistry.GetServices<ISpecialRulesSource>().Where(source => source.Available)];
    private readonly ReorderableListState listState = new();

    private string TitleKey => rules.List == SpecialListKind.Protect ? ASMKeys.KeepTraits : ASMKeys.ForceCullTraits;

    private string HelpKey => rules.List == SpecialListKind.Protect ? ASMKeys.KeepTraitsHelp : ASMKeys.ForceCullTraitsHelp;

    private string PresetsTitleKey => rules.List == SpecialListKind.Protect ? ASMKeys.PresetTitleKeep : ASMKeys.PresetTitleForceCull;

    // The rows are one height, a button high with the list's padding above and below: the sources' controls are
    // buttons and fields, and at the text-line height they ran into the next row.
    private static float RowHeight => UIConstants.ButtonHeight + UIConstants.TextPaddingY * 2f;

    public float Draw(float x, float y, float width, float height)
    {
        var top = y;

        top += DrawTitle(x, top, width);
        top += UIConstants.GapY;
        top += DrawButtons(x, top);
        top += UIConstants.GapY;
        top += DrawHelp(x, top, width);
        top += UIConstants.GapY;
        top += DrawHeader(x, top, ReorderableList.GetRowWidth(width));
        top += UIConstants.GapY;

        // The list takes what the title, buttons, help and header left: given the whole height, its scroll view runs
        // over what is drawn below.
        ReorderableList.Draw(x, top, width, height - (top - y), rules.Count, listState, rules.Move, DrawRow, RowHeight);

        return height;
    }

    private float DrawTitle(float x, float y, float width)
    {
        var color = GUI.color;
        var font = Text.Font;
        var anchor = Text.Anchor;
        GUI.color = Color.white;
        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.UpperLeft;

        var height = Text.LineHeight + UIConstants.TextPaddingY;
        Widgets.Label(new Rect(x, y, width, height), TitleKey.Translate());

        GUI.color = color;
        Text.Font = font;
        Text.Anchor = anchor;

        return height;
    }

    private float DrawButtons(float x, float y)
    {
        var color = GUI.color;
        var font = Text.Font;
        var anchor = Text.Anchor;
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleLeft;

        var left = x;
        var height = UIConstants.ButtonHeight;

        var addButtonText = ASMKeys.AddSpecialRule.Translate();
        var addButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(addButtonText).x + UIConstants.ButtonPaddingX);
        var addBtn = new Rect(left, y, addButtonWidth, height);
        left += addButtonWidth + UIConstants.GapX;

        if (Widgets.ButtonText(addBtn, addButtonText))
        {
            OpenAddMenu();
        }

        var presetButtonText = ASMKeys.TraitListPresets.Translate();
        var presetButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(presetButtonText).x + UIConstants.ButtonPaddingX);
        var presetBtn = new Rect(left, y, presetButtonWidth, height);
        left += presetButtonWidth + UIConstants.GapX;

        if (Widgets.ButtonText(presetBtn, presetButtonText))
        {
            Find.WindowStack.Add(new Dialog_SpecialSettingsListPresetBrowser(animalDef, PresetsTitleKey, rules.List,
                name => PresetRepository.Save(name, PresetScope.SpecialList, rules.ToPreset(), SpecialListPresetBuckets.GetBucket(rules.List)),
                e => PresetRepository.ReadSpecialList(e, animalDef, rules.List) is { } dto && rules.FromPreset(dto),
                () => rules.HasRules));
        }

        var clearButtonText = ASMKeys.ClearList.Translate();
        var clearButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(clearButtonText).x + UIConstants.ButtonPaddingX);
        var clearBtn = new Rect(left, y, clearButtonWidth, height);

        GUI.enabled = rules.HasRules;

        if (Widgets.ButtonText(clearBtn, clearButtonText))
        {
            rules.Clear();
        }

        GUI.enabled = true;

        GUI.color = color;
        Text.Font = font;
        Text.Anchor = anchor;

        return height;
    }

    // The add menu is every source's entries for this list; an empty menu is not opened.
    private void OpenAddMenu()
    {
        var options = new List<FloatMenuOption>();

        foreach (var source in sources)
        {
            source.AddRuleOptions(options, rules.List, animalDef, added => rules.Add(added.OfType<T>()));
        }

        if (options.Count > 0)
        {
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }

    private float DrawHelp(float x, float y, float width)
    {
        var color = GUI.color;
        var font = Text.Font;
        GUI.color = Color.gray;
        Text.Font = GameFont.Tiny;

        var help = HelpKey.Translate();
        var height = Text.CalcHeight(help, width);

        Widgets.Label(new Rect(x, y, width, height), help);

        GUI.color = color;
        Text.Font = font;

        return height;
    }

    // The column titles come from the first source that owns the list; a tab without sources has none.
    private float DrawHeader(float x, float y, float width)
    {
        foreach (var source in sources)
        {
            var height = source.DrawHeader(rules.List, x, y, width);

            if (height > 0f)
            {
                return height;
            }
        }

        return 0f;
    }

    private void DrawRow(Rect row, int index)
    {
        var anchor = Text.Anchor;
        var rule = rules[index];

        var left = row.x + ReorderableList.DrawGrip(row.x, row.y, row.height);
        var content = new Rect(left, row.y, row.xMax - RowButtonsWidth - left, row.height);

        foreach (var source in sources)
        {
            if (source.DrawRowContent(content, rule, animalDef, replacements => rules.ReplaceAt(index, replacements.OfType<T>())))
            {
                break;
            }
        }

        var iconTop = row.y + (row.height - UIConstants.IconSize) / 2f;

        if (ReorderableList.CopyButton(new Rect(row.xMax - UIConstants.IconSize - UIConstants.GapX - UIConstants.IconSize, iconTop, UIConstants.IconSize, UIConstants.IconSize), ASMKeys.Copy))
        {
            rules.CopyAt(index);
        }

        if (ReorderableList.RemoveButton(new Rect(row.xMax - UIConstants.IconSize, iconTop, UIConstants.IconSize, UIConstants.IconSize), ASMKeys.RemoveTrait))
        {
            rules.RemoveAt(index);
        }

        Text.Anchor = anchor;
    }
}
