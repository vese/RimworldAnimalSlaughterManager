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
    /// <summary>The mod's root settings — everything the features own.</summary>
    public SlaughterSettings settings = new();
    public bool dirty = true;
    public List<Pawn> markedForSlaughterPawns = [];

    public ASM_MapComp(Map map) : base(map)
    {
        SettingsChangeTracker.Changed += MarkDirty;
    }

    public override void MapRemoved()
    {
        base.MapRemoved();
        SettingsChangeTracker.Changed -= MarkDirty;
    }

    /// <summary>
    /// After the map is loaded: the settings learn their map — every line they write to the log names it — and adopt
    /// the vanilla pregnant flags as the mod's own modes.
    /// </summary>
    public override void FinalizeInit()
    {
        base.FinalizeInit();
        settings.map = map;
        settings.HandDownMap();
        settings.pregnantSlaughter.ImportVanilla(map.autoSlaughterManager?.configs ?? []);
    }

    public void MarkDirty() => dirty = true;

    public override void ExposeData()
    {
        base.ExposeData();
        settings.map = map;
        settings.ExposeData();
    }

    /// <summary>Rebuild the cached slaughter list (see <see cref="SlaughterListBuilder"/>).</summary>
    public void Recompute(AutoSlaughterManager mgr)
    {
        var log = new SlaughterSelectionLog(ASMMod.Settings.enableLogging, map);
        markedForSlaughterPawns = SlaughterListBuilder.Build(map.mapPawns.SpawnedColonyAnimals, settings, mgr, log);
    }
}
