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
            new GeneralSettingsTab(this.settingsProvider.AllKindSettings, this.settingsProvider.GlobalSettings)
        ];

        if (ServiceRegistry.GetServices<ISpecialRulesSource>().Count > 0)
        {
            tabs.Insert(1, new SpecialSettingsTab(settings, animalDef));
        }
        currentTab = tabs.First();
    }

    public override void PreClose()
    {
        base.PreClose();

        // The asking before a reset — the game's confirmation opened by a reset button of the header, remembered by
        // the tab whose button it was — was opened from this window too: it goes with the window, nothing reset,
        // whichever way the window closes, a map change included (the player cannot close the window under the
        // asking). An asking the player has already answered is out of the stack: the game closes nothing then. No
        // closing sound of its own.
        foreach (var tab in tabs)
        {
            if (tab is BaseSettingsTab { ResetAsking: { } resetAsking })
            {
                resetAsking.Close(doCloseSound: false);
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
        // (MapWindow), there is nothing to report on the map the player came to.
        if (IsClosedByMapChange)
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
