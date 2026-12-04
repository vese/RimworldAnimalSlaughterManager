using System;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>The trait button of a rule row: the label in the trait's color with the trait's tooltip, and a notice
/// icon when ATS does not give the trait to animals of the kind. Returns the width drawn.</summary>
public static class TraitRuleListButton
{
    // The notice icon at the right of the trait, with a gap before it.
    private const float NoticeWidth = UIConstants.IconSize + UIConstants.GapX;

    public static float Draw(Rect rect, HediffDef trait, string label, ThingDef animalDef, Action onClick)
    {
        string? notice = TraitDisplay.GetNotApplicableTip(trait, animalDef);
        var button = notice == null ? rect : new Rect(rect.x, rect.y, rect.width - NoticeWidth, rect.height);

        Widgets.DrawHighlightIfMouseover(button);

        if (Widgets.ButtonInvisible(button))
        {
            onClick();
        }

        var color = GUI.color;
        var anchor = Text.Anchor;
        bool wrap = Text.WordWrap;
        GUI.color = TraitDisplay.GetColor(trait);
        Text.Anchor = TextAnchor.MiddleLeft;
        Text.WordWrap = false;
        Widgets.Label(new Rect(button.x + ReorderableList.RowPaddingX, button.y, button.width - ReorderableList.RowPaddingX, button.height), label);
        Text.WordWrap = wrap;
        Text.Anchor = anchor;
        GUI.color = color;

        TooltipHandler.TipRegion(button, TraitDisplay.GetTip(trait));

        if (notice != null)
        {
            var icon = new Rect(button.xMax + UIConstants.GapX, rect.y + (rect.height - UIConstants.IconSize) / 2f, UIConstants.IconSize, UIConstants.IconSize);
            GUI.color = Color.yellow;
            GUI.DrawTexture(icon, TexButton.Info);
            GUI.color = color;
            TooltipHandler.TipRegion(icon, notice);
        }

        return rect.width;
    }
}
