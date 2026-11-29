using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The per-kind pregnant-slaughter modes (Never / Defer / Always): the three-state
/// toggle's explicit choices. Exposed inline by ASM_MapComp — the dictionary stays a direct
/// child of the comp node, keeping the save format of the old saves (where it lived on the
/// comp itself).</summary>
public class PregnantSlaughterSettings : IExposable
{
    public Dictionary<ThingDef, PregnantSlaughterMode> pregnantModes = [];

    public bool Any => pregnantModes.Count > 0;

    public void Set(ThingDef def, PregnantSlaughterMode mode)
    {
        pregnantModes[def] = mode;
        SettingsChangeTracker.Raise();
    }

    /// <summary>The kind's mode: an explicit per-kind choice, otherwise fall back to the
    /// vanilla allowSlaughterPregnant flag (kinds configured in the vanilla window after the
    /// last load are not imported yet).</summary>
    public PregnantSlaughterMode Resolve(ThingDef def, bool allowSlaughterPregnant) =>
        pregnantModes.TryGetValue(def, out var m) ? m : (allowSlaughterPregnant ? PregnantSlaughterMode.Always : PregnantSlaughterMode.Never);

    /// <summary>Adopts the vanilla pregnant flags of the loaded configs as the mod's own
    /// modes (a kind with an explicit choice keeps it). Called once after the map loads, so
    /// the mod's toggle reflects what the vanilla setting was; changes through the mod's
    /// toggle write the vanilla flag back (the row's toggle does).</summary>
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
