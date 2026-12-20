using Verse;

namespace ASM;

/// <summary>
/// Mod settings, serialized to the mod's config: the verbose-logging toggle, the hidden vanilla button, the
/// asking before a global age direction changes and the showing of the items a kind can't use.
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

    public override void ExposeData()
    {
        Scribe_Values.Look(ref enableLogging, "enableLogging", false);
        Scribe_Values.Look(ref hideVanillaSlaughterButton, "hideVanillaSlaughterButton", false);
        Scribe_Values.Look(ref confirmGlobalChange, "confirmGlobalChange", true);
        Scribe_Values.Look(ref showImpossibleItems, "showImpossibleItems", true);
        Scribe_Values.Look(ref showRuleProblemsAlert, "showRuleProblemsAlert", true);
        base.ExposeData();
    }
}
