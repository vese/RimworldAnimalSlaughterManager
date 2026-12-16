using System.Collections.Generic;
using UnityEngine;

namespace ASM;

/// <summary>
/// The tooltips of a rule row of the priorities tab: one message about the rule's validation problems wherever
/// the mouse is — over the row and over its warning icon alike. A second, general message about a conflict is
/// not shown next to it.
/// </summary>
internal static class RuleRowTipsHelper
{
    /// <summary>The row's tip: the problems, one per line; null without them — the row has no tip then.</summary>
    public static string? RowTip(IReadOnlyList<string>? problems) =>
        problems is { Count: > 0 } ? string.Join("\n", problems) : null;

    /// <summary>
    /// The warning icon's tip: the problems, a blank line, then the rule's notice about the kind — what there is
    /// of them; null when there is neither, as the row has no icon then.
    /// </summary>
    public static string? IconTip(IReadOnlyList<string>? problems, string? kindNotice)
    {
        var tip = RowTip(problems);

        if (kindNotice == null)
        {
            return tip;
        }

        return tip == null ? kindNotice : tip + "\n\n" + kindNotice;
    }

    /// <summary>
    /// The parts of the row that carry the row's tip: the row itself, or the row without the icon's square —
    /// under the icon the tip is the icon's own, so the problems are not shown twice. The second part is empty
    /// when there is no icon.
    /// </summary>
    public static (Rect BeforeIcon, Rect AfterIcon) RowTipAreas(Rect row, Rect? icon)
    {
        if (icon is not { } square)
        {
            return (row, default);
        }

        return (
            new Rect(row.x, row.y, square.x - row.x, row.height),
            new Rect(square.xMax, row.y, row.xMax - square.xMax, row.height));
    }
}
