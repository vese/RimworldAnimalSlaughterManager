using System;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ASM;

/// <summary>
/// The gravship flight (Odyssey): the slaughter settings of the launch map are taken at the launch and given to the landing
/// map at the landing, as the mode in the mod's settings says (<c>Specs/gravship-settings.md</c>). The launch is around
/// the game's making of the ship (<see cref="GravshipUtility.GenerateGravship"/>): the stock is taken before the method —
/// the method takes the engine off its map, and its <c>Map</c> is null after it —; it is the flight's only after the
/// postfix saw the ship, and is dropped when it did not — no ship, a making that broke, a launch cut by another patch. The landing is a postfix on the game's own point: the ship is placed and the
/// game has replaced the map's auto-slaughter limits (<see cref="GravshipPlacementUtility.PlaceGravshipInMap"/>). Nothing
/// touches what the game returns. Without Odyssey the patches are not applied: the types are in the game's assembly all
/// the same, but no ship ever flies.
/// </summary>
public static class Patch_Gravship
{
    [HarmonyPatch(typeof(GravshipUtility), nameof(GravshipUtility.GenerateGravship))]
    public static class GenerateGravship
    {
        [HarmonyPrepare]
        public static bool Prepare() => ModsConfig.OdysseyActive;

        public static void Prefix(Building_GravEngine engine)
        {
            // Before the method: the engine still stands on its launch map here. By the end of the method the ship's
            // things are taken off the map (DeSpawn) and the engine's Map is null — the launch map is known no more.
            GravshipSettingsHelper.TakeStock(engine.Map);
        }

        public static void Postfix(Gravship __result)
        {
            // The ship is there — the stock taken before is the flight's; without one (the engine stood on no map, or
            // Odyssey is off) the stock is dropped.
            GravshipSettingsHelper.KeepOrDropStock(__result != null);
        }

        // The finalizer runs after the method whether it returned, threw or was cut by another patch's prefix: a launch
        // whose postfix saw no ship leaves no stock for the next flight to inherit — the stock is dropped unless the
        // postfix kept it.
        public static void Finalizer() => GravshipSettingsHelper.DropStock();
    }

    [HarmonyPatch(typeof(GravshipPlacementUtility), nameof(GravshipPlacementUtility.PlaceGravshipInMap))]
    public static class PlaceGravshipInMap
    {
        [HarmonyPrepare]
        public static bool Prepare() => ModsConfig.OdysseyActive;

        public static void Postfix(Map map)
        {
            // The controller opens the existing map the player chose to land on before the landing
            // (GravshipUtility.ArriveExistingMap) and closes it after (ResetCutscene, at the end of LandingEnded).
            GravshipSettingsHelper.ApplyTo(map, Find.GravshipController?.landingMap == map);
        }
    }
}
