using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The shared Animal Traits System trait table: sortable (good/bad, inheritability, applicability to the kind, one
/// column per stat/capacity modifier), searchable, with drag-paint row selection (like the Pets tab), and
/// reorderable/hideable columns (drag the header handle, ✕ to hide).
/// Subclasses own the selection: their leading column and what "Add selected" does.
/// </summary>
public abstract class Dialog_TraitTable : Window
{
    private const float HeaderTopH = UIConstants.IconSize;
    private const float HeaderSubH = 24f;
    private const float HeaderH = HeaderTopH + HeaderSubH;
    private const float RowH = 28f;
    private const float TopPad = 12f;             // keeps the scrollbar clear of the window's close-X
    private const float BottomPad = 4f;           // the air under the last row of the table
    private const float BottomBarHeight = 40f;    // the Add-selected bar under the table
    private const float AddButtonWidth = 220f;
    private const float ShowAllButtonWidth = 180f;
    private const float SmallIconSize = 16f;      // TexButton.CloseXSmall
    private const float HideButtonWidth = SmallIconSize + UIConstants.ButtonPaddingY;

    private static readonly Color NegativeColor = new(1f, 0.5f, 0.5f);
    private static readonly Color PositiveColor = new(0.5f, 1f, 0.5f);
    private static readonly Color NotApplicableColor = new(1f, 0.8f, 0.3f);
    private static readonly Color SortColumnTint = new(1f, 1f, 1f, 0.6f);
    private static readonly Color RowAltTint = new(1f, 1f, 1f, 0.45f);
    private static readonly Color DarkPanelBg = new(0.16f, 0.16f, 0.16f, 0.97f);

    private readonly List<TraitTableRow> rows;
    private readonly List<TraitTableColumn> columns;
    private readonly HashSet<string> hidden = [];
    private int sortIndex;          // into columns; 0 is Name
    private bool sortAscending = true;
    private int columnGroup = -1;
    private Vector2 scroll;
    private string search = "";
    private bool painting;

    /// <summary>The value the stroke in progress paints; meaningful to the subclass between a press and the drag.</summary>
    protected bool paintValue;

    public override Vector2 InitialSize => new(1120f, 640f);

    protected Dialog_TraitTable(ThingDef animal)
    {
        doCloseX = true;
        // Not draggable as a whole: a draggable window's GUI.DragWindow() grabs any unclaimed
        // press, so dragging a column would move the window instead. It drags from the frame and
        // outside the table (LateWindowOnGUI).
        draggable = false;
        resizeable = true;
        absorbInputAroundWindow = true;

        rows = [.. AtsApi.KnownTraitDefs.Select(def => new TraitTableRow(def, animal))];
        columns =
        [
            TraitTableColumn.Name(),
            TraitTableColumn.Type(),
            TraitTableColumn.Inheritability(),
            TraitTableColumn.Applicability(),
            .. rows.SelectMany(row => row.Stats.Keys).Distinct().OrderBy(stat => stat.label).Select(stat => TraitTableColumn.ForStat(stat)),
            .. rows.SelectMany(row => row.Caps.Keys).Distinct().OrderBy(cap => cap.label).Select(cap => TraitTableColumn.ForCap(cap)),
        ];
    }

    /// <summary>Width of the leading column the subclass draws in front of the Name column.</summary>
    protected abstract float LeadingColumnWidth { get; }

    /// <summary>How many rows the subclass has selected; "Add selected" needs at least one.</summary>
    protected abstract int SelectedCount { get; }

    /// <summary>Called when "Add selected" is pressed with a non-empty selection.</summary>
    protected abstract void Confirm();

    /// <summary>Draws the data columns of a row, starting at the row's left edge. Subclasses
    /// prepend their leading column (selection checks) and call this with the shifted rect.</summary>
    protected virtual void DrawRow(Rect row, TraitTableRow r, List<TraitTableColumn> vis)
    {
        float x = row.x;

        foreach (var col in vis)
        {
            DrawCell(new Rect(x, row.y, col.Width, row.height), r, col);
            x += col.Width;
        }
    }

    /// <summary>A press over the zone starts a stroke painting the value and uses the event; true when it did, and
    /// then the subclass applies the value.</summary>
    protected bool PaintPress(Rect zone, bool value)
    {
        if (!Mouse.IsOver(zone) || Event.current.type != EventType.MouseDown || Event.current.button != 0)
        {
            return false;
        }

        painting = true;
        paintValue = value;
        return true;
    }

    /// <summary>True while a stroke is in progress and the pointer is dragged over the zone: the stroke paints the
    /// zone's value, and the subclass applies it.</summary>
    protected bool PaintDrag(Rect zone, bool value)
    {
        if (Event.current.type != EventType.MouseDrag || !painting || !Mouse.IsOver(zone))
        {
            return false;
        }

        paintValue = value;
        return true;
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Small;

        var visibleColumns = VisibleColumns;
        var visibleRows = GetVisibleRows(search.Trim());
        float tableTop = DrawSearch(inRect);
        DrawTable(new Rect(inRect.x, tableTop, inRect.width, inRect.yMax - BottomBarHeight - tableTop), visibleColumns, visibleRows);
        DrawBottomBar(inRect);
    }

    // Drags from the frame on all four sides and the content outside the table (top pad + bottom
    // bar); the table itself never starts a window drag.
    protected override void LateWindowOnGUI(Rect inRect)
    {
        float m = inRect.x;                        // == Window.StandardMargin (the frame width)
        float winW = inRect.xMax + m;
        float winH = inRect.yMax + m;
        GUI.DragWindow(new Rect(0, 0, winW, m));                                  // top frame
        GUI.DragWindow(new Rect(0, winH - m, winW, m));                           // bottom frame
        GUI.DragWindow(new Rect(0, 0, m, winH));                                  // left frame
        GUI.DragWindow(new Rect(winW - m, 0, m, winH));                           // right frame
        GUI.DragWindow(new Rect(inRect.x, inRect.y, inRect.width, TopPad));          // top pad (above table)
        GUI.DragWindow(new Rect(inRect.x, inRect.yMax - BottomBarHeight, inRect.width, BottomBarHeight)); // bottom bar (below table)
    }

    private List<TraitTableColumn> VisibleColumns => [.. columns.Where(col => !hidden.Contains(col.Key))];

    // The rows in the sort order, kept to the names containing the filter; all of them when it is empty.
    private List<TraitTableRow> GetVisibleRows(string filter)
    {
        var sorted = SortedRows();

        return filter.NullOrEmpty()
            ? sorted
            : [.. sorted.Where(row => row.Def.LabelCap.ToString().IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)];
    }

    private List<TraitTableRow> SortedRows()
    {
        if (sortIndex < 0 || sortIndex >= columns.Count)
        {
            return [.. rows];
        }

        var col = columns[sortIndex];
        IOrderedEnumerable<TraitTableRow> ordered = col.Kind switch
        {
            TraitTableColumnKind.Type => rows.OrderBy(row => row.IsBad ? 1 : 0),
            TraitTableColumnKind.Inheritability => rows.OrderBy(row => row.Inheritable ? 0 : 1),
            TraitTableColumnKind.Applicability => rows.OrderBy(row => row.Applicable ? 0 : 1),
            TraitTableColumnKind.Stat when col.Stat is StatDef stat => rows.OrderBy(row => row.Stats.TryGetValue(stat, out var modifier) ? modifier.Value : 0f),
            TraitTableColumnKind.Cap when col.Cap is PawnCapacityDef cap => rows.OrderBy(row => row.Caps.TryGetValue(cap, out var modifier) ? modifier.Value : 0f),
            _ => rows.OrderBy(row => row.Def.LabelCap.ToString()),
        };

        return sortAscending ? [.. ordered] : [.. ordered.Reverse()];
    }

    // The search row: magnifier, the field over the left half, clear ✕. Returns where the table starts.
    private float DrawSearch(Rect inRect)
    {
        float height = UIConstants.ButtonHeight + 2f * UIConstants.TextPaddingY;
        float y = inRect.y + TopPad;
        float icon = UIConstants.IconSize;
        float mid = inRect.x + inRect.width * 0.5f;
        GUI.DrawTexture(new Rect(inRect.x, y + (height - icon) / 2f, icon, icon), TexButton.Search);
        float fieldX = inRect.x + icon + UIConstants.GapX;
        float fieldEnd = mid - icon - UIConstants.GapY - UIConstants.TextPaddingY;
        search = Widgets.TextField(new Rect(fieldX, y + 1f, fieldEnd - fieldX, UIConstants.ButtonHeight), search);
        Rect clearButton = new(mid - icon, y + (height - icon) / 2f, icon, icon);
        TooltipHandler.TipRegion(clearButton, ASMKeys.Clear.Translate());

        if (Widgets.ButtonImage(clearButton, TexButton.CloseXSmall))
        {
            search = "";
        }

        return y + height + UIConstants.GapX;
    }

    private void DrawTable(Rect outRect, List<TraitTableColumn> visibleColumns, List<TraitTableRow> visibleRows)
    {
        float tableWidth = LeadingColumnWidth + visibleColumns.Sum(col => col.Width);
        float contentHeight = HeaderH + visibleRows.Count * RowH + BottomPad;
        var (view, drawnWidth) = GetScrollLayout(outRect, tableWidth, contentHeight);
        Widgets.BeginScrollView(outRect, ref scroll, view);
        Rect header = new(view.x, view.y, drawnWidth, HeaderH);
        DrawHeader(header, visibleColumns);

        float y = view.y + HeaderH;

        for (int i = 0; i < visibleRows.Count; i++)
        {
            Rect row = new(view.x, y, drawnWidth, RowH);

            if (i % 2 == 1)
            {
                Widgets.DrawAltRect(row);
            }

            DrawRow(row, visibleRows[i], visibleColumns);
            y += RowH;
        }

        Widgets.EndScrollView();

        // The release ends a paint stroke.
        if (Event.current.type == EventType.MouseUp)
        {
            painting = false;
        }
    }

    // A scrollbar is drawn inside the scroll view, over its bottom or right strip, and the content scrolls only as far
    // as the view does: where a bar will be, the view is made longer by the strip, so that the last row and the last
    // column can be scrolled clear of the bars instead of stopping under them. The air under the last row may stay
    // under the horizontal one: it is the row that has to clear the bar, and no scrollbar is spent on the air alone.
    // DrawnWidth is what the header and the rows fill: the table, or the whole scroll view when the table is narrower.
    private static (Rect View, float DrawnWidth) GetScrollLayout(Rect outRect, float tableWidth, float contentHeight)
    {
        bool horizontal = tableWidth > outRect.width;
        bool vertical = contentHeight - BottomPad > outRect.height - (horizontal ? UIConstants.ScrollbarWidth : 0f);
        horizontal |= vertical && tableWidth > outRect.width - UIConstants.ScrollbarWidth;
        float drawnWidth = Mathf.Max(tableWidth, outRect.width);
        float viewHeight = vertical ? contentHeight + (horizontal ? UIConstants.ScrollbarWidth : 0f) : outRect.height;
        var view = new Rect(outRect.x, outRect.y, drawnWidth + (horizontal && vertical ? UIConstants.ScrollbarWidth : 0f), viewHeight);

        return (view, drawnWidth);
    }

    private void DrawHeader(Rect rect, List<TraitTableColumn> visibleColumns)
    {
        // Only non-Name columns are reorderable; the Name column stays pinned first.
        List<TraitTableColumn> reorderable = [.. visibleColumns.Where(col => col.Kind != TraitTableColumnKind.Name)];

        if (Event.current.type == EventType.Repaint)
        {
            columnGroup = ReorderableWidget.NewGroup((from, to) => ReorderColumns(reorderable, from, to), ReorderableDirection.Horizontal, rect);
        }

        var titles = DrawHeaderTitles(rect, visibleColumns);
        DrawHeaderControls(rect, visibleColumns);
        DrawHeaderGrid(rect, visibleColumns);
        DrawHoveredTitle(titles);
    }

    // from/to index the reorderable (non-Name) columns.
    private void ReorderColumns(List<TraitTableColumn> reorderable, int from, int to)
    {
        if (from < 0 || from >= reorderable.Count || to < 0 || to > reorderable.Count || from == to)
        {
            return;
        }

        int index = columns.IndexOf(reorderable[from]);
        var column = columns[index];
        columns.RemoveAt(index);
        // The target index is looked up AFTER the removal, so it already reflects the shift.
        int target = to == reorderable.Count ? columns.Count : columns.IndexOf(reorderable[to]);
        columns.Insert(target, column);
    }

    // Top row: clickable column names (click = sort), truncated. Returns the cells, for the hovered one to be
    // redrawn full at the end.
    private List<(Rect Cell, TraitTableColumn Column, int Index)> DrawHeaderTitles(Rect rect, List<TraitTableColumn> visibleColumns)
    {
        var titles = new List<(Rect Cell, TraitTableColumn Column, int Index)>(visibleColumns.Count);
        float x = rect.x + LeadingColumnWidth;

        foreach (var col in visibleColumns)
        {
            int index = columns.IndexOf(col);
            Rect cell = new(x, rect.y, col.Width, HeaderTopH);
            Widgets.DrawHighlightIfMouseover(cell);

            if (Widgets.ButtonInvisible(cell))
            {
                SetSort(index);
            }

            bool wrap = Text.WordWrap;
            Text.WordWrap = false;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = index == sortIndex ? Color.cyan : Color.white;
            Widgets.Label(cell, col.Header.Truncate(col.Width - 4f));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = wrap;
            titles.Add((cell, col, index));
            x += col.Width;
        }

        return titles;
    }

    private void SetSort(int index)
    {
        if (index < 0)
        {
            return;
        }

        if (index == sortIndex)
        {
            sortAscending = !sortAscending;
        }
        else
        {
            sortIndex = index;
            sortAscending = true;
        }
    }

    // Sub row: Name = sort button only; others = sort button + drag handle + hide button.
    private void DrawHeaderControls(Rect rect, List<TraitTableColumn> visibleColumns)
    {
        float x = rect.x + LeadingColumnWidth;

        foreach (var col in visibleColumns)
        {
            int index = columns.IndexOf(col);
            bool isName = col.Kind == TraitTableColumnKind.Name;
            bool isSort = index == sortIndex;
            Rect sub = new(x, rect.y + HeaderTopH, col.Width, HeaderSubH);
            Rect sortButton = new(sub.x, sub.y, UIConstants.IconSize, HeaderSubH);
            TooltipHandler.TipRegion(sortButton, ASMKeys.SortBy.Translate());

            if (Widgets.ButtonInvisible(sortButton))
            {
                SetSort(index);
            }

            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = isSort ? Color.cyan : SortColumnTint;
            Widgets.Label(sortButton, isSort ? (sortAscending ? "▲" : "▼") : "↕");
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;

            if (isName)
            {
                x += col.Width;
                continue;
            }

            // Hide button (right).
            Rect hideButton = new(sub.xMax - HideButtonWidth, sub.y + (HeaderSubH - SmallIconSize) / 2f, SmallIconSize, SmallIconSize);
            TooltipHandler.TipRegion(hideButton, ASMKeys.HideColumn.Translate());
            GUI.color = Color.red;

            if (Widgets.ButtonImage(hideButton, TexButton.CloseXSmall))
            {
                ToggleHidden(col);
            }

            GUI.color = Color.white;

            // Drag handle (middle): this is what reorders the column; the window never starts a
            // drag from the table (see LateWindowOnGUI).
            Rect handle = new(sortButton.xMax, sub.y, Mathf.Max(sub.xMax - HideButtonWidth - sortButton.xMax, UIConstants.GapY), HeaderSubH);
            ReorderableWidget.Reorderable(columnGroup, handle);
            GUI.color = RowAltTint;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(handle, "↔");
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            x += col.Width;
        }
    }

    private void ToggleHidden(TraitTableColumn col)
    {
        if (!hidden.Remove(col.Key))
        {
            hidden.Add(col.Key);
        }
    }

    // Gray gridlines between columns, between the name row and the control row, and under the header.
    private void DrawHeaderGrid(Rect rect, List<TraitTableColumn> visibleColumns)
    {
        GUI.color = Color.gray;
        float x = rect.x + LeadingColumnWidth;

        foreach (var col in visibleColumns)
        {
            Widgets.DrawLineVertical(x, rect.y, rect.height);
            x += col.Width;
        }

        Widgets.DrawLineVertical(x, rect.y, rect.height);
        Widgets.DrawLineHorizontal(rect.x, rect.y + HeaderTopH, rect.width);
        Widgets.DrawLineHorizontal(rect.x, rect.yMax, rect.width);
        GUI.color = Color.white;
    }

    // Hovered header: if the name is truncated, redraw the full text overflowing to the
    // right on top of a backdrop only as wide as the text (not the whole remaining header,
    // which would shade every column to the right).
    private void DrawHoveredTitle(List<(Rect Cell, TraitTableColumn Column, int Index)> titles)
    {
        foreach (var (cell, col, index) in titles)
        {
            if (!Mouse.IsOver(cell))
            {
                continue;
            }

            float textWidth = Text.CalcSize(col.Header).x + UIConstants.GapY;

            if (textWidth > cell.width)
            {
                Rect over = new(cell.x, cell.y, textWidth, cell.height);
                GUI.color = DarkPanelBg;
                GUI.DrawTexture(over, Texture2D.whiteTexture);
                GUI.color = index == sortIndex ? Color.cyan : Color.white;
                bool wrap = Text.WordWrap;
                Text.WordWrap = false;
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(over, col.Header);
                Text.WordWrap = wrap;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }

            break;
        }
    }

    private void DrawCell(Rect cell, TraitTableRow row, TraitTableColumn col)
    {
        switch (col.Kind)
        {
            case TraitTableColumnKind.Name:
                GUI.color = TraitDisplay.GetColor(row.Def);
                Text.Anchor = TextAnchor.MiddleLeft;
                bool wrap = Text.WordWrap;
                Text.WordWrap = false;
                Widgets.Label(new Rect(cell.x + 2f, cell.y, cell.width - 2f, cell.height), row.Def.LabelCap);
                Text.WordWrap = wrap;
                GUI.color = Color.white;
                TooltipHandler.TipRegion(cell, TraitDisplay.GetTip(row.Def));
                break;
            case TraitTableColumnKind.Type:
                GUI.color = row.IsBad ? NegativeColor : PositiveColor;
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(cell, (row.IsBad ? ASMKeys.Bad : ASMKeys.Good).Translate());
                GUI.color = Color.white;
                break;
            case TraitTableColumnKind.Inheritability:
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = row.Inheritable ? PositiveColor : Color.gray;
                Widgets.Label(cell, (row.Inheritable ? ASMKeys.TraitInheritable : ASMKeys.TraitNotInheritable).Translate());
                GUI.color = Color.white;
                break;
            case TraitTableColumnKind.Applicability:
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = row.Applicable ? PositiveColor : NotApplicableColor;
                Widgets.Label(cell, (row.Applicable ? ASMKeys.TraitApplicable : ASMKeys.TraitNotApplicable).Translate());
                GUI.color = Color.white;

                if (!row.Applicable)
                {
                    TooltipHandler.TipRegion(cell, TraitDisplay.NotApplicableTip);
                }

                break;
            case TraitTableColumnKind.Stat when col.Stat is StatDef stat && row.Stats.TryGetValue(stat, out var statModifier):
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = statModifier.Value >= 0 ? PositiveColor : NegativeColor;
                Widgets.Label(cell, statModifier.Text);
                GUI.color = Color.white;
                break;
            case TraitTableColumnKind.Cap when col.Cap is PawnCapacityDef cap && row.Caps.TryGetValue(cap, out var capModifier):
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = capModifier.Value >= 0 ? PositiveColor : NegativeColor;
                Widgets.Label(cell, capModifier.Text);
                GUI.color = Color.white;
                break;
        }

        Text.Anchor = TextAnchor.UpperLeft;
    }

    private void DrawBottomBar(Rect inRect)
    {
        float y = inRect.yMax - BottomBarHeight + UIConstants.GapY;
        Rect addButton = new(inRect.x, y, AddButtonWidth, UIConstants.ButtonHeight);

        if (Widgets.ButtonText(addButton, ASMKeys.AddSelected.Translate(SelectedCount), active: SelectedCount > 0))
        {
            Confirm();
            Close();
        }

        if (Widgets.ButtonText(new Rect(addButton.xMax + UIConstants.GapY, y, ShowAllButtonWidth, UIConstants.ButtonHeight), ASMKeys.ShowAllColumns.Translate()))
        {
            hidden.Clear();
        }
    }
}
