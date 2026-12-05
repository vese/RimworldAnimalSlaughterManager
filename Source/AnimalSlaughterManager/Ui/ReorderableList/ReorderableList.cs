using RimWorld;
using System;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>Reusable rows list: scrolling, zebra striping, drag-reordering. The consumer
/// renders row content over the full row rect via drawRow (grip first — DrawGrip).</summary>
public static class ReorderableList
{
    public const float RowGapY = 2f;
    public const float RowPaddingX = 4f;

    /// <summary>The copy and remove buttons (CopyButton, RemoveButton) side by side at the right of a row: the rest
    /// of the row ends this far from its right edge.</summary>
    public const float RowButtonsWidth = UIConstants.IconSize + UIConstants.GapX + UIConstants.IconSize;

    private static readonly Color DividerColor = new(1f, 1f, 1f, 0.5f);

    /// <summary>The standard row height: a text line plus the list's padding — fits labels and icons. A list whose
    /// rows carry taller content passes its own height to <see cref="Draw"/>.</summary>
    public static float RowHeight => Text.LineHeight + UIConstants.TextPaddingY;

    /// <summary>The width of the rows <see cref="Draw"/> lays out inside the given width: the scrollbar's strip is kept
    /// out of them, so titles drawn above the rows take this width too.</summary>
    public static float GetRowWidth(float width) => width - UIConstants.ScrollbarWidth;

    /// <param name="rowHeight">The rows' height; the standard <see cref="RowHeight"/> when null.</param>
    public static void Draw(float x, float y, float width, float height, int count,
        ReorderableListState state, Action<int, int> reorder, Action<Rect, int> drawRow, float? rowHeight = null)
    {
        var top = y;
        var rowH = rowHeight ?? RowHeight;
        var contentHeight = count * (rowH + RowGapY);
        var outRect = new Rect(x, top, width, height);
        var view = new Rect(x, top, GetRowWidth(width), Mathf.Max(contentHeight, outRect.height));

        Widgets.BeginScrollView(outRect, ref state.scroll, view);

        if (Event.current.type == EventType.Repaint)
        {
            state.group = ReorderableWidget.NewGroup(reorder, ReorderableDirection.Vertical, outRect);
        }

        for (int i = 0; i < count; i++)
        {
            var row = new Rect(view.x, top, view.width, rowH);

            if (i % 2 == 1)
            {
                Widgets.DrawAltRect(row);
            }

            ReorderableWidget.Reorderable(state.group, new Rect(row.x, row.y, UIConstants.IconSize, row.height));

            drawRow(row, i);

            top += row.height + RowGapY;
        }

        Widgets.EndScrollView();
    }

    public static float DrawGrip(float x, float y, float height)
    {
        var anchor = Text.Anchor;
        var color = GUI.color;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = DividerColor;

        Widgets.Label(new Rect(x, y, UIConstants.IconSize, height), "≡");

        Text.Anchor = anchor;
        GUI.color = color;

        return UIConstants.IconSize;
    }

    public static bool RemoveButton(Rect buttonRect, string tooltipKey)
    {
        TooltipHandler.TipRegion(buttonRect, tooltipKey.Translate());

        GUI.color = Color.red;

        var click = Widgets.ButtonImage(buttonRect, TexButton.CloseXSmall);

        return click;
    }

    public static bool CopyButton(Rect buttonRect, string tooltipKey)
    {
        TooltipHandler.TipRegion(buttonRect, tooltipKey.Translate());

        GUI.color = Color.white;

        var click = Widgets.ButtonImage(buttonRect, TexButton.Copy);

        return click;
    }
}
