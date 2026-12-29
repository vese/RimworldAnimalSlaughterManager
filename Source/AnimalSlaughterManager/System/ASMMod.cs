using System;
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

    /// <summary>The part of the gravship row its label takes; the dropdown takes the rest.</summary>
    private const float GravshipLabelPart = 0.5f;

    // The dropdown takes its two functions as fields: a lambda or a method group would nest a compiler class here.
    private static readonly Func<GravshipSettingsMode, TaggedString> GravshipSettingsLabel = GetGravshipSettingsLabel;
    private static readonly Action<GravshipSettingsMode> SetGravshipSettingsMode = SetGravshipMode;

    public ASMMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<ASMSettings>();
    }

    private static TaggedString GetGravshipSettingsLabel(GravshipSettingsMode mode) => mode switch
    {
        GravshipSettingsMode.Carry => ASMKeys.GravshipSettingsCarry.Translate(),
        GravshipSettingsMode.CarryToNewMap => ASMKeys.GravshipSettingsNewMap.Translate(),
        _ => ASMKeys.GravshipSettingsStay.Translate(),
    };

    private static void SetGravshipMode(GravshipSettingsMode mode) => Settings.gravshipSettingsMode = mode;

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

        // The mode of a gravship flight (Specs/gravship-settings.md): a row of its label and a dropdown of the three
        // modes, the tooltip of the row telling what travels. Read at the landing alone — a change is reported to no one.
        string gravshipLabel = ASMKeys.SettingGravshipSettings.Translate();
        string gravshipDesc = ASMKeys.SettingGravshipSettingsDesc.Translate();
        Rect gravshipRow = list.GetRect(UIConstants.ButtonHeight);
        float gravshipLabelWidth = gravshipRow.width * GravshipLabelPart;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(gravshipRow.x, gravshipRow.y, gravshipLabelWidth, gravshipRow.height), gravshipLabel);
        Text.Anchor = TextAnchor.UpperLeft;
        TooltipHandler.TipRegion(gravshipRow, gravshipDesc);
        Dropdown.DrawEnum(gravshipRow.x + gravshipLabelWidth, gravshipRow.y, gravshipRow.width - gravshipLabelWidth, Settings.gravshipSettingsMode, GravshipSettingsLabel, SetGravshipSettingsMode);

        // The weights of the measurements of the slaughter signal (Specs/slaughter-list.md, «Веса измерений в настройках
        // мода»): a slider per measurement, in the order of the signal — the traits of Animal Traits System, the genetic
        // traits of Animal Genetics, the diseases — with the current value in its label and the tooltip on the label. The
        // row of a measurement is drawn only while it is measured: its source is registered (the mod is active); the
        // diseases are measured by the core itself and their row is always there. The list is cached: a change of a
        // weight marks the lists of the current game's maps for a rebuild (SettingsChangeTracker), once per frame.
        int traitsWeight = Settings.signalWeightTraits;
        int geneticTraitsWeight = Settings.signalWeightGeneticTraits;
        int diseasesWeight = Settings.signalWeightDiseases;

        if (SlaughterSignalWeightsHelper.IsMeasured(SlaughterSignalDimension.Traits))
        {
            Settings.signalWeightTraits = DrawWeightSlider(list, ASMKeys.SettingSignalWeightTraits.Translate(), ASMKeys.SettingSignalWeightTraitsDesc.Translate(), Settings.signalWeightTraits);
        }

        if (SlaughterSignalWeightsHelper.IsMeasured(SlaughterSignalDimension.GeneticTraits))
        {
            Settings.signalWeightGeneticTraits = DrawWeightSlider(list, ASMKeys.SettingSignalWeightGeneticTraits.Translate(), ASMKeys.SettingSignalWeightGeneticTraitsDesc.Translate(), Settings.signalWeightGeneticTraits);
        }

        Settings.signalWeightDiseases = DrawWeightSlider(list, ASMKeys.SettingSignalWeightDiseases.Translate(), ASMKeys.SettingSignalWeightDiseasesDesc.Translate(), Settings.signalWeightDiseases);

        if (traitsWeight != Settings.signalWeightTraits || geneticTraitsWeight != Settings.signalWeightGeneticTraits || diseasesWeight != Settings.signalWeightDiseases)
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

    // One weight slider of the window (Listing_Standard.SliderLabeled: the label with its tooltip on the left part of
    // the row, the slider on the right): the label carries the current weight in percent. The game's slider does not
    // round, so the value comes back snapped to the step of the weights.
    private static int DrawWeightSlider(Listing_Standard list, string label, string tooltip, int weight) =>
        SlaughterSignalWeightsHelper.Snap(list.SliderLabeled($"{label}: {(weight / 100f).ToStringPercent()}", weight / 100f, 0f, 10f, tooltip: tooltip) * 100f);

    public override string SettingsCategory() => "Animal Slaughter Manager";
}
