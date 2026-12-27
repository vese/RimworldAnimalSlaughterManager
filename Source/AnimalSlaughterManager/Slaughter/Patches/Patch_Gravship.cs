using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ASM;

/// <summary>
/// The gravship flight (Odyssey): the mod's settings of the launch map are taken at the launch and given to the landing
/// map at the landing, as the mode in the mod's settings says (<c>Specs/gravship-settings.md</c>). Two postfixes on the
/// game's own points: the ship is made at the launch (<see cref="GravshipUtility.GenerateGravship"/>); the ship is placed
/// and the game has replaced the map's auto-slaughter limits at the landing
/// (<see cref="GravshipPlacementUtility.PlaceGravshipInMap"/>). Neither touches what the game returns. Without Odyssey the
/// patches are not applied: the types are in the game's assembly all the same, but no ship ever flies.
/// </summary>
public static class Patch_Gravship
{
    [HarmonyPatch(typeof(GravshipUtility), nameof(GravshipUtility.GenerateGravship))]
    public static class GenerateGravship
    {
        [HarmonyPrepare]
        public static bool Prepare() => ModsConfig.OdysseyActive;

        public static void Postfix(Gravship __result, Building_GravEngine engine)
        {
            // No ship — the engine stood on no map: nothing is taken.
            if (__result == null)
            {
                return;
            }

            GravshipSettingsHelper.CaptureFrom(engine.Map);
        }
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
