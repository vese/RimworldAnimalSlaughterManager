using Verse;

namespace ASM;

/// <summary>
/// A window that shows the settings of one map: the map that was current when the window opened — every window of
/// the mod's settings opens from the interface of the current map. The window closes by itself as soon as its map
/// stops being the current one (the player switched to another map, or the map was removed and the game made
/// another one current): left open, it would show the settings of a map the player is no longer on. The game has
/// no event for the switch (<c>Game.CurrentMap</c> calls <c>Find.MapUI.Notify_SwitchedMap()</c> itself), so the
/// windows are checked once a frame before anything is drawn, as vanilla's <c>Dialog_Search</c> does
/// (<c>ShouldClose</c>).
/// </summary>
public abstract class MapWindow : Window
{
    /// <summary>The map whose settings the window shows.</summary>
    protected Map Map { get; } = Find.CurrentMap;

    /// <summary>
    /// True while the window is closing because its map stopped being the current one — not by the player. What
    /// <see cref="PreClose"/> does for the player's own closing (a report, a confirmation) is skipped then.
    /// </summary>
    protected bool IsClosedByMapChange { get; private set; }

    /// <summary>True when the window's map is no longer the current one: the window must close.</summary>
    private bool IsLeftBehind => Find.CurrentMap != Map;

    public override void WindowUpdate()
    {
        base.WindowUpdate();

        // Every window left behind closes in this one pass: closed one by one from inside the stack's own loop
        // (it walks the live list), the window after a closed one skips its update and stays a frame longer.
        var stack = Find.WindowStack;

        // Backwards: a closed window shifts only the windows already passed.
        for (var i = stack.Count - 1; i >= 0; i--)
        {
            if (stack[i] is MapWindow { IsLeftBehind: true } window)
            {
                window.IsClosedByMapChange = true;
                window.Close(doCloseSound: false);
            }
        }
    }
}
