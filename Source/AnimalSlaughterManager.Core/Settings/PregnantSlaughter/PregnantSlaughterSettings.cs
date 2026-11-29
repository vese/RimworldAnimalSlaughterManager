using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The per-kind pregnant-slaughter modes. Exposed inline by ASM_MapComp — the save format of main.</summary>
public class PregnantSlaughterSettings : IExposable
{
    public Dictionary<ThingDef, PregnantSlaughterMode> pregnantModes = [];

    public bool Any => pregnantModes.Count > 0;

    public void Set(ThingDef def, PregnantSlaughterMode mode)
    {
        pregnantModes[def] = mode;
        SettingsChangeTracker.Raise();
    }

    /// <summary>The kind's mode: its explicit choice, otherwise the vanilla allowSlaughterPregnant flag.</summary>
    public PregnantSlaughterMode Resolve(ThingDef def, bool allowSlaughterPregnant) =>
        pregnantModes.TryGetValue(def, out var m) ? m : (allowSlaughterPregnant ? PregnantSlaughterMode.Always : PregnantSlaughterMode.Never);

    /// <summary>
    /// Adopts the vanilla pregnant flags as the modes of the kinds without an explicit choice; called once after the
    /// map loads.
    /// </summary>
    public void ImportVanilla(IEnumerable<AutoSlaughterConfig> configs)
    {
        foreach (var config in configs)
        {
            if (config?.animal == null || pregnantModes.ContainsKey(config.animal))
            {
                continue;
            }

            Set(config.animal, config.allowSlaughterPregnant ? PregnantSlaughterMode.Always : PregnantSlaughterMode.Never);
        }
    }

    public void ExposeData()
    {
        Scribe_Collections.Look(ref pregnantModes, "pregnantModes", LookMode.Def, LookMode.Value);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            pregnantModes ??= [];
        }
    }
}
