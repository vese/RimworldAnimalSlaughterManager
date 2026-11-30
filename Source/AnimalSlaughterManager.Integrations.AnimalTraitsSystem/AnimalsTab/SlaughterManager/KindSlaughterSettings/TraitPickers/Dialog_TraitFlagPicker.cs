using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// Two-button trait picker for the priority rule lists: each trait row has a green ✓ ("has") and
/// a red ✗ ("missing") checkbox; "Add selected" hands the (trait, flag) pairs over.
/// </summary>
public class Dialog_TraitFlagPicker(Action<List<(HediffDef def, bool has)>> onPicked) : Dialog_TraitTable
{
    private const float ChecksW = 2f * UIConstants.IconSize;
    private const float CheckSize = 18f;

    // The picked traits with their flag: true — "has", false — "missing".
    private readonly Dictionary<HediffDef, bool> flags = [];

    protected override float LeadingColumnWidth => ChecksW;

    protected override int SelectedCount => flags.Count;

    protected override void DrawLeadingHeaderIcons(Rect rect)
    {
        Text.Anchor = TextAnchor.MiddleCenter;
        Text.Font = GameFont.Tiny;
        GUI.color = Color.green;
        Widgets.Label(new Rect(rect.x, rect.y, UIConstants.IconSize, UIConstants.IconSize), "✓");
        GUI.color = Color.red;
        Widgets.Label(new Rect(rect.x + UIConstants.IconSize, rect.y, UIConstants.IconSize, UIConstants.IconSize), "✗");
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
    }

    protected override void DrawRow(Rect row, TraitTableRow r, List<TraitTableColumn> vis)
    {
        DrawChecks(row, r);
        base.DrawRow(new Rect(row.x + ChecksW, row.y, row.width - ChecksW, row.height), r, vis);
    }

    protected override void Confirm() => onPicked([.. flags.Select(flag => (flag.Key, flag.Value))]);

    // Two paint zones: left = has (green), right = missing (red). A press picks the zone's flag and starts a stroke;
    // a drag gives the zones crossed their own flag.
    private void DrawChecks(Rect row, TraitTableRow r)
    {
        Rect hasZone = new(row.x, row.y, UIConstants.IconSize, row.height);
        Rect missZone = new(row.x + UIConstants.IconSize, row.y, UIConstants.IconSize, row.height);
        bool overHas = Mouse.IsOver(hasZone);
        Rect zone = overHas ? hasZone : missZone;

        if (PaintPress(zone, overHas))
        {
            flags[r.Def] = overHas;
            Event.current.Use();
        }
        else if (PaintDrag(zone, overHas))
        {
            flags[r.Def] = overHas;
        }

        bool picked = flags.TryGetValue(r.Def, out bool has);
        bool isHas = picked && has;
        bool isMissing = picked && !has;

        // Vanilla CheckboxDraw — no color tint, native rendering.
        float checkY = row.y + (row.height - CheckSize) / 2f;
        Rect hasRect = new(row.x + UIConstants.TextPaddingY, checkY, CheckSize, CheckSize);
        Rect missRect = new(row.x + UIConstants.IconSize, checkY, CheckSize, CheckSize);
        TooltipHandler.TipRegion(hasRect, ASMKeys.CondHasTip.Translate());
        TooltipHandler.TipRegion(missRect, ASMKeys.CondMissingTip.Translate());
        Widgets.CheckboxDraw(hasRect.x, hasRect.y, isHas, !isHas, CheckSize);
        Widgets.CheckboxDraw(missRect.x, missRect.y, isMissing, !isMissing, CheckSize);
    }
}
