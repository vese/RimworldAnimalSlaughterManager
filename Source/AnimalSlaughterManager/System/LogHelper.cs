using Verse;

namespace ASM;

/// <summary>
/// The mod's lines in the game's log. A line about a map names the map right after the mod's tag, the way the game's
/// own log does — by <see cref="Map.ToString"/>: "Map-&lt;id&gt;", "Map-&lt;id&gt;-PlayerHome" for the home map. Every
/// map ticks at once, and a line that does not name its map cannot be told from another map's. Settings that belong to
/// no map — a harness's — give none, and the line goes without it.
/// </summary>
public static class LogHelper
{
    /// <summary>The line: the mod's tag, the map's name when there is one, then the text.</summary>
    public static string GetLine(Map? map, string text) => "[ASM] " + (map != null ? map + ": " : "") + text;

    /// <summary>Writes the line to the game's log (Log.Message).</summary>
    public static void Message(Map? map, string text) => Log.Message(GetLine(map, text));
}
