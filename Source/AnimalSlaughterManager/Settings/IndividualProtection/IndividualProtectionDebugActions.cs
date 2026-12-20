using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using RimWorld.Planet;
using Verse;

namespace ASM;

/// <summary>
/// Developer actions for the in-game check of the individual protection (Checks/lua/protection-travel.lua). The gizmo
/// is what the player clicks and what the bridge of the check clicks too; but the bridge cannot read the protection of
/// an animal that has left the maps — there is no gizmo to ask. This action writes the store as the game holds it, one
/// line of the log: how many animals are protected and where each one is. Developer menu: ASM / Log individual
/// protection; a developer action only — nothing of the player's interface.
/// </summary>
internal static class IndividualProtectionDebugActions
{
    [DebugAction("ASM", "Log individual protection", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void LogIndividualProtection()
    {
        if (IndividualProtectionHelper.Protection is not { } protection)
        {
            LogHelper.Message(null, "individually protected: no game");
            return;
        }

        // Every pawn the game holds: those on the maps and those in the world — a caravan's, a transport pod's.
        var pawns = new Dictionary<int, Pawn>();
        Find.Maps.ForEach(map => map.mapPawns.AllPawns.ForEach(pawn => pawns[pawn.thingIDNumber] = pawn));

        foreach (var pawn in Find.WorldPawns.AllPawnsAliveOrDead)
        {
            pawns[pawn.thingIDNumber] = pawn;
        }

        // One line, the same for the same state: "[ASM] individually protected: <count> | <kind> <where> | ..." — the animals
        // in the order of their thing IDs, each with where it is: on a map, in a caravan, off the maps, or gone (no pawn of
        // the game holds that ID anymore — it died or was discarded). A phase of the scenario keeps nothing of the phase
        // before, so the line carries no ID: the bridge of the check compares whole lines.
        var line = new StringBuilder("individually protected: ").Append(protection.protectedPawnIDs.Count);

        foreach (var id in protection.protectedPawnIDs.OrderBy(id => id))
        {
            line.Append(" | ");

            if (!pawns.TryGetValue(id, out var pawn))
            {
                line.Append("gone");
                continue;
            }

            line.Append(pawn.kindDef.defName).Append(
                pawn.Spawned || pawn.MapHeld != null ? " on map" : pawn.GetCaravan() != null ? " in caravan" : " off map");
        }

        LogHelper.Message(null, line.ToString());
    }
}
