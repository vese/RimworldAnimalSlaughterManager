using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The per-kind slaughter settings window: the animal's header with the per-kind preset button and the reset buttons,
/// and the tabs (priorities, special rules, general). Not draggable as a whole — it drags from the header/tab band
/// only, so row reordering in the lists never moves the window.
/// </summary>
public class Dialog_KindSlaughterSettings : MapWindow
{
    private const float WindowWidth = 1000f;

    private readonly ISettingsProvider settingsProvider;
    private readonly ThingDef animalDef;
    private readonly KindSettings settings;
    private readonly List<ISettingsTab> tabs;
    private ISettingsTab currentTab;

    public override Vector2 InitialSize => new(WindowWidth, UI.screenHeight * 0.85f);

    public Dialog_KindSlaughterSettings(ISettingsProvider settingsProvider, ThingDef animalDef)
    {
        this.animalDef = animalDef;
        this.settingsProvider = settingsProvider;
        settings = this.settingsProvider.GetKindSettings(animalDef);
        doCloseX = true;
        // Not draggable as a whole: a draggable window ends OnGUI with GUI.DragWindow() (no args), which grabs any
        // unclaimed press — reordering a row moved the window instead. The window drags from its header/tab band
        // alone (LateWindowOnGUI).
        draggable = false;
        resizeable = true;
        tabs =
        [
            new KindSlaughterPrioritiesTab(animalDef, settings),
            // The map of the window: the asking about a change of the globals names the kinds of this map without settings of their own too.
            new GeneralSettingsTab(this.settingsProvider.AllKindSettings, this.settingsProvider.GlobalSettings, Map)
        ];

        if (ServiceRegistry.GetServices<ISpecialRulesSource>().Count > 0)
        {
            tabs.Insert(1, new SpecialSettingsTab(settings, animalDef));
        }
        currentTab = tabs.First();
    }

    /// <summary>The kind whose settings the window shows.</summary>
    public ThingDef GetAnimalDef() => animalDef;

    /// <summary>The settings the window was opened with — the map's when the alert or the manager opens it.</summary>
    public ISettingsProvider GetSettingsProvider() => settingsProvider;

    /// <summary>
    /// True while the window is being closed by the click on the alert of the priority conflicts — not by the player:
    /// the report of <see cref="PreClose"/> is skipped then. The mark lives only as long as that closing.
    /// </summary>
    private bool IsClosedByAlertClick { get; set; }

    /// <summary>
    /// Closes the window as the click on the alert does: the alert opens the settings of another kind, and this
    /// window goes for the new one to take its place. Not the player's closing — without the report.
    /// </summary>
    public void CloseByAlertClick()
    {
        IsClosedByAlertClick = true;

        try
        {
            Close();
        }
        finally
        {
            IsClosedByAlertClick = false;
        }
    }

    public override void PreClose()
    {
        base.PreClose();

        // The preset windows opened from this window — the kind's, a priorities list's, a special rules list's — go
        // with it, whichever way the window closes: the player closed the settings, not the presets, so without the
        // close sound. The window of all the settings' presets is opened from the slaughter manager, not from here:
        // it stays. The stack is walked by its indexer from the top, as the asking below is: a closed window leaves
        // it under the loop.
        for (var i = Find.WindowStack.Count - 1; i >= 0; i--)
        {
            if (Find.WindowStack[i] is Dialog_PresetBrowser presets and not Dialog_SettingsPresetBrowser)
            {
                presets.Close(doCloseSound: false);
            }
        }

        // The asking about a change of a global age direction (the "General" tab) was opened from this window: it
        // goes with the window, nothing applied — whichever way the window closes while the question is still up.
        // The stack is walked by its indexer, as the game's own removals do, from the top: the asking leaves it
        // under the loop. Without the closing sound: the window's own is the one heard.
        for (var i = Find.WindowStack.Count - 1; i >= 0; i--)
        {
            if (Find.WindowStack[i] is Dialog_ConfirmGlobalChange asking)
            {
                asking.Close(doCloseSound: false);
            }
        }

        // The report is for the player who closes the window; when the window closes because its map was left
        // (MapWindow), there is nothing to report on the map the player came to, and when it closes because the
        // alert's click opened the settings of another kind, the click is no closing of the player's.
        if (IsClosedByMapChange || IsClosedByAlertClick)
        {
            return;
        }

        var problems = settings.prioritySettings.GetProblemsCountsMessage(animalDef);

        if (problems != null)
        {
            var msg = ASMKeys.ValidationProblems.Translate(animalDef.LabelCap, problems);
            Messages.Message(msg, MessageTypeDefOf.NegativeEvent, false);
            Find.WindowStack.Add(new Dialog_MessageBox(msg));
        }
    }

    public override void DoWindowContents(Rect inRect)
    {
        currentTab.DoWindowContents(inRect, settingsProvider, animalDef, settings, DrawTabBar);
    }

    // Drag from the header/tab band only — never from the lists.
    protected override void LateWindowOnGUI(Rect inRect)
    {
        var width = inRect.xMax - inRect.x;
        GUI.DragWindow(new Rect(inRect.x, inRect.y, width, BaseSettingsTab.HeaderHeight + BaseSettingsTab.TabBarHeight + UIConstants.GapY + UIConstants.GapY)); // top frame
    }

    private void DrawTabBar(float x, float y, float width, float height) => TabDrawer.DrawTabs(
        new Rect(x, y, width, height),
        [.. tabs.Select(tab => new TabRecord(tab.Name, () => currentTab = tab, currentTab == tab))]);
}
