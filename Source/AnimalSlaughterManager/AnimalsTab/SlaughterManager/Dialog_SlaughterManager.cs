using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The slaughter manager window: a table mirroring the vanilla slaughter-management window (SlaughterTable with its
/// header and rows) and a presets row at the bottom.
/// </summary>
public class Dialog_SlaughterManager : Window
{
    // The window's chrome: the frame padding around the table, the presets row pinned to the
    // bottom and the gap above it.
    private const float WindowFrame = 64f;
    private const float WindowHeight = 680f;
    private const float TableTopGap = 12f;
    private const float PresetsRowBottomGap = 2f;

    private readonly ASM_MapComp comp;
    private readonly Map map;
    private Vector2 scroll;
    private int paintCol = -1;   // active paint column (-1 = none)
    private bool paintValue;

    public override Vector2 InitialSize => new(SlaughterColumns.TableWidth + WindowFrame, WindowHeight);

    public Dialog_SlaughterManager(ASM_MapComp comp)
    {
        this.comp = comp;
        map = Find.CurrentMap;
        doCloseX = true;
        draggable = true;
        resizeable = true;
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Small;

        // The table fills everything above the presets row.
        var tableBottom = inRect.yMax - UIConstants.ButtonHeight - PresetsRowBottomGap;
        SlaughterTable.Draw(
            new Rect(inRect.x, inRect.y + TableTopGap, inRect.width, tableBottom - inRect.y - TableTopGap),
            comp, map, ref scroll, ref paintCol, ref paintValue);

        if (Widgets.ButtonText(new Rect(inRect.x, tableBottom + PresetsRowBottomGap, inRect.width, UIConstants.ButtonHeight), ASMKeys.ManagePresets.Translate()))
        {
            Find.WindowStack.Add(new Dialog_SettingsPresetBrowser(comp));
        }
    }
}
