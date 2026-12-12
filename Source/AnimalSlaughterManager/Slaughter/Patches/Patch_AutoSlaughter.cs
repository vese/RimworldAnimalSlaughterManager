using HarmonyLib;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Replaces the vanilla auto-slaughter list with the mod's own whenever any of the mod's settings is active or a kind
/// without sexes has a limit of its own; otherwise the vanilla result is left untouched.
/// </summary>
[HarmonyPatch(typeof(AutoSlaughterManager), nameof(AutoSlaughterManager.AnimalsToSlaughter), MethodType.Getter)]
public static class Patch_AutoSlaughter_List
{
    public static void Postfix(AutoSlaughterManager __instance, ref List<Pawn> __result)
    {
        var comp = __instance.map?.GetComponent<ASM_MapComp>();

        if (comp == null || !SlaughterListBuilder.ReplacesGameList(comp.settings, __instance))
        {
            return;
        }

        if (comp.dirty)
        {
            comp.Recompute(__instance);
            comp.dirty = false;
        }

        __result = comp.markedForSlaughterPawns;
    }
}
