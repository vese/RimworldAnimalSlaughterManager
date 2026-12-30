using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The mod's per-map component: the root settings (SlaughterSettings) and the cached slaughter list that replaces the
/// vanilla one whenever any of the mod's settings is active or a kind without sexes has a limit of its own
/// (<see cref="SlaughterListBuilder.ReplacesGameList"/>).
/// </summary>
public class ASM_MapComp : MapComponent
{
    /// <summary>
    /// One subscription to the settings tracker for all the maps there are, made when the first component comes to be.
    /// A component must not subscribe itself: the game gives a map no notice when its game is left for another save,
    /// a new game or the main menu — <see cref="Current.Game"/> is only replaced, and <c>MapRemoved</c> comes to a map
    /// that the game removes alone — so a subscribed component, and with it its map (the animals, the things, the
    /// grids), stays reachable from the static event for as long as the game runs. The one handler asks the current
    /// game for its maps and keeps none of them.
    /// </summary>
    static ASM_MapComp()
    {
        SettingsChangeTracker.Changed += MarkMapsDirty;
    }

    /// <summary>The mod's root settings — everything the features own.</summary>
    public SlaughterSettings settings = new();
    public bool dirty = true;
    public List<Pawn> markedForSlaughterPawns = [];

    /// <summary>
    /// The animals whose designation «Release to the wild» is the mod's own — of the kinds set to release their
    /// surplus (surplus-release.md). Not saved, like the slaughter list: the map's first recompute sets them anew.
    /// A designation the player set by hand is not among them.
    /// </summary>
    public List<Pawn> markedForReleasePawns = [];

    private int releaseSyncTicks;

    /// <summary>
    /// The individually protected pawns as the saves before the protection became the game's kept them — in this map's component. Read from the
    /// save (<see cref="ExposeData"/>), handed over to the game's protection once the map is loaded
    /// (<see cref="FinalizeInit"/>); never written, and empty from the load on.
    /// </summary>
    private readonly LegacySavedProtection savedProtection = new();

    public ASM_MapComp(Map map) : base(map)
    {
    }

    /// <summary>
    /// After the map is loaded: the settings learn their map and the records of the save that only repeat the vanilla
    /// pregnant flags are dropped (<see cref="InitSettings"/>); the individual protection a save before the protection
    /// became the game's kept in this component goes to the game's (<see cref="HandOverSavedProtection"/>).
    /// </summary>
    public override void FinalizeInit()
    {
        base.FinalizeInit();
        InitSettings();
        HandOverSavedProtection();
    }

    /// <summary>
    /// The settings learn their map — every line they write to the log names it, the line about a kind whose pregnant
    /// slaughter mode the load changes included — and the records of the save that only repeat the vanilla pregnant flags
    /// are dropped (<see cref="PregnantSlaughterSettings.DropVanillaCopies"/>). Called once the map is loaded
    /// (<see cref="FinalizeInit"/>), and again when the settings are replaced: the stock of a gravship flight becomes
    /// this map's (<see cref="GravshipSettingsStore.Apply"/>), and the settings that arrive know no map.
    /// </summary>
    public void InitSettings()
    {
        settings.map = map;
        settings.HandDownMap();
        settings.pregnantSlaughter.DropVanillaCopies(map.autoSlaughterManager?.configs ?? []);
    }

    /// <summary>
    /// The records of an old save become the game's protection: it is the animal's now, wherever the animal is. One
    /// line of the log names the map and how many records went; nothing to hand over — no line. The records leave this
    /// component for good, so a protection lifted elsewhere does not return when this map is loaded again. The game's
    /// component is missing only outside the game (a table without one): the records then stay where they are.
    /// </summary>
    private void HandOverSavedProtection()
    {
        var protection = IndividualProtectionHelper.Protection;

        if (protection == null)
        {
            return;
        }

        var saved = savedProtection.GetAll();

        if (saved.Count == 0)
        {
            return;
        }

        protection.Adopt(saved);
        LogHelper.Message(map, saved.Count == 1
            ? "1 individually protected animal of this map's save records is carried over to the game's protection — it stays with the animal on any map now."
            : $"{saved.Count} individually protected animals of this map's save records are carried over to the game's protection — it stays with the animals on any map now.");
    }

    /// <summary>
    /// Any change of the mod's settings makes the list of every map of the current game stale; the map gets a new one
    /// at the next request (<see cref="Patch_AutoSlaughter_List"/>). A removed map is not among the game's maps
    /// anymore, and the maps of a game that was left are not asked at all.
    /// </summary>
    private static void MarkMapsDirty()
    {
        foreach (var map in Current.Game?.Maps ?? [])
        {
            map.GetComponent<ASM_MapComp>()?.MarkDirty();
        }
    }

    public void MarkDirty() => dirty = true;

    public override void ExposeData()
    {
        base.ExposeData();
        settings.map = map;
        settings.ExposeData();
        savedProtection.ExposeData();
    }

    /// <summary>Rebuild the cached slaughter list (see <see cref="SlaughterListBuilder"/>) and bring the game's
    /// release designations in line with the release list (ReleaseDesignationHelper.Sync).</summary>
    public void Recompute(AutoSlaughterManager mgr)
    {
        var log = new SlaughterSelectionLog(ASMMod.Settings.enableLogging, map);
        var releaseList = new List<Pawn>();
        markedForSlaughterPawns = SlaughterListBuilder.Build(map.mapPawns.SpawnedColonyAnimals, settings, mgr, log, releaseList);
        markedForReleasePawns = ReleaseDesignationHelper.Sync(map, releaseList, markedForReleasePawns);
    }

    /// <summary>
    /// The slaughter list is asked for by the game's work (Patch_AutoSlaughter_List), but a release designation
    /// must stand before a colonist looks for the work: so a map marked dirty, with a designation of the mod to bring
    /// in line, asks for the list itself every so often — the getter rebuilds and syncs in one place. A clean map
    /// does nothing; the counter is not saved.
    /// </summary>
    public override void MapComponentTick()
    {
        base.MapComponentTick();

        if (!dirty || map.autoSlaughterManager == null || ++releaseSyncTicks < ReleaseDesignationHelper.SyncIntervalTicks)
        {
            return;
        }

        releaseSyncTicks = 0;

        if (ReleaseDesignationHelper.IsInUse(settings, markedForReleasePawns))
        {
            _ = map.autoSlaughterManager.AnimalsToSlaughter;
        }
    }
}
