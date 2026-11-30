using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// One special-rules list drawn for one trait rule type: the list's frame (title, buttons, help, header, the
/// reorderable rows) over the core's list; the rows are this rule type's.
/// </summary>
public abstract class BaseTraitRulesListSection<TRule, TList>(SpecialRulesSet<TList> rules)
    where TRule : class, ITraitRule, TList
    where TList : class, ISpecialRule
{
    protected SpecialRulesSet<TList> Rules { get; } = rules;

    protected abstract string TitleKey { get; }

    protected abstract string HelpKey { get; }

    protected abstract string PresetsTitleKey { get; }

    /// <summary>A new rule of this type for the trait.</summary>
    protected abstract TRule Create(HediffDef trait);

    /// <summary>The row's rule — the list holds this section's rules.</summary>
    protected TRule Get(int index) => (TRule)Rules[index];

    public float Draw(float x, float y, float listWidth, float listHeight, ref ReorderableListState listState, ISettingsProvider comp, ThingDef animalDef)
    {
        var left = x;
        var top = y;

        top += DrawTitle(left, top, listWidth);
        top += UIConstants.GapY;
        top += DrawButtons(left, top, animalDef);
        top += UIConstants.GapY;
        top += DrawHelp(left, top, listWidth);
        top += UIConstants.GapY;
        top += DrawHeader(left, top, listWidth);
        left = x;
        top += UIConstants.GapY;

        DrawList(left, top, listWidth, listHeight, ref listState);

        return listHeight;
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

    private float DrawButtons(float x, float y, ThingDef animalDef)
    {
        var color = GUI.color;
        var font = Text.Font;
        var anchor = Text.Anchor;
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleLeft;

        var left = x;
        var height = UIConstants.ButtonHeight;

        var addButtonText = ASMKeys.AddTrait.Translate();
        var addButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(addButtonText).x + UIConstants.ButtonPaddingX);
        var addBtn = new Rect(left, y, addButtonWidth, height);
        left += addButtonWidth + UIConstants.GapX;

        if (Widgets.ButtonText(addBtn, addButtonText))
        {
            Find.WindowStack.Add(new Dialog_TraitPicker(picked => Rules.Add(picked.Select(Create))));
        }

        var presetButtonText = ASMKeys.TraitListPresets.Translate();
        var presetButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(presetButtonText).x + UIConstants.ButtonPaddingX);
        var presetBtn = new Rect(left, y, presetButtonWidth, height);
        left += presetButtonWidth + UIConstants.GapX;

        if (Widgets.ButtonText(presetBtn, presetButtonText))
        {
            Find.WindowStack.Add(new SpecialSettingsListPresetBrowserDialog(animalDef, PresetsTitleKey,
                name => PresetRepository.Save(name, PresetScope.SpecialList, Rules.ToPreset(), Rules.PresetsFolder),
                e => PresetRepository.ReadSpecialList(e, animalDef, Rules.List) is { } dto && Rules.FromPreset(dto),
                () => Rules.HasRules));
        }

        var clearButtonText = ASMKeys.ClearList.Translate();
        var clearButtonWidth = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(clearButtonText).x + UIConstants.ButtonPaddingX);
        var clearBtn = new Rect(left, y, clearButtonWidth, height);

        GUI.enabled = Rules.HasRules;

        if (Widgets.ButtonText(clearBtn, clearButtonText))
        {
            Rules.Clear();
        }

        GUI.enabled = true;

        GUI.color = color;
        Text.Font = font;
        Text.Anchor = anchor;

        return height;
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

    protected abstract float DrawHeader(float x, float y, float width);

    private void DrawList(float x, float y, float listWidth, float listHeight, ref ReorderableListState listState)
    {
        ReorderableList.Draw(x, y, listWidth, listHeight, Rules.Count, listState, Rules.Move, DrawRow);
    }

    protected abstract void DrawRow(Rect row, int index);

    /// <summary>The picked traits replace the row's rule: one edits it in place, several split the row into copies.</summary>
    protected void ReplaceTraits(int index, List<HediffDef> picked)
    {
        if (picked is null || picked.Count == 0)
        {
            return;
        }

        if (picked.Count == 1)
        {
            Get(index).SetTrait(picked[0]);
            SettingsChangeTracker.Raise();
            return;
        }

        var rule = Get(index);
        Rules.ReplaceAt(index, picked.Select(t =>
        {
            var copy = (TRule)rule.Copy();
            copy.SetTrait(t);
            return copy;
        }));
    }
}
