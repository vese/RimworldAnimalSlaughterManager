using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// One row of the list of the load sources in the question of a Load (PresetLoadChoice): its text, the rows under
/// it — the buckets under a kind's name with their rules, a special list's rules under its kind —, and whether it
/// stands open. A row with rows under it folds and unfolds them by a click on its name (PresetLoadChoice.Toggle);
/// a row that is a source of the load carries a button of its own (PresetLoadChoice.Select) — a row can do both, the
/// click on the name folds what stands under and the button chooses the row. The row is the choice's state; the
/// window only draws it.
/// </summary>
public sealed class PresetLoadRow
{
    private readonly List<PresetLoadRow> rows;

    public PresetLoadRow(TaggedString label, IReadOnlyList<PresetLoadRow>? rows = null)
    {
        Label = label;
        this.rows = [.. rows ?? []];
    }

    /// <summary>The row's text: a kind's name — in a list window with the count of its non-empty buckets —, a bucket's
    /// title — with the mark of an empty list where its list has no rules —, or a rule's label.</summary>
    public TaggedString Label { get; }

    /// <summary>The rows under this one: the buckets of a kind where they are chosen with their rules under them, the
    /// rules of a special list under its kind's name; none under a kind of a window without buckets, none under a
    /// rule's row.</summary>
    public IReadOnlyList<PresetLoadRow> Rows => rows;

    /// <summary>Whether the rows under this one are shown; a row without them is never folded.</summary>
    public bool IsExpanded { get; internal set; }

    /// <summary>Whether this row's button is on: the source the Load takes.</summary>
    public bool IsChosen { get; internal set; }

    /// <summary>Whether the row has a checkbox of its own: the row is a list the Load takes or leaves — a list of the
    /// chosen kind's slice (the window of a kind), a kind of an All preset and every list under it (the window of all
    /// settings). A kind's row with a checkbox may stand with rows under it: the click on its name folds them, the
    /// checkbox switches the kind and its lists (PresetLoadChoice.ToggleCheck).</summary>
    public bool IsCheckable { get; internal set; }

    /// <summary>Whether the row's checkbox is on: the list loads. On at the asking for every row with a checkbox — and
    /// at every switch of the kind in the window of a kind; a list switched off stays as it is.</summary>
    public bool IsChecked { get; internal set; }

    /// <summary>Whether the row has a button of its own: the row is a source of the load — a kind whose slice is read
    /// whole (the kind's window, a special list's window), a bucket of a kind's slice (a list window). A kind's row of
    /// a list window carries no button: the load takes one of its buckets. A row with a button may stand with rows
    /// under it: the click on its name folds them, the button chooses the row.</summary>
    public bool IsChoosable { get; internal set; }

    /// <summary>Whether the row folds and unfolds by a click: a kind's row over its buckets, a kind's row of a
    /// special list's window over its rules — the rows under a bucket always stand under it.</summary>
    public bool IsFoldable { get; internal set; }

    /// <summary>Whether the row stands muted: a rule's row of a rule that does not fit the window's target — it is in
    /// the preset's list and will not load (PresetLoadChoice).</summary>
    public bool IsMuted { get; internal set; }

    /// <summary>How far the row stands in: a kind's row at the list's edge, its buckets a step in under it, their
    /// rules another.</summary>
    public int Depth { get; internal set; }

    /// <summary>How many rows stand under this one: a kind's buckets, a bucket's rules.</summary>
    public int Count => rows.Count;
}
