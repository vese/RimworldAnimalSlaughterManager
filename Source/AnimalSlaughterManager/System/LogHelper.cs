using Verse;

namespace ASM;

/// <summary>
/// The mod's lines in the game's log — messages, warnings and errors alike: every line the mod writes goes through
/// here, so the tag is written in one place. A line about a map names the map right after the mod's tag, the way the
/// game's own log does — by <see cref="Map.ToString"/>: "Map-&lt;id&gt;", "Map-&lt;id&gt;-PlayerHome" for the home map. Every
/// map ticks at once, and a line that does not name its map cannot be told from another map's. A line whose map is
/// not known or that is not about one — preset files, integrations — and settings that belong to no map (a harness's)
/// give none, and the line goes without it.
/// </summary>
public static class LogHelper
{
    /// <summary>The line: the mod's tag, the map's name when there is one, then the text.</summary>
    public static string GetLine(Map? map, string text) => "[ASM] " + (map != null ? map + ": " : "") + text;

    /// <summary>Writes the line to the game's log (Log.Message).</summary>
    public static void Message(Map? map, string text) => Log.Message(GetLine(map, text));

    /// <summary>Writes the line in red (Log.Error).</summary>
    public static void Error(Map? map, string text) => Log.Error(GetLine(map, text));

    /// <summary>Writes the line in red once for the key (Log.ErrorOnce).</summary>
    public static void ErrorOnce(Map? map, string text, int key) => Log.ErrorOnce(GetLine(map, text), key);

    /// <summary>Writes the line in yellow (Log.Warning).</summary>
    public static void Warning(Map? map, string text) => Log.Warning(GetLine(map, text));
}
