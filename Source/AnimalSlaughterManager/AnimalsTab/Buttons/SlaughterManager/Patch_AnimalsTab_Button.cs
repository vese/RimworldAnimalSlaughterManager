using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// Adds a "Slaughter manager" button next to the vanilla "Manage auto-slaughter" button on
/// the Animals tab, opening the global Animal Slaughter Manager window.
/// </summary>
[HarmonyPatch(typeof(MainTabWindow_Animals), nameof(MainTabWindow_Animals.DoWindowContents))]
public static class Patch_AnimalsTab_Button
{
    // Vanilla's button: Mathf.Min(rect.width, 260f) wide, 32 high, at the top-left of the tab
    // (MainTabWindow_Animals.DoWindowContents). It is a literal there, not a field, so its rect
    // cannot be taken from vanilla; the manager's button repeats the formula and is as wide.
    private const float VanillaButtonWidth = 260f;
    private const float VanillaButtonHeight = 32f;

    private static float ButtonWidth(Rect rect) => Mathf.Min(rect.width, VanillaButtonWidth);

    public static void Postfix(Rect rect)
    {
        var x = rect.x + ButtonWidth(rect) + UIConstants.GapY;
        var label = ASMKeys.Manage.Translate();
        var buttonRect = new Rect(x, rect.y, ButtonWidth(rect), VanillaButtonHeight);

        if (buttonRect.xMax <= rect.xMax && Widgets.ButtonText(buttonRect, label))
        {
            var map = Find.CurrentMap;

            if (map != null)
            {
                Find.WindowStack.Add(new Dialog_SlaughterManager(map.GetComponent<ASM_MapComp>()));
            }
        }

        TooltipHandler.TipRegion(buttonRect, ASMKeys.ManageDesc.Translate());
    }
}
