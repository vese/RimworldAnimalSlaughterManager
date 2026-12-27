using RimWorld;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// Mod entry point. Registers settings and the Harmony patches.
/// </summary>
public class ASMMod : Mod
{
    public static ASMSettings Settings = null!;

    public ASMMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<ASMSettings>();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Listing_Standard list = new Listing_Standard();
        list.Begin(inRect);
        list.CheckboxLabeled(ASMKeys.SettingHideVanillaSlaughterButton.Translate(), ref Settings.hideVanillaSlaughterButton, ASMKeys.SettingHideVanillaSlaughterButtonDesc.Translate());
        list.CheckboxLabeled(ASMKeys.SettingConfirmGlobalChange.Translate(), ref Settings.confirmGlobalChange, ASMKeys.SettingConfirmGlobalChangeDesc.Translate());
        list.CheckboxLabeled(ASMKeys.SettingShowImpossibleItems.Translate(), ref Settings.showImpossibleItems, ASMKeys.SettingShowImpossibleItemsDesc.Translate());
        list.CheckboxLabeled(ASMKeys.SettingShowRuleProblemsAlert.Translate(), ref Settings.showRuleProblemsAlert, ASMKeys.SettingShowRuleProblemsAlertDesc.Translate());
        list.CheckboxLabeled(ASMKeys.SettingLogging.Translate(), ref Settings.enableLogging, ASMKeys.SettingLoggingDesc.Translate());

        // The signals order the slaughter list while the setting is on, and the list is cached: a change marks the
        // lists of the current game's maps for a rebuild (SettingsChangeTracker).
        bool useSignals = Settings.useSlaughterSignals;
        list.CheckboxLabeled(ASMKeys.SettingUseSlaughterSignals.Translate(), ref Settings.useSlaughterSignals, ASMKeys.SettingUseSlaughterSignalsDesc.Translate());

        if (useSignals != Settings.useSlaughterSignals)
        {
            SettingsChangeTracker.Raise();
        }

        // The reset of the mod's settings is asked first, like the resets of a kind's settings; the game's own
        // settings window writes the file on closing.
        list.Gap();
        if (list.ButtonText(ASMKeys.ResetModSettings.Translate()))
        {
            ResetConfirmationHelper.Ask(Settings.HasSomethingToReset(), ASMKeys.ConfirmResetModSettings.Translate(), Settings.Reset);
        }

        list.End();
    }

    public override string SettingsCategory() => "Animal Slaughter Manager";
}
