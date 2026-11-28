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
    private const float VanillaButtonWidth = 260f;
    private const float VanillaButtonHeight = 32f;

    public static void Postfix(Rect rect)
    {
        var x = rect.x + Mathf.Min(rect.width, VanillaButtonWidth) + UIConstants.GapY;
        var label = ASMKeys.Manage.Translate();
        var width = Mathf.Max(UIConstants.ButtonMinWidth, Text.CalcSize(label).x + UIConstants.ButtonPaddingX);
        var buttonRect = new Rect(x, rect.y, width, VanillaButtonHeight);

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
