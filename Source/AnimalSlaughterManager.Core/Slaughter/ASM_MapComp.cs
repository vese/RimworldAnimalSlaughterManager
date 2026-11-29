using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The mod's per-map component: carries the root settings (see <see cref="SlaughterSettings"/>)
/// and the recomputed slaughter list itself — built by <see cref="SlaughterListBuilder"/> and
/// cached here, replacing the vanilla <see cref="AutoSlaughterManager.AnimalsToSlaughter"/>
/// result when any customization is active.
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

    /// <summary>After the whole map is loaded: adopt the vanilla pregnant flags as the mod's own
    /// modes (the vanilla UI may have set them before the mod was installed).</summary>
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
        markedForSlaughterPawns = SlaughterListBuilder.Build(map.mapPawns.SpawnedColonyAnimals, settings, mgr);
    }
}
