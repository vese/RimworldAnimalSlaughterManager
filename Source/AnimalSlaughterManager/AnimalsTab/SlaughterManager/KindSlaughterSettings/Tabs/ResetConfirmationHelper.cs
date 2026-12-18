using System;
using Verse;

namespace ASM;

/// <summary>
/// The reset buttons of the kind settings window's header: a reset is asked first, and asked only when there is
/// something to undo — a reset that would change nothing is neither asked about nor made. The asking is the game's
/// own confirmation with a destructive confirm: the buttons, Enter, Esc and the pause are the game's.
/// </summary>
internal static class ResetConfirmationHelper
{
    /// <summary>
    /// Asks before <paramref name="reset"/> — unless there is nothing to undo — and resets only on the confirming.
    /// Returns the asking, for the window it was opened from to close with itself; null when there was nothing to ask about.
    /// </summary>
    public static Dialog_MessageBox? Ask(bool somethingToReset, TaggedString text, Action reset)
    {
        if (!somethingToReset)
        {
            return null;
        }

        var asking = Dialog_MessageBox.CreateConfirmation(text, reset, destructive: true);
        Find.WindowStack.Add(asking);
        return asking;
    }
}
