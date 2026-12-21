using HarmonyLib;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Replaces the vanilla auto-slaughter list with the mod's own whenever any of the mod's settings is active or a kind
/// without sexes has a limit of its own; otherwise the vanilla result is left untouched.
/// </summary>
/// <remarks>
/// The postfix runs after the patches Zoology puts on the same getter (the barns of 1.7 write a list of their own):
/// both postfixes replace the list whole, and without an order the one applied last would run last and throw the mod's
/// list away — Zoology puts its patches back after a change of its settings, by then after the mod's were applied. The
/// id is the owner Harmony knows Zoology's patches by; the mod refers to no assembly of Zoology. When the mod does not
/// replace the list, the result of Zoology stays as it is.
/// </remarks>
[HarmonyPatch(typeof(AutoSlaughterManager), nameof(AutoSlaughterManager.AnimalsToSlaughter), MethodType.Getter)]
[HarmonyAfter("com.abobashark.zoology.bionic")]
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
