using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The vanilla window of auto-slaughter (Dialog_AutoSlaughter) against the mod's records. The checkbox of the pregnant
/// in a row of the window writes the kind's vanilla flag and only recounts the window's columns: the game tells the
/// manager nothing, so no list is made stale (Docs/RimworldApi.md). The window is asked for its flags before and after
/// it draws itself (Patch_AutoSlaughter_Window); a change is told to the manager the way the window tells it of its
/// limit fields, and what runs after that does the rest — the lists are made stale (Patch_Notify), a record of the
/// mod's the flag disagrees with follows it (PregnantSlaughterSettings.FollowVanilla).
/// A class of its own rather than two methods of the patch: the patch class does not load outside the game — its
/// initializer asks the vanilla window for its private field, and the stand-in for the game's assembly has no such
/// type —, so the harness plays the patch's steps with these two, taken by the class's name.
/// </summary>
public static class PregnantFlagHelper
{
    /// <summary>The vanilla flag of the pregnant of every kind the manager has a config of.</summary>
    public static Dictionary<ThingDef, bool> GetFlags(AutoSlaughterManager mgr)
    {
        var flags = new Dictionary<ThingDef, bool>();

        foreach (var config in mgr.configs)
        {
            if (config?.animal != null)
            {
                flags[config.animal] = config.allowSlaughterPregnant;
            }
        }

        return flags;
    }

    /// <summary>Whether any kind's flag is not what the snapshot has; a kind the snapshot lacks is no change.</summary>
    public static bool HasChange(AutoSlaughterManager mgr, Dictionary<ThingDef, bool> before)
    {
        foreach (var config in mgr.configs)
        {
            if (config?.animal != null && before.TryGetValue(config.animal, out var was) && was != config.allowSlaughterPregnant)
            {
                return true;
            }
        }

        return false;
    }
}
