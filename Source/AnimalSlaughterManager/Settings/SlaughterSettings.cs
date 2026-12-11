using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The mod's root per-map settings: the per-kind settings, individual protection, the pregnant slaughter and the global
/// settings. Exposed inline by ASM_MapComp — every child stays a direct child of the comp node, the save format of
/// main.
/// </summary>
public class SlaughterSettings : ISettingsProvider
{
    public Dictionary<ThingDef, KindSettings> kindSettings = [];

    /// <summary>Individually protected pawns.</summary>
    public IndividualProtectionSettings individualProtection = new();

    /// <summary>The per-kind pregnant-slaughter modes.</summary>
    public PregnantSlaughterSettings pregnantSlaughter = new();

    /// <summary>The global settings (the General tab).</summary>
    public GlobalSettings globalSettings = new();

    public GlobalSettings GlobalSettings => globalSettings;

    /// <summary>Every configured kind with its settings.</summary>
    public Dictionary<ThingDef, KindSettings> AllKindSettings => kindSettings;

    // The global preferences count too: a kind without settings of its own follows them.
    public bool AnyCustomization => individualProtection.Any || globalSettings.preferenceSettings.Customized || kindSettings.Values.Any(k => k.Customized) || pregnantSlaughter.Any;

    // True if this kind has its own preferences or priority rules, differing from the global defaults.
    public bool KindHasCustomPreferenceSettings(ThingDef def)
    {
        if (!kindSettings.TryGetValue(def, out var ks))
        {
            return false;
        }

        return !ks.preferenceSettings.Matches(globalSettings.preferenceSettings) || ks.prioritySettings.HasRules;
    }

    public KindSettings GetKindSettings(ThingDef def)
    {
        if (!kindSettings.TryGetValue(def, out var s))
        {
            s = new KindSettings(globalSettings);
            kindSettings[def] = s;
        }

        return s;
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
        individualProtection.ExposeData();
        pregnantSlaughter.ExposeData();
        globalSettings.ExposeData();

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            kindSettings ??= [];

            // Scribe leaves a null value when a KindSettings fails to load (its ExposeData threw
            // or its Class type did not resolve); the kind then gets fresh settings on demand.
            foreach (var def in kindSettings.Where(kv => kv.Value == null).Select(kv => kv.Key).ToList())
            {
                kindSettings.Remove(def);
            }

            // A scope the kind's animals cannot be in (a sexed scope of a kind without sexes) goes now that the kinds are known.
            foreach (var pair in kindSettings)
            {
                pair.Value.FitScopes(pair.Key);
            }
        }
    }
}
