using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>Trait picker for a kind's rules: pick traits, "Add selected" hands their defs over.</summary>
public class Dialog_TraitPicker(ThingDef animal, Action<List<HediffDef>> onPicked) : Dialog_TraitTable(animal)
{
    private const float CheckW = 30f;
    private const float CheckSize = 24f;

    private readonly HashSet<HediffDef> selected = [];

    protected override float LeadingColumnWidth => CheckW;

    protected override int SelectedCount => selected.Count;

    protected override void Confirm() => onPicked([.. selected]);

    protected override void DrawRow(Rect row, TraitTableRow r, List<TraitTableColumn> vis)
    {
        DrawChecks(row, r);
        base.DrawRow(new Rect(row.x + CheckW, row.y, row.width - CheckW, row.height), r, vis);
    }

    // A click over the checkbox and the name toggles the row and starts a stroke; a drag carries the toggled value
    // over the rows crossed.
    private void DrawChecks(Rect row, TraitTableRow r)
    {
        Rect paintZone = new(row.x, row.y, CheckW + TraitTableColumn.NameWidth, row.height);
        bool value = selected.Contains(r.Def);

        if (PaintPress(paintZone, !value))
        {
            SetSelected(r.Def, paintValue);
            Event.current.Use();
        }
        else if (PaintDrag(paintZone, paintValue) && value != paintValue)
        {
            SetSelected(r.Def, paintValue);
        }

        // Draw-only checkbox: ALL input is handled by the paint logic above. Using Widgets.Checkbox
        // here would double-toggle a single click (its own click handler reverts the paint toggle).
        Rect checkbox = new(row.x + UIConstants.GapX - UIConstants.TextPaddingY, row.y + (row.height - CheckSize) / 2f, CheckSize, CheckSize);
        Widgets.CheckboxDraw(checkbox.x, checkbox.y, selected.Contains(r.Def), false, CheckSize);
    }

    private void SetSelected(HediffDef def, bool on)
    {
        if (on)
        {
            selected.Add(def);
        }
        else
        {
            selected.Remove(def);
        }
    }
}
