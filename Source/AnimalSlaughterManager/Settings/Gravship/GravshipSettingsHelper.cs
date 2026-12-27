using System;
using Verse;

namespace ASM;

/// <summary>
/// The stock of the gravship flight of the game being played — taken from the launch map at the launch and given to the
/// landing map at the landing; the patches of <c>Patch_Gravship</c> only name the maps and follow the game's order. The
/// launch is three steps around the game's making of the ship (<c>GravshipUtility.GenerateGravship</c>): the stock is
/// taken before the method (<see cref="BeforeLaunch"/>) — while the engine still stands on its map; by the time the
/// method returns, the ship's things are taken off it, and the engine's <c>Map</c> is null —; it stays only when the
/// ship is there (<see cref="AfterLaunch"/>); a making that broke leaves none (<see cref="LaunchBroke"/>). The store is
/// looked up in the current game at every ask, as the individual protection is (<see cref="IndividualProtectionHelper"/>):
/// the game is replaced without telling anyone. Outside a game there is none, and a map without the mod's component
/// gives nothing — no fault either way.
/// </summary>
public static class GravshipSettingsHelper
{
    /// <summary>The stock of the game being played; null outside a game.</summary>
    public static GravshipSettingsStore? Stock => Current.Game?.GetComponent<ASM_GameComp>()?.gravshipSettings;

    /// <summary>Before the game makes the ship (a prefix of GenerateGravship): the launch map's settings are taken as
    /// the stock, whatever the mode is — the last moment the launch map is known from the engine.</summary>
    public static void BeforeLaunch(Map? launchMap) => CaptureFrom(launchMap);

    /// <summary>After the game made the ship (a postfix of GenerateGravship): the stock stays when the ship is there;
    /// without one — the engine stood on no map, or Odyssey is off — the stock is dropped, so that the next flight of
    /// another map does not inherit it.</summary>
    public static void AfterLaunch(bool shipMade)
    {
        if (!shipMade)
        {
            Stock?.Clear();
        }
    }

    /// <summary>The making of the ship broke (a finalizer of GenerateGravship, whether the method returned or threw
    /// after the prefix): the stock taken before it is dropped for the same reason.</summary>
    public static void LaunchBroke() => Stock?.Clear();

    /// <summary>Takes a launch map's settings as the stock, whatever the mode is; a map without the mod's component
    /// leaves no stock.</summary>
    public static void CaptureFrom(Map? launchMap)
    {
        var store = Stock;
        var comp = launchMap?.GetComponent<ASM_MapComp>();

        if (comp == null)
        {
            store?.Clear();
            return;
        }

        store?.Capture(comp.settings);
    }

    /// <summary>Gives the stock to the landing map as the mode in the mod's settings says. An existing map is the one
    /// the player chose to land on; a new one is made for the landing.</summary>
    public static void ApplyTo(Map? landingMap, bool existingMap) => Stock?.Apply(landingMap, ASMMod.Settings.gravshipSettingsMode, existingMap);
}
