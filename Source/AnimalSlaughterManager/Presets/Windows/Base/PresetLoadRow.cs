using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// One row of the list of the load sources in the question of a Load (PresetLoadChoice): its text, the rows under
/// it — the buckets under a kind's name —, and whether it stands open. A kind's row is folded and unfolded by a
/// click (PresetLoadChoice.Toggle); a row without rows under it is chosen by its button
/// (PresetLoadChoice.Select). The row is the choice's state; the window only draws it.
/// </summary>
public sealed class PresetLoadRow
{
    private readonly List<PresetLoadRow> rows;

    public PresetLoadRow(TaggedString label, IReadOnlyList<PresetLoadRow>? rows = null)
    {
        Label = label;
        this.rows = [.. rows ?? []];
    }

    /// <summary>The row's text: a kind's name — in a list window with the count of its non-empty buckets —, or a bucket's title.</summary>
    public TaggedString Label { get; }

    /// <summary>The rows under this one: the buckets of a kind where they are chosen; none under a kind of a window
    /// without buckets, none under a bucket.</summary>
    public IReadOnlyList<PresetLoadRow> Rows => rows;

    /// <summary>Whether the rows under this one are shown; a row without them is never folded.</summary>
    public bool IsExpanded { get; internal set; }

    /// <summary>Whether this row's button is on: the source the Load takes.</summary>
    public bool IsChosen { get; internal set; }

    /// <summary>Whether the row has a button of its own — a row without rows under it: a kind where the whole slice
    /// is the source, a bucket where the buckets are chosen.</summary>
    public bool IsChoosable => rows.Count == 0;

    /// <summary>Whether the row folds and unfolds by a click: it has rows under it.</summary>
    public bool IsFoldable => rows.Count > 0;

    /// <summary>How far the row stands in: a kind's row at the list's edge, its buckets a step in under it.</summary>
    public int Depth { get; internal set; }

    /// <summary>What the count in a kind's name says: the rows under it, its non-empty buckets.</summary>
    public int Count => rows.Count;
}
