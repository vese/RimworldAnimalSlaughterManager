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

    /// <summary>The part of a weight row its label takes; the slider takes the rest, as in the game's SliderLabeled.</summary>
    private const float WeightLabelPart = 0.5f;

    /// <summary>The height of a row of Listing_Standard.SliderLabeled: the checkbox of the row is centered in it.</summary>
    private const float WeightRowHeight = 30f;

    /// <summary>The gap between the checkbox of a weight row and the slider of the row.</summary>
    private const float CheckboxGap = 4f;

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
        // мода», «Включение сигналов»): a row per measured measurement, in their order — those the registered sources
        // bring, the diseases of the core last — with the current value in its label, the tooltip on the label and the
        // checkbox of the measurement's enabling in the row; the label and the tooltip are the measurement's own,
        // brought with it. The row of a measurement is drawn only while it is measured: a source of it is registered;
        // the diseases are measured by the core itself and their row is always there. The list is cached: a change of
        // a weight marks the lists of the current game's maps for a rebuild (SettingsChangeTracker), once per frame.
        bool weightChanged = false;

        foreach (var measurement in SlaughterSignalWeightsHelper.GetMeasured())
        {
            int weight = Settings.GetSignalWeight(measurement) ?? SlaughterSignalWeightsHelper.Default;
            int set = DrawWeightRow(list, measurement, weight);

            if (set != weight)
            {
                weightChanged = true;
            }
        }

        if (weightChanged)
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

    // One row of a weight of the window: the game's slider row (Listing_Standard.SliderLabeled: the label with its
    // tooltip on the left part of the row, the slider on the right) with the checkbox of the measurement's enabling in
    // the same row, at the end of the label's part — the label carries the current weight in percent. The game's slider
    // does not round, so the value comes back snapped to the step of the weights and cut to the range of the weights.
    // The checkbox is ticked while the weight is over 0 (Specs/slaughter-list.md, «Включение сигналов»): a slider
    // dragged to 0 unticks it and one dragged off 0 ticks it; a click sets the weight to 0 % or back to the default —
    // the weight before the click is not kept. The weight is kept under the measurement — its default is not kept.
    private static int DrawWeightRow(Listing_Standard list, SlaughterMeasurement measurement, int weight)
    {
        string label = $"{measurement.LabelKey.Translate()}: {(weight / 100f).ToStringPercent()}";
        // The top of the row the slider is about to draw: the listing's current place, as its zero-height rect — curY is the game's own.
        float rowTop = list.GetRect(0f).y;
        int set = SlaughterSignalWeightsHelper.Snap(list.SliderLabeled(label, weight / 100f, SlaughterSignalWeightsHelper.Min / 100f, SlaughterSignalWeightsHelper.Max / 100f, WeightLabelPart, measurement.DescriptionKey.Translate()) * 100f, measurement);
        bool on = set > SlaughterSignalWeightsHelper.Min;
        var checkbox = new Rect(list.ColumnWidth * WeightLabelPart - Widgets.CheckboxSize - CheckboxGap, rowTop + (WeightRowHeight - Widgets.CheckboxSize) / 2f, Widgets.CheckboxSize, Widgets.CheckboxSize);

        Widgets.Checkbox(checkbox.x, checkbox.y, ref on);
        TooltipHandler.TipRegion(checkbox, ASMKeys.SettingSignalOffDesc.Translate());

        if (on != (set > SlaughterSignalWeightsHelper.Min))
        {
            set = on ? SlaughterSignalWeightsHelper.Default : SlaughterSignalWeightsHelper.Min;
        }

        Settings.SetSignalWeight(measurement, set);
        return set;
    }

    public override string SettingsCategory() => "Animal Slaughter Manager";
}
