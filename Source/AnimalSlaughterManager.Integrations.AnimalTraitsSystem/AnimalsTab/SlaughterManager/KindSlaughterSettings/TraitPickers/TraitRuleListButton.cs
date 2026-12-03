using System;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>The trait button of a rule row: the label in the trait's color with the trait's tooltip. Returns the width
/// drawn.</summary>
public static class TraitRuleListButton
{
    public static float Draw(Rect rect, HediffDef trait, string label, Action onClick)
    {
        Widgets.DrawHighlightIfMouseover(rect);

        if (Widgets.ButtonInvisible(rect))
        {
            onClick();
        }

        var color = GUI.color;
        var anchor = Text.Anchor;
        bool wrap = Text.WordWrap;
        GUI.color = TraitDisplay.GetColor(trait);
        Text.Anchor = TextAnchor.MiddleLeft;
        Text.WordWrap = false;
        Widgets.Label(new Rect(rect.x + ReorderableList.RowPaddingX, rect.y, rect.width - ReorderableList.RowPaddingX, rect.height), label);
        Text.WordWrap = wrap;
        Text.Anchor = anchor;
        GUI.color = color;

        TooltipHandler.TipRegion(rect, TraitDisplay.GetTip(trait));

        return rect.width;
    }
}
