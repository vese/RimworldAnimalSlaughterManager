using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The mod's per-map component: the root settings (SlaughterSettings) and the cached slaughter list that replaces the
/// vanilla one when any customization is active.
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

    /// <summary>After the map is loaded: adopt the vanilla pregnant flags as the mod's own modes.</summary>
    public override void FinalizeInit()
    {
        base.FinalizeInit();
        settings.pregnantSlaughter.ImportVanilla(map.autoSlaughterManager?.configs ?? []);
    }

    public void MarkDirty() => dirty = true;

    public override void ExposeData()
    {
        base.ExposeData();
        settings.ExposeData();
    }

    /// <summary>Rebuild the cached slaughter list (see <see cref="SlaughterListBuilder"/>).</summary>
    public void Recompute(AutoSlaughterManager mgr)
    {
        var log = ASMMod.Settings.enableLogging ? new SlaughterSelectionLog() : SlaughterSelectionLog.None;
        markedForSlaughterPawns = SlaughterListBuilder.Build(map.mapPawns.SpawnedColonyAnimals, settings, mgr, log);
    }
}
