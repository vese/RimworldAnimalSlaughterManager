using HarmonyLib;
using RimWorld;
using System;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// Adds a "Slaughter manager" button next to the vanilla "Manage auto-slaughter" button on
/// the Animals tab, opening the global Animal Slaughter Manager window. With the vanilla
/// button hidden in the mod's settings it is not drawn, and the manager's button takes its place.
/// </summary>
[HarmonyPatch(typeof(MainTabWindow_Animals), nameof(MainTabWindow_Animals.DoWindowContents))]
public static class Patch_AnimalsTab_Button
{
    // Vanilla's button: Mathf.Min(rect.width, 260f) wide, 32 high, at the top-left of the tab
    // (MainTabWindow_Animals.DoWindowContents). It is a literal there, not a field, so its rect
    // cannot be taken from vanilla; the manager's button repeats the formula and is as wide.
    private const float VanillaButtonWidth = 260f;
    private const float VanillaButtonHeight = 32f;

    // The key of its label: the call is told from any other button in the same rect by both together.
    private const string VanillaButtonLabelKey = "ManageAutoSlaughter";

    // Vanilla's own button rect, set only while the tab's own code draws: the prefix on
    // Widgets.ButtonText recognizes the button by it.
    private static Rect? vanillaButtonRect;

    public static void Prefix(Rect rect)
    {
        vanillaButtonRect = GetVanillaButtonRect(rect);
    }

    public static void Postfix(Rect rect)
    {
        // Before the manager's button is drawn: with the vanilla one hidden, it takes the vanilla rect.
        vanillaButtonRect = null;

        var buttonRect = GetVanillaButtonRect(rect);

        if (!ASMMod.Settings.hideVanillaSlaughterButton)
        {
            buttonRect.x = rect.x + buttonRect.width + UIConstants.GapY;
        }

        var label = ASMKeys.Manage.Translate();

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

    // Also when the tab's own code throws, so the rect never stays set outside of it.
    [HarmonyFinalizer]
    public static Exception? Finalizer()
    {
        vanillaButtonRect = null;
        return null;
    }

    // Vanilla draws its button through this overload of Widgets.ButtonText; while the player hides
    // the button, that one call is skipped.
    [HarmonyPatch(typeof(Widgets), nameof(Widgets.ButtonText), [typeof(Rect), typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(TextAnchor?)])]
    [HarmonyPrefix]
    public static bool SkipHiddenVanillaButton(Rect rect, string label)
    {
        return vanillaButtonRect != rect || !ASMMod.Settings.hideVanillaSlaughterButton
            || label != VanillaButtonLabelKey.Translate().Resolve();
    }

    private static Rect GetVanillaButtonRect(Rect rect)
    {
        return new Rect(rect.x, rect.y, Mathf.Min(rect.width, VanillaButtonWidth), VanillaButtonHeight);
    }
}
