using HarmonyLib;
using Verse;

namespace ASM;

/// <summary>
/// Mirror the vanilla auto-slaughter dirty events so our cached list recomputes on the
/// same triggers (pawn spawn/despawn/faction change, config change). A change of the configs is also where a
/// vanilla flag of the pregnant shows that was changed elsewhere: a record of the mod's it disagrees with follows it
/// (PregnantSlaughterSettings.FollowVanilla).
/// </summary>
public static class Patch_AutoSlaughter_Notify
{
    private static void Mark(AutoSlaughterManager mgr) => mgr?.map?.GetComponent<ASM_MapComp>()?.MarkDirty();

    private static void Follow(AutoSlaughterManager mgr) => mgr?.map?.GetComponent<ASM_MapComp>()?.settings.pregnantSlaughter.FollowVanilla(mgr.configs);

    [HarmonyPatch(typeof(AutoSlaughterManager), nameof(AutoSlaughterManager.Notify_PawnDespawned))]
    public static class Notify_PawnDespawned
    {
        public static void Postfix(AutoSlaughterManager __instance) => Mark(__instance);
    }

    [HarmonyPatch(typeof(AutoSlaughterManager), nameof(AutoSlaughterManager.Notify_PawnSpawned))]
    public static class Notify_PawnSpawned
    {
        public static void Postfix(AutoSlaughterManager __instance) => Mark(__instance);
    }

    [HarmonyPatch(typeof(AutoSlaughterManager), nameof(AutoSlaughterManager.Notify_PawnChangedFaction))]
    public static class Notify_PawnChangedFaction
    {
        public static void Postfix(AutoSlaughterManager __instance) => Mark(__instance);
    }

    [HarmonyPatch(typeof(AutoSlaughterManager), nameof(AutoSlaughterManager.Notify_ConfigChanged))]
    public static class Notify_ConfigChanged
    {
        public static void Postfix(AutoSlaughterManager __instance)
        {
            Follow(__instance);
            Mark(__instance);
        }
    }
}
