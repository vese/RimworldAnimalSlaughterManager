using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The view rect of a scroll view that shows a table. GUI.BeginScrollView draws a scrollbar when the view is larger
/// than the scroll view — inside it, over its bottom or right strip — and lets the content scroll only as far as the
/// view does, so where a bar will be, the view is made longer by the strip: the last row and the last column stop at
/// the bars instead of under them.
/// </summary>
public static class ScrollViewLayout
{
    /// <summary>
    /// The view of a table drawn in a scroll view, with the width the header and the rows fill.
    /// </summary>
    /// <param name="bottomPad">
    /// The air under the table's last row. It may stay under the horizontal bar: the row is what has to clear the
    /// bar, and no scrollbar is spent on the air alone.
    /// </param>
    public static (Rect View, float DrawnWidth) GetLayout(Rect outRect, float tableWidth, float contentHeight, float bottomPad)
    {
        bool horizontal = tableWidth > outRect.width;
        bool vertical = contentHeight - bottomPad > outRect.height - (horizontal ? UIConstants.ScrollbarWidth : 0f);
        horizontal |= vertical && tableWidth > outRect.width - UIConstants.ScrollbarWidth;
        float drawnWidth = Mathf.Max(tableWidth, outRect.width);
        float viewHeight = vertical ? contentHeight + (horizontal ? UIConstants.ScrollbarWidth : 0f) : outRect.height;
        var view = new Rect(outRect.x, outRect.y, drawnWidth + (horizontal && vertical ? UIConstants.ScrollbarWidth : 0f), viewHeight);

        return (view, drawnWidth);
    }
}
