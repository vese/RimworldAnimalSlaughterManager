using System;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>The ATS section of the shared "Special rules" tab: the keep and force-cull lists over the core's
/// special rules of the kind.</summary>
public sealed class TraitSettingsSection(SpecialRulesSettings specialRules) : ISpecialSettingsSection
{
    private const int ListsCount = 2;
    private const float ListsGapYSum = (ListsCount - 1) * 2 * UIConstants.GapY;

    private readonly TraitProtectRulesListSection protectEditor = new(specialRules.protectRules);
    private readonly TraitCullRulesListSection forceCullEditor = new(specialRules.forceCullRules);
    private ReorderableListState protectEditorState = new();
    private ReorderableListState forceCullEditorState = new();

    public void Reset()
    {
        specialRules.Reset();
    }

    public float Draw(float x, float y, float width, float height, ISettingsProvider comp, ThingDef animalDef)
    {
        var listHeight = MathF.Max(UIConstants.ListMinHeight, (height - ListsGapYSum) / ListsCount);
        var top = y;

        top += protectEditor.Draw(x, top, width, listHeight, ref protectEditorState, comp, animalDef);

        top += UIConstants.GapY;

        var color = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.25f);
        Widgets.DrawLineHorizontal(x, top, width);
        GUI.color = color;

        top += UIConstants.GapY;

        top += forceCullEditor.Draw(x, top, width, listHeight, ref forceCullEditorState, comp, animalDef);

        return top - y;
    }
}
