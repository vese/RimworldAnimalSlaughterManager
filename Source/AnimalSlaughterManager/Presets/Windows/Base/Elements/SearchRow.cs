using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

internal static class SearchRow
{
    // Top row: magnifier, then the filter field over the rest of the width, clear ✕ at the right edge. The scope
    // toggles, when there are several scopes, sit on a row of their own below, the broadest scope first.
    public static float Draw(float x, float y, float width, List<PresetScope> scopes,
        ref Dictionary<PresetScope, bool> scopesState, ref string filterBuffer)
    {
        var left = x;
        var top = y;
        var height = UIConstants.ButtonHeight;
        var iconTop = top + (height - UIConstants.IconSize) / 2f;

        var searchIconRect = new Rect(left, iconTop, UIConstants.IconSize, UIConstants.IconSize);

        GUI.DrawTexture(searchIconRect, TexButton.Search);

        var clearButtonRect = new Rect(left + width - UIConstants.IconSize, iconTop, UIConstants.IconSize, UIConstants.IconSize);

        TooltipHandler.TipRegion(clearButtonRect, ASMKeys.Clear.Translate());

        if (Widgets.ButtonImage(clearButtonRect, TexButton.CloseXSmall))
        {
            filterBuffer = string.Empty;
        }

        var filterInputLeft = searchIconRect.xMax + UIConstants.GapX;
        var filterInputRect = new Rect(filterInputLeft, top, clearButtonRect.x - UIConstants.GapX - filterInputLeft, height);

        filterBuffer = Widgets.TextField(filterInputRect, filterBuffer);
        top += height;

        if (scopes.Count > 1)
        {
            top += UIConstants.GapY + DrawScopeToggles(left, top, height, scopes, ref scopesState);
        }

        return top;
    }

    // The scopes come narrowest first: reversed, the broadest leads the row.
    private static float DrawScopeToggles(float left, float y, float height, List<PresetScope> scopes, ref Dictionary<PresetScope, bool> scopesState)
    {
        for (var i = scopes.Count - 1; i >= 0; i--)
        {
            left += DrawScopeToggle(left, y, height, scopes[i], ref scopesState) + UIConstants.GapX;
        }

        return height;
    }

    private static float DrawScopeToggle(float left, float y, float height, PresetScope scope, ref Dictionary<PresetScope, bool> scopesState)
    {
        var on = !scopesState.TryGetValue(scope, out var shown) || shown;
        var scopeMark = GetScopeMark(scope);

        var width = UIConstants.IconSize + UIConstants.GapX + Text.CalcSize(scopeMark).x;
        var top = y;

        var buttonRect = new Rect(left, top, width, height);

        Widgets.DrawHighlightIfMouseover(buttonRect);

        var iconRect = new Rect(left, top + (height - UIConstants.IconSize) / 2f, UIConstants.IconSize, UIConstants.IconSize);

        var color = GUI.color;

        if (on)
        {
            GUI.color = Color.green;
            Widgets.CheckboxDraw(iconRect.x, iconRect.y, true, false, UIConstants.IconSize);
        }
        else
        {
            GUI.color = Color.red;
            GUI.DrawTexture(iconRect, TexButton.CloseXSmall);
        }

        GUI.color = color;

        var textLeftOffset = UIConstants.IconSize + UIConstants.GapX;

        var anchor = Text.Anchor;
        Text.Anchor = TextAnchor.MiddleLeft;

        var labelRect = new Rect(left + textLeftOffset, top, width - textLeftOffset, height);

        Widgets.Label(labelRect, scopeMark);

        Text.Anchor = anchor;

        if (Widgets.ButtonInvisible(buttonRect))
        {
            scopesState[scope] = !on;
        }

        return width;
    }

    private static TaggedString GetScopeMark(PresetScope scope) => scope switch
    {
        PresetScope.All => ASMKeys.PresetAllMark.Translate(),
        PresetScope.Kind => ASMKeys.PresetKindMark.Translate(),
        PresetScope.PriorityList => ASMKeys.PresetPriorityListMark.Translate(),
        PresetScope.SpecialList => ASMKeys.PresetSpecialListMark.Translate(),
        _ => throw new NotImplementedException(),
    };
}
