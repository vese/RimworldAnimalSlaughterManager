using System;
using Verse;

namespace ASM;

/// <summary>
/// The stock of the gravship flight of the game being played — taken from the launch map at the launch and given to the
/// landing map at the landing; the patches of <c>Patch_Gravship</c> only name the maps and follow the game's order. The
/// launch is three steps around the game's making of the ship (<c>GravshipUtility.GenerateGravship</c>): the stock is
/// taken before the method (<see cref="TakeStock"/>) — while the engine still stands on its map; by the time the method
/// returns, the ship's things are taken off it, and the engine's <c>Map</c> is null — and is then marked as not yet the
/// flight's; it is the flight's only after the postfix that saw the ship (<see cref="KeepOrDropStock"/>); unless that
/// postfix kept it, the finalizer drops it (<see cref="DropStock"/>) — whether the method threw, was cut by another
/// patch or returned no ship. The store is looked up in the current game at every ask, as the individual protection is
/// (<see cref="IndividualProtectionHelper"/>): the game is replaced without telling anyone. Outside a game there is none,
/// and a map without the mod's component gives nothing — no fault either way.
/// </summary>
public static class GravshipSettingsHelper
{
    /// <summary>The stock of the game being played; null outside a game.</summary>
    public static GravshipSettingsStore? Stock => Current.Game?.GetComponent<ASM_GameComp>()?.gravshipSettings;

    /// <summary>A stock was taken for a launch, and the postfix of the launch has not seen the ship of it yet: while
    /// this stands, the finalizer of the launch drops the stock. It lives between the prefix and the finalizer of one
    /// call and is not saved.</summary>
    private static bool stockUnconfirmed;

    /// <summary>Before the game makes the ship (a prefix of GenerateGravship): the launch map's slaughter settings are
    /// taken as the stock, whatever the mode is — the last moment the launch map is known from the engine — and the stock
    /// is marked as not yet the flight's.</summary>
    public static void TakeStock(Map? launchMap)
    {
        CaptureFrom(launchMap);
        stockUnconfirmed = true;
    }

    /// <summary>After the game made the ship (a postfix of GenerateGravship): the stock is the flight's when the ship is
    /// there; without one — the engine stood on no map, or Odyssey is off — the stock is dropped, so that the next flight
    /// of another map does not inherit it. Either way the mark is gone: the finalizer has nothing to drop.</summary>
    public static void KeepOrDropStock(bool shipMade)
    {
        stockUnconfirmed = false;

        if (!shipMade)
        {
            Stock?.Clear();
        }
    }

    /// <summary>The launch ended without its postfix seeing the ship (the finalizer of GenerateGravship — whether the
    /// method threw, was cut by another patch's prefix or returned no ship): the stock taken for it is dropped, unless
    /// the postfix kept it.</summary>
    public static void DropStock()
    {
        if (!stockUnconfirmed)
        {
            return;
        }

        stockUnconfirmed = false;
        Stock?.Clear();
    }

    /// <summary>Takes a launch map's slaughter settings as the stock, whatever the mode is; a map without the mod's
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
