using Verse;

namespace ASM;

/// <summary>
/// The stock of the gravship flight of the game being played — taken from the launch map at the launch
/// (<see cref="CaptureFrom"/>) and given to the landing map at the landing (<see cref="ApplyTo"/>); the patches of
/// <c>Patch_Gravship</c> only name the maps. The store is looked up in the current game at every ask, as the individual
/// protection is (<see cref="IndividualProtectionHelper"/>): the game is replaced without telling anyone. Outside a game
/// there is none, and a map without the mod's component gives nothing — no fault either way.
/// </summary>
public static class GravshipSettingsHelper
{
    /// <summary>The stock of the game being played; null outside a game.</summary>
    public static GravshipSettingsStore? Stock => Current.Game?.GetComponent<ASM_GameComp>()?.gravshipSettings;

    /// <summary>Takes the launch map's settings as the stock, whatever the mode is; a launch map without the mod's
    /// component leaves no stock.</summary>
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
