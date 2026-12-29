using System;
using System.IO;
using Verse;

namespace ASM;

/// <summary>
/// The stock of the slaughter settings a gravship flight carries: a copy of the launch map's settings, taken at the launch
/// (<see cref="Capture"/>) whatever the mode is, and given to the landing map at the landing as the mode says
/// (<see cref="Apply"/>). Kept by the game's component (<see cref="ASM_GameComp.gravshipSettings"/>): the launch map is
/// not always left — with a gravanchor left behind it stays — but the stock must not point at it, so the stock is a copy
/// and knows no map. No type of Odyssey is named here; the patches of <c>Patch_Gravship</c> hand over the maps.
/// </summary>
public class GravshipSettingsStore : IExposable
{
    /// <summary>The name of the root the stock's tree is written under on its way through a file.</summary>
    private const string SaveElement = "ASM_gravshipSettings";

    /// <summary>The stock — the copy of the launch map's settings; null when there is none.</summary>
    public SlaughterSettings? stock;

    public bool HasStock => stock != null;

    /// <summary>
    /// Takes a copy of the slaughter settings of the launch map, whatever the mode is: the stock is applied by the mode at the
    /// landing, and the mode may be changed in flight. The copy is made by the game's own Scribe — the settings write
    /// their tree to a file of the temporary folder and a new settings reads it back — the road a save takes, so every
    /// part of the copy is a new object, as after a load. A failed taking leaves no stock: a flight without one replaces
    /// nothing (<see cref="Apply"/>), and the launch itself is not the mod's to break.
    /// </summary>
    public void Capture(SlaughterSettings from)
    {
        stock = null;
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            Scribe.saver.InitSaving(path, SaveElement);
            from.ExposeData();
            Scribe.saver.FinalizeSaving();

            var copy = new SlaughterSettings();
            Scribe.loader.InitLoading(path);
            copy.ExposeData();
            // Ends the reading with the passes of every load: the cross references and the post-load inits. The root
            // is registered for the post-load pass by hand — the game registers what its extractor reads, and the
            // settings of a map get the pass as a loaded component; the copy is read directly, so it would not.
            Scribe.loader.initer.RegisterForPostLoadInit(copy);
            Scribe.loader.FinalizeLoading();
            stock = copy;
        }
        catch (Exception ex)
        {
            stock = null;
            Scribe.ForceStop();
            LogHelper.Error(from.map, "The slaughter settings of the map could not be taken for the gravship flight; the flight carries none. " + ex);
        }
        finally
        {
            // A failed pass must not leave Scribe in a mode of its own: the game's next save would refuse to start.
            Scribe.mode = LoadSaveMode.Inactive;

            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // The file of the temporary folder that could not be deleted stays there; it is the system's to remove.
            }
        }
    }

    /// <summary>
    /// Gives the stock to the landing map as the mode says — after the game has placed the ship and replaced the map's
    /// auto-slaughter limits. Without a stock nothing changes in any mode: a ship of an old save, or one that never
    /// launched, replaces nothing. With one: A replaces the settings of any landing map, C — of a new map alone, B — of
    /// none. A replacement is for good — the map's own settings are not kept — and is the stock's last use: the store is
    /// empty after every landing, whatever the mode, so that the next ship without a launch of its own inherits no stock.
    /// Tells whether the settings of the landing map were replaced.
    /// </summary>
    public bool Apply(Map? landingMap, GravshipSettingsMode mode, bool existingMap)
    {
        if (stock == null)
        {
            return false;
        }

        var replace = mode == GravshipSettingsMode.Carry || (mode == GravshipSettingsMode.CarryToNewMap && !existingMap);
        var taken = stock;
        Clear();

        if (!replace)
        {
            return false;
        }

        var comp = landingMap?.GetComponent<ASM_MapComp>();

        if (comp == null)
        {
            return false;
        }

        comp.settings = taken;
        comp.InitSettings();
        comp.MarkDirty();
        return true;
    }

    public void Clear() => stock = null;

    public void ExposeData()
    {
        Scribe_Deep.Look(ref stock, "gravshipSettings");
    }
}
