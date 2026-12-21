using System;
using System.Collections.Generic;
using System.Text;
using Verse;

namespace ASM;

/// <summary>
/// The list behind the alert on rule problems (Alert_PriorityRuleProblems) and its text: the kinds with problems, map by
/// map, over all the maps of the game — the slaughter goes on all of them at once, and a problem on another map would
/// not be seen until the player comes there. Works over what it is given: the maps and the current map come as
/// arguments, the name of a map as a function, so the list and the text are read without the game.
/// </summary>
public static class MapKindProblemsHelper
{
    /// <summary>
    /// Whether the alert is asked at all — for its report and for a click: only on a map. Without a current map (no maps are
    /// left in the game) and in the world view (<paramref name="worldSelected"/> — the game's WorldRendererUtility.WorldSelected)
    /// it is not: the current map stays behind the world view, but the player looks at the planet, not at a map.
    /// </summary>
    public static bool IsMapView(bool worldSelected, Map? currentMap) => currentMap != null && !worldSelected;

    /// <summary>
    /// The kinds with problems on the game's maps, into <paramref name="buffer"/> (cleared first — the alert reuses one
    /// buffer from ask to ask); returns how many lines there are. The current map comes first when it has problems —
    /// the player is on it —, then the other maps in the game's order; on a map the kinds go in the order of the map's
    /// kind settings. The number of a kind's problems is its number across the buckets (KindPrioritySettings.CountProblems),
    /// as the alert has always counted it. Nothing is allocated once the buffer has grown.
    /// </summary>
    public static int GetProblems(IReadOnlyList<Map> maps, Map? currentMap, List<MapKindProblems> buffer)
    {
        buffer.Clear();

        if (currentMap != null)
        {
            AppendOfMap(currentMap, buffer);
        }

        for (var i = 0; i < maps.Count; i++)
        {
            if (maps[i] != currentMap)
            {
                AppendOfMap(maps[i], buffer);
            }
        }

        return buffer.Count;
    }

    /// <summary>
    /// The line of <paramref name="problems"/> the click on the alert goes to. The list is to be all the maps in the
    /// game's order (<see cref="GetProblems"/> without a current map): that order is a ring over every kind with
    /// problems on every map, whatever map the player is on. With the settings window of a kind open
    /// (<paramref name="openSettings"/> and <paramref name="openKind"/>) — the line after that kind's, the last
    /// followed by the first. With no kind's window open, or with the window of a kind that has no problems now: the
    /// first line of the current map's, else the first line of all — as the click always went. The list being empty,
    /// the answer is a default line: nothing to go to.
    /// </summary>
    public static MapKindProblems GetNextProblem(IReadOnlyList<MapKindProblems> problems, Map? currentMap,
        ISettingsProvider? openSettings, ThingDef? openKind)
    {
        var at = -1;

        if (openSettings != null && openKind != null)
        {
            for (var i = 0; i < problems.Count; i++)
            {
                if (problems[i].Settings == openSettings && problems[i].Kind == openKind)
                {
                    at = i;
                    break;
                }
            }
        }

        if (at >= 0)
        {
            return problems[(at + 1) % problems.Count];
        }

        for (var i = 0; i < problems.Count; i++)
        {
            if (problems[i].Map == currentMap)
            {
                return problems[i];
            }
        }

        return problems.Count > 0 ? problems[0] : default;
    }

    private static void AppendOfMap(Map map, List<MapKindProblems> buffer)
    {
        var settings = map.GetComponent<ASM_MapComp>()?.settings;

        if (settings == null)
        {
            return;
        }

        foreach (var kv in settings.kindSettings)
        {
            var count = kv.Value.prioritySettings.CountProblems(kv.Key);

            if (count > 0)
            {
                buffer.Add(new MapKindProblems { Map = map, Settings = settings, Kind = kv.Key, Count = count });
            }
        }
    }

    /// <summary>
    /// The lines of the alert's explanation after its first one — the list, each line ended with a newline. One map with
    /// problems and it is the current one: the kinds alone, two spaces in, on one line through a comma. Otherwise
    /// map by map, in the list's order: the map's name (<paramref name="mapName"/>) with a colon, and under it, four
    /// spaces in, the kinds of that map through a comma.
    /// </summary>
    public static string GetExplanationLines(IReadOnlyList<MapKindProblems> problems, Map? currentMap, Func<Map, string> mapName)
    {
        var sb = new StringBuilder();

        if (IsOnCurrentMapOnly(problems, currentMap))
        {
            AppendKinds(sb, problems, 0, problems.Count, "  ");
            return sb.ToString();
        }

        for (var i = 0; i < problems.Count; )
        {
            var map = problems[i].Map;
            var end = i;

            while (end < problems.Count && problems[end].Map == map)
            {
                end++;
            }

            sb.Append("  ").Append(mapName(map)).AppendLine(":");
            AppendKinds(sb, problems, i, end, "    ");
            i = end;
        }

        return sb.ToString();
    }

    private static bool IsOnCurrentMapOnly(IReadOnlyList<MapKindProblems> problems, Map? currentMap)
    {
        if (currentMap == null || problems.Count == 0)
        {
            return false;
        }

        for (var i = 0; i < problems.Count; i++)
        {
            if (problems[i].Map != currentMap)
            {
                return false;
            }
        }

        return true;
    }

    // The kinds from start up to end — one map's, or the whole list when it is the current map's alone.
    private static void AppendKinds(StringBuilder sb, IReadOnlyList<MapKindProblems> problems, int start, int end, string indent)
    {
        sb.Append(indent);

        for (var i = start; i < end; i++)
        {
            if (i > start)
            {
                sb.Append(", ");
            }

            sb.Append(problems[i].Kind.LabelCap).Append(" (").Append(problems[i].Count).Append(')');
        }

        sb.AppendLine();
    }
}
