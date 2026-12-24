using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using LudeonTK;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Developer actions for the in-game check of the alert on the rule problems of the kinds and of the click on it
/// (Checks/lua/alert-click.lua). The check reads the state of the game: the bridge can neither click the alert, nor open
/// the settings window of a kind, nor write the settings of a map. "Log rule problems state" writes the state as two lines
/// of the log: the current map, the settings window of a kind on the stack (its place in the alert's list and the map whose
/// settings it shows), whether the report window is up, how many preset windows are up, whether the report of the alert is
/// active; then how many messages the game holds live. "Rule problems alert check: seed" puts two identical rules into the
/// first list of two kinds of the current map - a duplicate is a problem, and the alert's list gets two lines on the map -,
/// keeping what the lists held once per map; "…: restore" puts the lists back on every map where they were kept.
/// "…: click" is the alert's own step, "…: switch map" the game's own switch of a map, "…: open kind window" what the
/// manager's row does, "…: open kind presets" the window of the kind's presets. Developer menu: ASM; a developer action
/// only - nothing of the player's interface, and nothing runs but from the menu. The actions are at hand on any map the
/// game is played on. What "seed" kept lives in the memory of the running game only - a save does not carry it: a save
/// written between "seed" and "restore" carries the duplicates away, and after a load "restore" has nothing to put back
/// and answers "state nothing saved" on every map. For a developer action that is enough: the check runs within one game.
/// </summary>
internal static class PriorityRuleProblemsDebugActions
{
    private const string Tag = "alert-check: ";

    /// <summary>The lists of one kind of a map as they were before "seed": one per bucket of the kind, in the buckets' order.</summary>
    private sealed class KindLists
    {
        public readonly ThingDef Kind;
        public readonly List<List<BasePriorityRule>> Lists = new();

        public KindLists(ThingDef kind, SlaughterSettings settings)
        {
            Kind = kind;
            var priority = settings.GetKindSettings(kind).prioritySettings;
            var buckets = KindPrioritySettings.GetBuckets(kind);

            for (var i = 0; i < buckets.Count; i++)
            {
                Lists.Add(new List<BasePriorityRule>(priority.Get(buckets[i])));
            }
        }
    }

    /// <summary>What "seed" changed on a map, as it was before: the lists of the two kinds of the ring.</summary>
    private sealed class MapState
    {
        public readonly List<KindLists> Kinds = new();
    }

    // One per map, for as long as the map lives: nothing of a map that is gone is held.
    private static readonly ConditionalWeakTable<Map, MapState> States = new();

