using System;
using Verse;

namespace ASM;

/// <summary>
/// The reset buttons of the kind settings window's header and of the mod's settings window: a reset is asked
/// first, and asked only when there is
/// something to undo — a reset that would change nothing is neither asked about nor made. The asking is the game's
/// own confirmation with a destructive confirm: the buttons, Enter, Esc and the pause are the game's.
/// </summary>
internal static class ResetConfirmationHelper
{
    /// <summary>Asks before <paramref name="reset"/> — unless there is nothing to undo — and resets only on the confirming.</summary>
    public static void Ask(bool somethingToReset, TaggedString text, Action reset)
    {
        if (!somethingToReset)
        {
            return;
        }

        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, reset, destructive: true));
    }
}
