using System;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The slaughter manager window: a grouping mode dropdown at the top left, a table mirroring the vanilla
/// slaughter-management window (SlaughterTable with its header, optional group separators and rows), and a presets
/// row at the bottom.
/// </summary>
public class Dialog_SlaughterManager : MapWindow
{
    // The window's chrome: the frame padding around the table, the grouping row at the top left, the presets row
    // pinned to the bottom and the gap above it.
    private const float WindowFrame = 64f;
    private const float WindowHeight = 680f;
    private const float PresetsRowBottomGap = 2f;
    private const float GroupingWidth = 160f;

    private static float GroupingRowHeight => UIConstants.ButtonHeight;

    // The dropdown takes its two functions as fields: a lambda or a method group would nest a compiler class here.
    private static readonly Func<SlaughterGroupingMode, TaggedString> GroupingLabel = SlaughterGroupingHelper.GetModeLabel;
    private static readonly Action<SlaughterGroupingMode> SetGrouping = SlaughterGroupingHelper.SetMode;

    private readonly ASM_MapComp comp;
    private Vector2 scroll;
    private int paintCol = -1;   // active paint column (-1 = none)
    private bool paintValue;     // what the bonded toggle's drag paints with
    private PregnantSlaughterMode paintMode;   // what the pregnant toggle's drag paints with: the pressed row's mode after its click

    public override Vector2 InitialSize => new(SlaughterColumns.TableWidth + WindowFrame, WindowHeight);

    public Dialog_SlaughterManager(ASM_MapComp comp)
    {
        this.comp = comp;
        doCloseX = true;
        draggable = true;
        resizeable = true;
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Small;

        Dropdown.DrawEnum(
            inRect.x,
            inRect.y,
            Mathf.Min(GroupingWidth, inRect.width),
            ASMMod.Settings.slaughterGroupingMode,
            GroupingLabel,
            SetGrouping);

        // The table fills everything between the grouping row and the presets row.
        var tableTop = inRect.y + GroupingRowHeight;
        var tableBottom = inRect.yMax - UIConstants.ButtonHeight - PresetsRowBottomGap;
        SlaughterTable.Draw(
            new Rect(inRect.x, tableTop, inRect.width, tableBottom - tableTop),
            comp, Map, ref scroll, ref paintCol, ref paintValue, ref paintMode);

        if (Widgets.ButtonText(new Rect(inRect.x, tableBottom + PresetsRowBottomGap, inRect.width, UIConstants.ButtonHeight), ASMKeys.ManagePresets.Translate()))
        {
            Find.WindowStack.Add(new Dialog_SettingsPresetBrowser(comp));
        }
    }
}
