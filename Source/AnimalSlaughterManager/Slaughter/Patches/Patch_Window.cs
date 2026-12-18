using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// The vanilla window of auto-slaughter: its checkbox of the pregnant writes the kind's flag and does not tell the
/// manager (Docs/RimworldApi.md), so neither the game's list nor the mod's would be made stale, and the mod's records
/// would not follow the flag. The window is asked for its flags before and after it draws itself
/// (<see cref="PregnantFlagHelper"/>); a change is told to the manager as the limit fields of the same window tell
/// theirs — what runs after Notify_ConfigChanged does the rest.
/// </summary>
[HarmonyPatch(typeof(Dialog_AutoSlaughter), nameof(Dialog_AutoSlaughter.DoWindowContents))]
public static class Patch_AutoSlaughter_Window
{
    // The window's map: vanilla's private field. The window is opened for the current map, but its own is the one asked.
    private static readonly FieldInfo? MapField = typeof(Dialog_AutoSlaughter).GetField("map", BindingFlags.NonPublic | BindingFlags.Instance);

    public static void Prefix(Dialog_AutoSlaughter __instance, out Dictionary<ThingDef, bool>? __state) =>
        __state = Manager(__instance) is { } manager ? PregnantFlagHelper.GetFlags(manager) : null;

    public static void Postfix(Dialog_AutoSlaughter __instance, Dictionary<ThingDef, bool>? __state)
    {
        var manager = Manager(__instance);

        if (manager != null && __state != null && PregnantFlagHelper.HasChange(manager, __state))
        {
            manager.Notify_ConfigChanged();
        }
    }

    private static AutoSlaughterManager? Manager(Dialog_AutoSlaughter window) =>
        MapField?.GetValue(window) is Map map ? map.autoSlaughterManager : null;
}
