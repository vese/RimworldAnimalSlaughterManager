using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// Adds the "Protect from slaughter" toggle and the per-kind "Slaughter settings" button to
/// player ANIMALS only. The gate (<see cref="AutoSlaughterManager.CanEverAutoSlaughter"/>)
/// requires HomeFaction == player and a non-Dryad animal, so these never appear on human
/// colonists.
/// </summary>
[StaticConstructorOnStartup]
[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
public static class Patch_PawnGizmos
{
    private static readonly Texture2D ProtectIcon = ContentFinder<Texture2D>.Get("UI/Icons/ASM/Shield");
    private static readonly Texture2D SettingsIcon = ContentFinder<Texture2D>.Get("UI/Icons/ASM/Settings");

    public static void Postfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
    {
        if (__instance == null || !__instance.Spawned || __instance.Map == null)
        {
            return;
        }

        // Animals only — never human colonists. (CanEverAutoSlaughter alone would match
        // player-faction humans too, since it only checks faction and Dryad.)
        if (__instance.RaceProps == null || !__instance.RaceProps.Animal)
        {
            return;
        }

        if (!AutoSlaughterManager.CanEverAutoSlaughter(__instance))
        {
            return;
        }

        var comp = __instance.Map.GetComponent<ASM_MapComp>();
        var def = __instance.def;
        var isProtected = comp.settings.individualProtection.IsProtected(__instance);

        __result = __result.Concat(
        [
            new Command_Toggle
            {
                defaultLabel = (isProtected ? ASMKeys.Unprotect : ASMKeys.Protect).Translate(),
                defaultDesc = ASMKeys.ProtectedDesc.Translate(),
                icon = ProtectIcon,
                isActive = () => comp.settings.individualProtection.IsProtected(__instance),
                toggleAction = () => comp.settings.individualProtection.Toggle(__instance),
            },
            new Command_Action
            {
                defaultLabel = ASMKeys.Settings.Translate(),
                defaultDesc = ASMKeys.SettingsDesc.Translate(),
                icon = SettingsIcon,
                action = () => Find.WindowStack.Add(new KindSlaughterSettingsDialog(comp.settings, def)),
            }
        ]);
    }
}
