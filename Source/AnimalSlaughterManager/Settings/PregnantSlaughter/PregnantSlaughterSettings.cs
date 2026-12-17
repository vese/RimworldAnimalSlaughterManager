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

    /// <summary>
    /// The kind's mode: its explicit choice for as long as the vanilla flag agrees with it — the table writes the two
    /// together (Always — on, Never and Defer — off) — otherwise the vanilla flag's. A flag changed in the vanilla
    /// window or by another mod wins: the last change in either window is the mode
    /// (<see cref="FollowVanilla"/> then makes the record match).
    /// </summary>
    public PregnantSlaughterMode Resolve(ThingDef def, bool allowSlaughterPregnant)
    {
        var vanilla = allowSlaughterPregnant ? PregnantSlaughterMode.Always : PregnantSlaughterMode.Never;
        return pregnantModes.TryGetValue(def, out var mode) && IsWithFlag(mode, allowSlaughterPregnant) ? mode : vanilla;
    }

    /// <summary>
    /// The records the vanilla flags disagree with follow the flags (a Defer is dropped). Called when the game tells
    /// the manager that its configs changed: the checkbox of the vanilla window is one of the flags' writers.
    /// </summary>
    public void FollowVanilla(IEnumerable<AutoSlaughterConfig> configs)
    {
        foreach (var config in configs)
        {
            if (config?.animal == null || !pregnantModes.TryGetValue(config.animal, out var mode) || IsWithFlag(mode, config.allowSlaughterPregnant))
            {
                continue;
            }

            pregnantModes[config.animal] = config.allowSlaughterPregnant ? PregnantSlaughterMode.Always : PregnantSlaughterMode.Never;
        }
    }

    /// <summary>
    /// After the map is loaded (ASM_MapComp.FinalizeInit). A save of the version that adopted the vanilla flags as
    /// explicit modes at every load holds a record equal to its flag for every tameable kind: such a record is the
    /// flag's own and carries no choice — it is dropped, and the kind goes on following the flag, its mode as it was.
    /// A Defer was never the adoption's and stays a choice. A record its flag disagrees with — the vanilla checkbox was
    /// toggled in that version and changed nothing — follows the flag: the last change was the vanilla window's.
    /// Only what stays counts as a setting of the mod's (SlaughterSettings.AnyCustomization).
    /// </summary>
    public void DropVanillaCopies(IEnumerable<AutoSlaughterConfig> configs)
    {
        foreach (var config in configs)
        {
            if (config?.animal != null && pregnantModes.TryGetValue(config.animal, out var mode)
                && !(mode == PregnantSlaughterMode.Defer && !config.allowSlaughterPregnant))
            {
                pregnantModes.Remove(config.animal);
            }
        }
    }

    // A record is with the flag as the table writes the two: Always — the flag on, Never and Defer — off.
    private static bool IsWithFlag(PregnantSlaughterMode mode, bool allowSlaughterPregnant) =>
        (mode == PregnantSlaughterMode.Always) == allowSlaughterPregnant;

    public void ExposeData()
    {
        Scribe_Collections.Look(ref pregnantModes, "pregnantModes", LookMode.Def, LookMode.Value);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            pregnantModes ??= [];
        }
    }
}
