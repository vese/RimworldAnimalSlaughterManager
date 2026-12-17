using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>
/// What the player has done to the columns of the trait table: their order, which of them are hidden and the sort.
/// It lives as long as the window — a new window starts afresh — and "Reset columns" takes it back to the start.
/// </summary>
public sealed class TraitTableColumnLayout
{
    private readonly TraitTableColumn[] openedWith;   // the order the table opened with
    private readonly List<TraitTableColumn> columns;
    private readonly HashSet<string> hidden = [];

    /// <param name="columns">The columns in the order the table opens with; the first one is Name.</param>
    public TraitTableColumnLayout(IEnumerable<TraitTableColumn> columns)
    {
        openedWith = [.. columns];
        this.columns = [.. openedWith];
        SortColumn = openedWith[0]; // Name
    }

    /// <summary>All the columns left to right, the hidden ones among them.</summary>
    public IReadOnlyList<TraitTableColumn> Columns => columns;

    /// <summary>The columns left to right as the table shows them: without the hidden ones.</summary>
    public List<TraitTableColumn> VisibleColumns => [.. columns.Where(col => !hidden.Contains(col.Key))];

    /// <summary>The column the rows are sorted by — the column itself, not its place in the list: a dragged column
    /// keeps the sort.</summary>
    public TraitTableColumn SortColumn { get; private set; }

    public bool SortAscending { get; private set; } = true;

    /// <summary>Moves a column of <paramref name="reorderable"/> (the visible ones except Name, which stays pinned
    /// first) to the place of another one of them; <paramref name="to"/> past the end puts it last.</summary>
    public void Reorder(IReadOnlyList<TraitTableColumn> reorderable, int from, int to)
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

    /// <summary>A click on a column: the same column again reverses the order, another one sorts by itself first.</summary>
    public void SetSort(TraitTableColumn column)
    {
        if (column == SortColumn)
        {
            SortAscending = !SortAscending;
        }
        else
        {
            SortColumn = column;
            SortAscending = true;
        }
    }

    public void ToggleHidden(TraitTableColumn column)
    {
        if (!hidden.Remove(column.Key))
        {
            hidden.Add(column.Key);
        }
    }

    /// <summary>"Show all columns": every hidden column is back, in its place of the order.</summary>
    public void ShowAll() => hidden.Clear();

    /// <summary>"Reset columns": the order, the hidden ones and the sort are again what the table opened with.</summary>
    public void Reset()
    {
        columns.Clear();
        columns.AddRange(openedWith);
        hidden.Clear();
        SortColumn = openedWith[0];
        SortAscending = true;
    }
}
