using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The mod's root per-map settings: the per-kind settings, the pregnant slaughter and the global settings. Exposed
/// inline by ASM_MapComp — every child stays a direct child of the comp node, the save format of main. The individual
/// protection is not among them: it is the animal's, kept by the game (ASM_GameComp), wherever the animal goes. An
/// <see cref="IExposable"/> all the same: the stock of a gravship flight is these settings as a deep node of the game's
/// component (<see cref="GravshipSettingsStore"/>), and the game's Scribe takes a deep node of an IExposable only.
/// </summary>
public class SlaughterSettings : ISettingsProvider, IExposable
{
    public Dictionary<ThingDef, KindSettings> kindSettings = [];

    /// <summary>The per-kind pregnant-slaughter modes.</summary>
    public PregnantSlaughterSettings pregnantSlaughter = new();

    /// <summary>The global settings (the General tab).</summary>
    public GlobalSettings globalSettings = new();

    /// <summary>
    /// The map whose settings these are, when they are a map's: every line the settings write to the log about what
    /// they read or took from a preset names it (LogHelper). ASM_MapComp gives it — before it reads the settings and
    /// once the map is loaded — and it is handed down to every setting that writes such a line (HandDownMap). Not
    /// saved; null for settings that belong to no map, a harness's.
    /// </summary>
    public Map? map;

    public GlobalSettings GlobalSettings => globalSettings;

    /// <summary>Every configured kind with its settings.</summary>
    public Dictionary<ThingDef, KindSettings> AllKindSettings => kindSettings;

    // The global preferences count too: a kind without settings of its own follows them.
    // An individually protected animal on the map is not a setting of the map's: SlaughterListBuilder.ReplacesGameList asks the game's protection itself.
    public bool AnyCustomization => globalSettings.preferenceSettings.Customized || kindSettings.Values.Any(k => k.Customized) || pregnantSlaughter.Any;

    // True if this kind has its own preferences or priority rules, differing from the global defaults — the
    // preferences by the kind's buckets alone, the two of a kind without sexes among them.
    public bool KindHasCustomPreferenceSettings(ThingDef def)
    {
        if (!kindSettings.TryGetValue(def, out var ks))
        {
            return false;
        }

        return !ks.preferenceSettings.Matches(globalSettings.preferenceSettings, def) || ks.prioritySettings.HasRules;
    }

    public KindSettings GetKindSettings(ThingDef def)
    {
        // A kind whose settings did not read is in the dictionary as null until the post-load pass drops it: asked for
        // before that, it gets its fresh settings at once, the map included (HandDownMap).
        if (!kindSettings.TryGetValue(def, out var s) || s == null)
        {
            s = new KindSettings(globalSettings);
            s.HandDownMap(map);
            kindSettings[def] = s;
        }

        return s;
    }

    /// <summary>
    /// Gives the map to every setting that names it in the log: the map's directions and every kind's lists,
    /// directions and special rules (KindSettings.HandDownMap), and the pregnant slaughter modes — what a load drops
    /// of them (PregnantSlaughterSettings.DropVanillaCopies). Called once the settings are read — the kinds' settings
    /// are Scribe's to make, and the post-load passes that write the lines may come in any order; a kind's settings
    /// made later are given the map as they are made (GetKindSettings, KindSettings.HandDownMap). A kind whose settings
    /// did not read Scribe leaves as null in the dictionary, from the reading pass until the post-load pass drops it
    /// (ExposeData): there is nothing to give the map to, and no fault — the kind gets fresh settings, with the map, on
    /// demand.
    /// </summary>
    public void HandDownMap()
    {
        globalSettings.preferenceSettings.map = map;
        pregnantSlaughter.map = map;

        // A save that lacks the dictionary's node leaves it null until the post-load pass makes it a list.
        if (kindSettings != null)
        {
            foreach (var kind in kindSettings.Values)
            {
                kind?.HandDownMap(map);
            }
        }
    }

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

            GetKindSettings(def).FromPreset(kind, def);
        }

        SettingsChangeTracker.Raise();
    }

    public void ExposeData()
    {
        Scribe_Collections.Look(ref kindSettings, "kindSettings", LookMode.Def, LookMode.Deep);
        pregnantSlaughter.ExposeData();
        globalSettings.ExposeData();

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            kindSettings ??= [];
            HandDownMap();

            // Scribe leaves a null value when a KindSettings fails to load (its ExposeData threw
            // or its Class type did not resolve); the kind then gets fresh settings on demand.
            foreach (var def in kindSettings.Where(kv => kv.Value == null).Select(kv => kv.Key).ToList())
            {
                kindSettings.Remove(def);
            }

            // What the kinds are is known only here, so every kind's lists and directions are brought to its buckets
            // and its special rules' scopes to its animals now (KindSettings.AfterLoad). The post-load passes of the
            // settings themselves may still be ahead — they come in no order — so none of it waits for them. The map's
            // directions too: a save written before the kinds without sexes had directions of their own kept them on
            // the females'.
            globalSettings.preferenceSettings.FitBuckets(null);

            foreach (var pair in kindSettings)
            {
                pair.Value.AfterLoad(pair.Key);
            }
        }

        HandDownMap();
    }
}