    [DebugAction("ASM", "Log rule problems state", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void LogState()
    {
        var maps = Current.Game.Maps;
        var stack = Find.WindowStack;
        var open = GetOpenKindWindow();
        var line = new StringBuilder(Tag).Append("map ").Append(maps.IndexOf(Find.CurrentMap)).Append(" | window ");

        if (open == null)
        {
            line.Append("none");
        }
        else
        {
            line.Append(GetPlace(open, maps));
        }

        line.Append(" | report ").Append(GetReportCount() > 0 ? 1 : 0)
            .Append(" | presets ").Append(GetPresetCount())
            .Append(" | alert ").Append(new Alert_PriorityRuleProblems().GetReport().active ? "active" : "inactive");

        LogHelper.Message(null, line.ToString());
        LogHelper.Message(null, Tag + "messages: " + GetLiveMessageCount());
    }

    [DebugAction("ASM", "Rule problems alert check: seed", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void Seed()
    {
        var map = Find.CurrentMap;

        if (map == null)
        {
            LogHelper.Message(null, Tag + "seed: refused - no current map");
            return;
        }

        if (States.TryGetValue(map, out _))
        {
            LogHelper.Message(null, Tag + "seed: refused - seeded already");
            return;
        }

        var settings = map.GetComponent<ASM_MapComp>()?.settings;

        if (settings == null)
        {
            LogHelper.Message(null, Tag + "seed: refused - no settings on the map");
            return;
        }

        var cow = ThingDefOf.Cow;
        var chicken = ThingDefOf.Chicken;

        // The other kinds of the map are to be without problems: the ring of the check is the two kinds alone, and a line of
        // another kind would move the places in it. Asked before anything on the map is changed.
        var other = 0;

        foreach (var kv in settings.kindSettings)
        {
            if (kv.Key != cow && kv.Key != chicken)
            {
                other += kv.Value.prioritySettings.CountProblems(kv.Key);
            }
        }

        if (other > 0)
        {
            LogHelper.Message(null, Tag + "seed: refused - other " + other);
            return;
        }

        // What the lists held, once per map: restore puts it back and forgets it.
        var state = new MapState();
        state.Kinds.Add(new KindLists(cow, settings));
        state.Kinds.Add(new KindLists(chicken, settings));
        States.Add(map, state);

        AddDuplicate(settings, cow);
        AddDuplicate(settings, chicken);
        SettingsChangeTracker.Raise();

        // Read back through the same count the alert's list is made by, not from what was written.
        LogHelper.Message(null, Tag + "seed: map " + Current.Game.Maps.IndexOf(map)
            + " | ring Cow " + settings.GetKindSettings(cow).prioritySettings.CountProblems(cow)
            + ", Chicken " + settings.GetKindSettings(chicken).prioritySettings.CountProblems(chicken)
            + " | other " + other);
    }

    [DebugAction("ASM", "Rule problems alert check: switch map", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void SwitchMap()
    {
        var maps = Current.Game.Maps;

        if (maps.Count < 2)
        {
            LogHelper.Message(null, Tag + "switch: one map only");
            return;
        }

        // The assignment the click makes for a jump to another map (Alert_PriorityRuleProblems.OpenNextProblemKind), without
        // the sound: the sound is the click's, not the switch's. The next map of the game's order, the last followed by the first.
        var next = maps[(maps.IndexOf(Find.CurrentMap) + 1) % maps.Count];
        Current.Game.CurrentMap = next;
        LogHelper.Message(null, Tag + "switch: map " + maps.IndexOf(next));
    }

    [DebugAction("ASM", "Rule problems alert check: click", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void Click()
    {
        // The whole of what the click does: the list is asked anew inside the step, the buffer is a fresh one.
        Alert_PriorityRuleProblems.OpenNextProblemKind(new List<MapKindProblems>());
        LogHelper.Message(null, Tag + "click: done");
    }

    [DebugAction("ASM", "Rule problems alert check: open kind window", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void OpenKindWindow()
    {
        var maps = Current.Game.Maps;
        var map = Find.CurrentMap;
        var buffer = new List<MapKindProblems>();
        MapKindProblemsHelper.GetProblems(maps, map, buffer);

        // The last line of the current map in the list the click goes by (the current map's lines stand first in it).
        var last = -1;

        for (var i = 0; i < buffer.Count; i++)
        {
            if (buffer[i].Map == map)
            {
                last = i;
            }
        }

        if (last < 0)
        {
            LogHelper.Message(null, Tag + "open: no problems on the current map");
            return;
        }

        // As the row of the slaughter manager opens it (SlaughterTableRow): the same constructor.
        Find.WindowStack.Add(new Dialog_KindSlaughterSettings(buffer[last].Settings, buffer[last].Kind));
        LogHelper.Message(null, Tag + "open: line " + (last + 1) + " on map " + maps.IndexOf(map));
    }

    [DebugAction("ASM", "Rule problems alert check: open kind presets", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void OpenKindPresets()
    {
        var open = GetOpenKindWindow();

        if (open == null)
        {
            LogHelper.Message(null, Tag + "presets: refused - no kind window on the stack");
            return;
        }

        // As the tab of the priorities opens it (KindSlaughterPrioritiesTab): the same constructor, the kind of the window the player sees.
        var kind = open.GetAnimalDef();
        Find.WindowStack.Add(new Dialog_KindSettingsPresetBrowser(kind, open.GetSettingsProvider().GetKindSettings(kind)));
        LogHelper.Message(null, Tag + "presets: " + GetPresetCount() + " on the stack");
    }

    [DebugAction("ASM", "Rule problems alert check: restore", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void Restore()
    {
        var maps = Current.Game.Maps;
        var at = new StringBuilder();
        var restored = false;

        for (var i = 0; i < maps.Count; i++)
        {
            if (!States.TryGetValue(maps[i], out var state))
            {
                continue;
            }

            var settings = maps[i].GetComponent<ASM_MapComp>()?.settings;

            if (settings != null)
            {
                foreach (var saved in state.Kinds)
                {
                    var priority = settings.GetKindSettings(saved.Kind).prioritySettings;
                    var buckets = KindPrioritySettings.GetBuckets(saved.Kind);

                    for (var b = 0; b < buckets.Count && b < saved.Lists.Count; b++)
                    {
                        priority.ReplaceAll(buckets[b], saved.Lists[b]);
                    }
                }

                SettingsChangeTracker.Raise();
            }

            // Forgotten whatever became of the settings: a state is kept once, and the map is left alone from now on.
            States.Remove(maps[i]);
            restored = true;
            at.Append(" | map ").Append(i);
        }

        LogHelper.Message(null, Tag + "restore: " + (restored ? "state restored" + at : "state nothing saved"));
    }

    /// <summary>The settings window of a kind the player sees: the topmost one on the stack, as the click finds it.</summary>
    private static Dialog_KindSlaughterSettings? GetOpenKindWindow()
    {
        var stack = Find.WindowStack;

        for (var i = stack.Count - 1; i >= 0; i--)
        {
            if (stack[i] is Dialog_KindSlaughterSettings kindWindow)
            {
                return kindWindow;
            }
        }

        return null;
    }

    /// <summary>
    /// The window's place for the line of the state: "line k on map m" - k the place (from 1) of the pair of its settings and
    /// its kind in the alert's list over all the maps, m the number of its map in the game's order; "line 0 on map m" when
    /// the kind has no problems now and the list has no such line.
    /// </summary>
    private static string GetPlace(Dialog_KindSlaughterSettings window, List<Map> maps)
    {
        var provider = window.GetSettingsProvider();
        var kind = window.GetAnimalDef();
        var buffer = new List<MapKindProblems>();
        MapKindProblemsHelper.GetProblems(maps, null, buffer);

        for (var i = 0; i < buffer.Count; i++)
        {
            if (buffer[i].Settings == provider && buffer[i].Kind == kind)
            {
                return "line " + (i + 1) + " on map " + maps.IndexOf(buffer[i].Map);
            }
        }

        for (var i = 0; i < maps.Count; i++)
        {
            if (maps[i].GetComponent<ASM_MapComp>()?.settings == provider)
            {
                return "line 0 on map " + i;
            }
        }

        return "line 0 on map -1";
    }

    /// <summary>The report windows on the stack - what the closing of a kind's settings window opens (Dialog_MessageBox).</summary>
    private static int GetReportCount()
    {
        var stack = Find.WindowStack;
        var count = 0;

        for (var i = 0; i < stack.Count; i++)
        {
            if (stack[i] is Dialog_MessageBox)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>The preset windows on the stack that go with the settings window of a kind: as its closing counts them (Dialog_KindSlaughterSettings.PreClose).</summary>
    private static int GetPresetCount()
    {
        var stack = Find.WindowStack;
        var count = 0;

        for (var i = 0; i < stack.Count; i++)
        {
            if (stack[i] is Dialog_PresetBrowser and not Dialog_SettingsPresetBrowser)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// How many messages the game holds live, as text for the line of the state. The game keeps them in a private list
    /// (Verse.Messages.liveMessages; a message lives about 13 s) and tells their number to nobody: read by reflection - a
    /// developer action's business only. "unknown" when the list is not found.
    /// </summary>
    private static string GetLiveMessageCount()
    {
        var list = typeof(Messages).GetField("liveMessages", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as ICollection;

        return list != null ? list.Count.ToString() : "unknown";
    }

    // Two rules of a kind alike in its first list: each of the two is a duplicate of the other - a problem on every rule of
    // the pair, so the kind reads 2 by CountProblems. A rule with no def: one for every bucket and every kind.
    private static void AddDuplicate(SlaughterSettings settings, ThingDef kind)
    {
        var priority = settings.GetKindSettings(kind).prioritySettings;
        var bucket = KindPrioritySettings.GetBuckets(kind)[0];
        priority.Add(bucket, new BondPriorityRule());
        priority.Add(bucket, new BondPriorityRule());
    }
}
