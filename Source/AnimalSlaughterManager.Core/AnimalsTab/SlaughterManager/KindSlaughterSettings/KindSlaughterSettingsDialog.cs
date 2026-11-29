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
public class KindSlaughterSettingsDialog : Window
{
    private const float WindowWidth = 1000f;

    private readonly ISettingsProvider settingsProvider;
    private readonly ThingDef animalDef;
    private readonly KindSettings settings;
    private readonly List<ISettingsTab> tabs;
    private ISettingsTab currentTab;

    public override Vector2 InitialSize => new(WindowWidth, Screen.height * 0.85f);

    public KindSlaughterSettingsDialog(ISettingsProvider settingsProvider, ThingDef animalDef)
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
            new KindSlaughterPrioritiesTab(this.settingsProvider, animalDef, settings),
            new GeneralSettingsTab(this.settingsProvider.AllKindSettings, this.settingsProvider.GlobalSettings)
        ];

        if (ServiceRegistry.GetServices<ISpecialSettingsSectionSource>().Count > 0)
        {
            tabs.Insert(1, new SpecialSettingsTab(settings));
        }
        currentTab = tabs.First();
    }

    public override void PreClose()
    {
        base.PreClose();

        var problems = settings.prioritySettings.GetProblemsCountsMessage();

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
        var height = inRect.yMax + inRect.y;
        GUI.DragWindow(new Rect(inRect.x, inRect.y, width, BaseSettingsTab.HeaderHeight + BaseSettingsTab.TabBarHeight + UIConstants.GapY + UIConstants.GapY)); // top frame
        // TODO
        //GUI.DragWindow(new Rect(0, winH - m, winW, m));                             // bottom frame
        //GUI.DragWindow(new Rect(0, 0, m, winH));                                    // left frame
        //GUI.DragWindow(new Rect(winW - m, 0, m, winH));                             // right frame
        //GUI.DragWindow(new Rect(inRect.x, inRect.y, inRect.width, HeaderH + TabBarH)); // header + tab strip
    }

    private void DrawTabBar(float x, float y, float width, float height) => TabDrawer.DrawTabs(
        new Rect(x, y, width, height),
        [.. tabs.Select(tab => new TabRecord(tab.Name, () => currentTab = tab, currentTab == tab))]);
}
