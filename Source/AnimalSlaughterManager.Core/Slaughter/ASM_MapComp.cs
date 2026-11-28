using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Per-map settings and state for Animal Slaughter Manager: per-kind settings, individual
/// protection (IndividualProtectionSettings), pregnant slaughter (PregnantSlaughterSettings),
/// global settings. The recomputed slaughter list itself is built
/// by <see cref="SlaughterListBuilder"/> and cached here, replacing the vanilla
/// <see cref="AutoSlaughterManager.AnimalsToSlaughter"/> result when any customization is active.
/// </summary>
public class ASM_MapComp : MapComponent, ISettingsProvider
{
    public Dictionary<ThingDef, KindSettings> kindSettings = new Dictionary<ThingDef, KindSettings>();
    /// <summary>Individually protected pawns — the IndividualProtection feature's own settings.</summary>
    public IndividualProtectionSettings individualProtection = new();
    /// <summary>The pregnant-slaughter feature's own settings (the three-state toggle choices).</summary>
    public PregnantSlaughterSettings pregnantSlaughter = new();

    // Global slaughter settings (General tab) — the counterpart of kindSettings.
    public GlobalSettings globalSettings = new();

    public bool dirty = true;
    public List<Pawn> cachedList = new List<Pawn>();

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
        pregnantSlaughter.ImportVanilla(map.autoSlaughterManager?.configs ?? []);
    }

    public bool AnyCustomization => individualProtection.Any || kindSettings.Values.Any(k => k.Customized) || pregnantSlaughter.Any;

    // True if this kind has per-kind pref overrides or condition lists (differs from the global defaults).
    public bool KindHasCustomPrefs(ThingDef def)
    {
        if (!kindSettings.TryGetValue(def, out var ks))
        {
            return false;
        }
        return !ks.preferenceSettings.Matches(globalSettings.preferenceSettings) || ks.prioritySettings.HasRules;
    }

    public KindSettings GetSettings(ThingDef def)
    {
        if (!kindSettings.TryGetValue(def, out var s))
        {
            s = new KindSettings(globalSettings);
            kindSettings[def] = s;
        }

        return s;
    }

    public GlobalSettings GlobalSettings => globalSettings;

    public IEnumerable<KeyValuePair<ThingDef, KindSettings>> AllKindSettings => kindSettings;


    /// <summary>The full preset: every customized kind's slice.</summary>
    public AllKindsPreset ToPreset()
    {
        var preset = new AllKindsPreset();

        foreach (var kv in kindSettings)
        {
            if (kv.Value.Customized)
            {
                preset.Kinds.Add(kv.Value.ToPreset(kv.Key));
            }
        }

        return preset;
    }

    public void FromPreset(AllKindsPreset preset)
    {
        foreach (var kind in preset.Kinds)
        {
            var def = DefDatabase<ThingDef>.GetNamed(kind.AnimalDefName, false);

            if (def == null)
            {
                continue;
            }

            GetSettings(def).FromPreset(kind);
        }

        MarkDirty();
    }

    public void MarkDirty() => dirty = true;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref kindSettings, "kindSettings", LookMode.Def, LookMode.Deep);
        individualProtection.ExposeData();
        pregnantSlaughter.ExposeData();
        globalSettings.ExposeData();
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            if (kindSettings == null)
            {
                kindSettings = new Dictionary<ThingDef, KindSettings>();
            }

            // Scribe leaves a null value when a KindSettings fails to load (its ExposeData threw
            // or its Class type did not resolve); the kind then gets fresh settings on demand.
            foreach (var def in kindSettings.Where(kv => kv.Value == null).Select(kv => kv.Key).ToList())
            {
                kindSettings.Remove(def);
            }

        }
    }

    /// <summary>Rebuild the cached slaughter list (see <see cref="SlaughterListBuilder"/>).</summary>
    public void Recompute(AutoSlaughterManager mgr)
    {
        cachedList = SlaughterListBuilder.Build(this, mgr);
    }
}
