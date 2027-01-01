using Verse;

namespace ASM;

/// <summary>
/// Mod settings, serialized to the mod's config: the verbose-logging toggle, the hidden vanilla button, the
/// asking before a global age direction changes, the showing of the items a kind can't use, the signals in the
/// slaughter order and the mode of a gravship flight.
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
        Scribe_Values.Look(ref gravshipSettingsMode, "gravshipSettingsMode", GravshipSettingsMode.StayWithMap);
        base.ExposeData();
    }

    /// <summary>Whether any of the settings is not at its default — whether a reset has something to undo.</summary>
    public bool HasSomethingToReset() =>
        enableLogging
        || hideVanillaSlaughterButton
        || !confirmGlobalChange
        || !showImpossibleItems
        || !showRuleProblemsAlert
        || !useSlaughterSignals
        || gravshipSettingsMode != GravshipSettingsMode.StayWithMap;

    /// <summary>Returns every setting to its default. The file is not written here: the game's settings window
    /// writes it on closing. The change of the signals setting is reported to the change tracker, as its checkbox
    /// reports it; the other settings are read at every use and need no report.</summary>
    public void Reset()
    {
        bool useSignals = useSlaughterSignals;
        enableLogging = false;
        hideVanillaSlaughterButton = false;
        confirmGlobalChange = true;
        showImpossibleItems = true;
        showRuleProblemsAlert = true;
        useSlaughterSignals = true;
        gravshipSettingsMode = GravshipSettingsMode.StayWithMap;

        if (useSignals != useSlaughterSignals)
        {
            SettingsChangeTracker.Raise();
        }
    }
}
