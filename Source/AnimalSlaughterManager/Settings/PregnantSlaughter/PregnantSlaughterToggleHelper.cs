using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// The pregnant toggle of a row of the slaughter table (SlaughterTableRow): what one click does to a kind's mode and what
/// the drag the click starts writes to the rows it passes. Without a Rect or an Event, so that a harness plays the click
/// and the drag outside the game (pregnant-flag-check); the row only hands over the row under the cursor.
/// </summary>
internal static class PregnantSlaughterToggleHelper
{
    /// <summary>The mode after one click on the toggle: one step of the cycle Never → Defer → Always → Never.</summary>
    public static PregnantSlaughterMode GetNext(PregnantSlaughterMode mode) => mode switch
    {
        PregnantSlaughterMode.Defer => PregnantSlaughterMode.Always,
        PregnantSlaughterMode.Always => PregnantSlaughterMode.Never,
        _ => PregnantSlaughterMode.Defer,
    };

    /// <summary>
    /// The mode to write to a row the drag passes: the painted mode — the one the pressed row got by its click, the same
    /// for every row, never a step of the passed row's own cycle —, or null when the row already stands in it: such a row
    /// is not rewritten, and the manager is not told of it.
    /// </summary>
    public static PregnantSlaughterMode? GetPaintTarget(PregnantSlaughterMode rowMode, PregnantSlaughterMode paintMode) => rowMode == paintMode ? null : paintMode;

    /// <summary>
    /// Writes a row's mode the way the toggle does, by a click or by the drag: the kind's record and the vanilla flag of
    /// its row together (Always — on, Never and Defer — off) — the two agree, so the record is the mode
    /// (PregnantSlaughterSettings.Resolve). The manager is told by the row.
    /// </summary>
    public static void Set(PregnantSlaughterSettings settings, AutoSlaughterConfig config, ThingDef kind, PregnantSlaughterMode mode)
    {
        settings.Set(kind, mode);
        config.allowSlaughterPregnant = mode == PregnantSlaughterMode.Always;
    }
}
