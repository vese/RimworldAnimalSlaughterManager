using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Text;
using Verse;
using Verse.Sound;

namespace ASM;

/// <summary>
/// Persistent alert shown when any kind has duplicate or contradictory rules in its per-bucket priority lists — on any
/// map of the game: the slaughter goes on all the maps at once. The list behind it is MapKindProblemsHelper's. Clicking
/// goes to the map of the line the click is at — the first of the list, or, with a kind's settings window open, the
/// line after that kind's, the list being a ring — and opens that kind's settings window there. The mod's setting
/// hides the alert at the edge of the screen.
/// </summary>
public class Alert_PriorityRuleProblems : Alert
{
    public Alert_PriorityRuleProblems()
    {
        defaultPriority = AlertPriority.Critical;
    }

    // Reused from ask to ask: the game asks an alert once in its cycle of 24 frames and on every frame of a hover.
    private readonly List<MapKindProblems> problems = [];

    public override AlertReport GetReport()
    {
        // The setting hides the alert only: the report on closing a kind's window is for the player who opens the
        // window, and stays. Not on a map — no maps are left in the game, or the world view (the current map stays
        // behind it, but the player looks at the planet): the alert is not shown, as without a map it never was.
        if (!ASMMod.Settings.showRuleProblemsAlert
            || !MapKindProblemsHelper.IsMapView(WorldRendererUtility.WorldSelected, Find.CurrentMap))
        {
            return AlertReport.Inactive;
        }

        return MapKindProblemsHelper.GetProblems(Current.Game.Maps, Find.CurrentMap, problems) > 0
            ? AlertReport.Active
            : AlertReport.Inactive;
    }

    public override string GetLabel() => ASMKeys.AlertConditionLabel.Translate();

    public override TaggedString GetExplanation()
    {
        var sb = new StringBuilder();
        sb.AppendLine(ASMKeys.AlertConditionDesc.Translate());
        sb.Append(MapKindProblemsHelper.GetExplanationLines(problems, Find.CurrentMap, MapNameOf));
        return sb.ToString();
    }

    protected override void OnClick() => OpenNextProblemKind(problems);

    /// <summary>
    /// The whole of what the click does (<see cref="OnClick"/>); the checks kit calls it instead of the click, which
    /// only the game can take. Not on a map — as in the report: the click of the frame in which the world has just
    /// been shown does nothing. With the settings window of a kind open — whichever way it was opened —, that window
    /// is closed by the click, not by the player, and without its report (<see cref="Dialog_KindSlaughterSettings.CloseByAlertClick"/>):
    /// the game itself closes the windows of the type being added (<c>WindowStack.Add</c>), the same way — through
    /// <c>TryRemove</c>, with the close sound —, only with the report. Then the click goes to the map of the line
    /// chosen (<see cref="MapKindProblemsHelper.GetNextProblem"/>), as the game does for a jump to another map, and
    /// opens that kind's settings window there. The list is asked anew, not taken from the last report: that one may
    /// be a whole alert cycle old.
    /// </summary>
    public static void OpenNextProblemKind(List<MapKindProblems> problems)
    {
        if (!MapKindProblemsHelper.IsMapView(WorldRendererUtility.WorldSelected, Find.CurrentMap))
        {
            return;
        }

        var stack = Find.WindowStack;
        Dialog_KindSlaughterSettings? open = null;

        // From the top: the kind's window the player sees.
        for (var i = stack.Count - 1; i >= 0; i--)
        {
            if (stack[i] is Dialog_KindSlaughterSettings kindWindow)
            {
                open = kindWindow;
                break;
            }
        }

        var currentMap = Find.CurrentMap;

        // All the maps in the game's order: the order the ring goes round, whatever map is current.
        MapKindProblemsHelper.GetProblems(Current.Game.Maps, null, problems);

        if (problems.Count == 0)
        {
            return;
        }

        var next = MapKindProblemsHelper.GetNextProblem(problems, currentMap, open?.GetSettingsProvider(), open?.GetAnimalDef());

        for (var i = stack.Count - 1; i >= 0; i--)
        {
            if (stack[i] is Dialog_KindSlaughterSettings kindWindow)
            {
                kindWindow.CloseByAlertClick();
            }
        }

        // The game's own switch — what CameraJumper does for a jump to another map: the assignment, then the sound the
        // game plays for a switch of a map made by the player. The main tab that is open stays open — the game reopens it
        // for the new map (MapInterface.Notify_SwitchedMap); the windows of the mod bound to the former map follow on the
        // next frame (MapWindow). The window opened below is made after the switch, so it is bound to the map it is opened on.
        if (next.Map != currentMap)
        {
            Current.Game.CurrentMap = next.Map;
            SoundDefOf.MapSelected.PlayOneShotOnCamera();
        }

        stack.Add(new Dialog_KindSlaughterSettings(next.Settings, next.Kind));
    }

    // The name function as a field, not a method group at the call: the compiler nests a class of its own in this one
    // for a method group, and a type nested in a type that does not load does not load either — the checks kit reads
    // the assembly's types on a stand-in of the game's assembly, which has no RimWorld.Alert.
    private static readonly Func<Map, string> MapNameOf = GetMapName;

    /// <summary>
    /// The map as the player knows it: the name of its parent on the world (the settlement, the caravan, the site); a
    /// map without a parent — the game's own name for it in its log.
    /// </summary>
    private static string GetMapName(Map map) => map.Parent?.LabelCap ?? map.ToString();
}
