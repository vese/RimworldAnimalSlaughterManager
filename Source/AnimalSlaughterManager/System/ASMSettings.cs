using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// Mod settings, serialized to the mod's config: the verbose-logging toggle, the hidden vanilla button, the
/// asking before a global age direction changes, the showing of the items a kind can't use, the signals in the
/// slaughter order with the weights of their measurements, and the mode of a gravship flight.
/// </summary>
public class ASMSettings : ModSettings
{
    public bool enableLogging = false;

    /// <summary>Whether the vanilla "Manage auto-slaughter" button is left out on the Animals tab: the slaughter
    /// manager sets the same limits, and its button takes the vanilla one's place.</summary>
    public bool hideVanillaSlaughterButton = false;

    /// <summary>Whether a change of a global age direction (the "General" tab) is asked first. Off once the player
    /// confirms the asking with its "don't show again" box ticked; the mod's settings window turns it back on.</summary>
    public bool confirmGlobalChange = true;

    /// <summary>Whether the menus offer the items a kind can't use — skills the game doesn't train its animals in
    /// (gray in the skills submenus) and traits Animal Traits System doesn't give it (the trait table's rows). Off,
    /// only what suits the kind is offered; the notices on the rules already in the lists stay either way
    /// (<c>ImpossibleItemsHelper</c>).</summary>
    public bool showImpossibleItems = true;

    /// <summary>Whether the alert of the conflicts in the slaughter priorities is shown at the edge of the screen.
    /// Off, the alert is not shown; the message on closing a kind's settings window stays — it is for the player who
    /// opens the window.</summary>
    public bool showRuleProblemsAlert = true;
    /// <summary>Whether the signals — the animal's signal, the mean of its sources, and the sickness — take their place in the
    /// order the animals of one rank by the priority rules are culled in (<c>SlaughterListBuilder.SortBucket</c>):
    /// rank, the next rules matched, the signals, the age. Off, the age follows the rules at once; the signals are
    /// still computed and shown in the verbose log (<c>Specs/slaughter-list.md</c>).</summary>
    public bool useSlaughterSignals = true;

    /// <summary>The weights, in percent, of the measurements of the animal's signal in the slaughter order — from 0 to 1000
    /// with the step 5, 100 by default (<c>Specs/slaughter-list.md</c>, «Веса измерений в настройках мода»): the signal is the
    /// weighted mean, so the weight 0 leaves its measurement out and what matters is the ratio of the weights, not their sum.
    /// A weight is kept by the identifier of its measurement (<c>SlaughterMeasurement.Id</c> — the diseases of the core, a
    /// measurement an integration brings with its source) whatever mods are on: its measurement joins the signal when its
    /// source registers. In the file the kept weights are one line, «identifier=weight» by the identifiers; empty while every
    /// weight is the default. The line is read before the sources register, so a weight waits for its measurement. The
    /// slaughter list is cached: the settings window reports a change of a weight to the change tracker.</summary>
    public string signalWeights = "";
    private readonly Dictionary<string, int> weightsById = new(StringComparer.Ordinal);

    /// <summary>What becomes of the slaughter settings of the launch map when its gravship flies (Odyssey): B — they stay
    /// with each map, A — the ship replaces the settings of any landing map with them, C — of a new map alone
    /// (<c>Specs/gravship-settings.md</c>). The vanilla auto-slaughter limits travel in every mode: the game carries
    /// them. Read at the landing alone, so a change is reported to no one.</summary>
    public GravshipSettingsMode gravshipSettingsMode = GravshipSettingsMode.StayWithMap;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref enableLogging, "enableLogging", false);
        Scribe_Values.Look(ref hideVanillaSlaughterButton, "hideVanillaSlaughterButton", false);
        Scribe_Values.Look(ref confirmGlobalChange, "confirmGlobalChange", true);
        Scribe_Values.Look(ref showImpossibleItems, "showImpossibleItems", true);
        Scribe_Values.Look(ref showRuleProblemsAlert, "showRuleProblemsAlert", true);
        Scribe_Values.Look(ref useSlaughterSignals, "useSlaughterSignals", true);
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            signalWeights = GetSignalWeightsLine();
        }

        Scribe_Values.Look(ref signalWeights, "signalWeights", "");

        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            ReadSignalWeights(signalWeights);
        }

        Scribe_Values.Look(ref gravshipSettingsMode, "gravshipSettingsMode", GravshipSettingsMode.StayWithMap);
        base.ExposeData();
    }

    /// <summary>The weight of the measurement in percent as the settings keep it; null — none is kept, the default of the
    /// measurement applies.</summary>
    public int? GetSignalWeight(SlaughterMeasurement measurement) => weightsById.TryGetValue(measurement.Id, out int weight) ? weight : null;

    /// <summary>Keeps the weight of the measurement; the default of the measurement is no setting — it is not kept.</summary>
    public void SetSignalWeight(SlaughterMeasurement measurement, int weight)
    {
        if (weight == measurement.Default)
        {
            weightsById.Remove(measurement.Id);
        }
        else
        {
            weightsById[measurement.Id] = weight;
        }
    }

    /// <summary>Whether a weight of a measurement is kept — some weight is not the default.</summary>
    public bool HasSignalWeights() => weightsById.Count > 0;

    /// <summary>The line of the file: the kept weights as «identifier=weight», by the identifiers; empty while nothing is kept.</summary>
    private string GetSignalWeightsLine() => string.Join(";", weightsById.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={pair.Value}"));

    // The line of the file back into the kept weights: an entry without an identifier or without a whole number is skipped —
    // a line edited by hand is read as what it has.
    private void ReadSignalWeights(string line)
    {
        weightsById.Clear();

        foreach (string entry in line.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int at = entry.IndexOf('=');

            if (at > 0 && int.TryParse(entry.AsSpan(at + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int weight))
            {
                weightsById[entry[..at]] = weight;
            }
        }
    }

    /// <summary>Whether any of the settings is not at its default — whether a reset has something to undo.</summary>
    public bool HasSomethingToReset() =>
        enableLogging
        || hideVanillaSlaughterButton
        || !confirmGlobalChange
        || !showImpossibleItems
        || !showRuleProblemsAlert
        || !useSlaughterSignals
        || HasSignalWeights()
        || gravshipSettingsMode != GravshipSettingsMode.StayWithMap;

    /// <summary>Returns every setting to its default. The file is not written here: the game's settings window
    /// writes it on closing. A change of the signals setting or of a weight of its measurements is reported to the
    /// change tracker, once, as the checkbox and the sliders of the window report them; the other settings are read
    /// at every use and need no report.</summary>
    public void Reset()
    {
        bool useSignals = useSlaughterSignals;
        bool keptWeights = HasSignalWeights();
        enableLogging = false;
        hideVanillaSlaughterButton = false;
        confirmGlobalChange = true;
        showImpossibleItems = true;
        showRuleProblemsAlert = true;
        useSlaughterSignals = true;
        weightsById.Clear();
        gravshipSettingsMode = GravshipSettingsMode.StayWithMap;

        if (useSignals != useSlaughterSignals || keptWeights)
        {
            SettingsChangeTracker.Raise();
        }
    }
}
