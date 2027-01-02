using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The question of a Load of a preset of a broader scope: the game's message box — of the size of every simple
/// warning of the game, with the text, «Load» and «No» —, and between the text and the buttons the list of
/// everything the preset has that fits (PresetLoadChoice): a row per kind, and under a kind's row that stands open
/// its buckets with their rules — in a special list's window the rules of each kind's list under its name. A rule
/// that does not fit the window's target stands muted (grey). A click on a row's name folds and unfolds what stands
/// under it; a row's button chooses it, and «Load» applies the chosen source. The list scrolls where its rows do not
/// fit. «No», Esc and the cross change nothing, as in the box without the list; the question leaves with the preset
/// window that asked it (Dialog_PresetBrowser.PreClose).
/// </summary>
public sealed class Dialog_ConfirmPresetLoad : Dialog_MessageBox
{
    /// <summary>The air over the list under the text and under it above the buttons' band.</summary>
    private const float RowsGap = 10f;

    /// <summary>A row of the list: a line of the small font high with air around it.</summary>
    public const float RowHeight = 28f;

    /// <summary>How far the rows of a kind's buckets stand in under its name.</summary>
    public const float RowIndent = 24f;

    /// <summary>The width of the game's message box (Dialog_MessageBox.InitialSize): the text is measured in the width the
    /// box gives it.</summary>
    private const float BoxWidth = 640f;

    private const string FoldedMark = "+ ";
    private const string OpenMark = "- ";

    private readonly PresetLoadChoice choice;

    // The text's height, measured when the window opens: the list starts under it.
    private readonly float textHeight;

    private Vector2 scroll;

    /// <summary>The list the window shows and the source its chosen row adds up to — as the window was asked with them.</summary>
    public PresetLoadChoice Choice => choice;

    /// <param name="confirmed">What «Load» does: the load of the preset with the source chosen by then
    /// (PresetLoadChoice.Source — read at the confirming, not at the asking).</param>
    public Dialog_ConfirmPresetLoad(TaggedString text, PresetLoadChoice choice, Action confirmed)
        : base(text, ASMKeys.LoadPreset.Translate(), confirmed, ASMKeys.No.Translate(), null, null, false, null, delegate { })
    {
        this.choice = choice;
        doCloseX = true;

        // The text is measured as the game's box measures it: in the small font, in the width the box gives it (the inner
        // width less its scroll bar).
        var font = Text.Font;
        Text.Font = GameFont.Small;
        textHeight = Text.CalcHeight(text.ToString(), BoxWidth - 2f * Margin - UIConstants.ScrollbarWidth);
        Text.Font = font;
    }

    /// <summary>
    /// The game's box, as it sizes every simple warning: the list takes the room between the text and the buttons and
    /// scrolls where its rows do not fit.
    /// </summary>
    public override Vector2 InitialSize => base.InitialSize;

    /// <summary>
    /// The game's box — the text and its buttons — in the whole rect, then the list between the text and the buttons.
    /// The box is drawn in the whole rect and in no shorter one: its buttons are tied to the low edge of the rect and
    /// a shorter rect would raise them, the list under them.
    /// </summary>
    public override void DoWindowContents(Rect inRect)
    {
        base.DoWindowContents(inRect);
        var font = Text.Font;
        Text.Font = GameFont.Small;
        var list = GetListRect(inRect);
        var rects = GetRowRects(inRect);
        Widgets.BeginScrollView(list, ref scroll, new Rect(0f, 0f, list.width, ViewHeight));

        for (var i = 0; i < rects.Count; i++)
        {
            DrawRow(new Rect(rects[i].x - list.x, rects[i].y - list.y, rects[i].width, rects[i].height), choice.Rows[i]);
        }

        Widgets.EndScrollView();
        Text.Font = font;
    }

    /// <summary>The height of the list's content: its rows, a row high each, packed.</summary>
    private float ViewHeight => choice.Rows.Count * RowHeight;

    /// <summary>
    /// The list's rect: under the text — a gap over it —, ending a gap above the buttons' band (the game's box keeps
    /// its buttons the last ButtonHeight of the rect, its text's rect 5 above them). The one method for the drawing
    /// and for the check of the layout.
    /// </summary>
    public Rect GetListRect(Rect inRect)
    {
        var top = inRect.y + textHeight + RowsGap;

        return new Rect(inRect.x, top, inRect.width, inRect.yMax - ButtonHeight - RowsGap - top);
    }

    /// <summary>
    /// The rects of the rows shown, in the window's coordinates as the list is not scrolled: each a row high, the
    /// buckets indented under their kind, their rules another step in, clear of the scroll bar; the rows that do not
    /// fit the list's rect run under its low edge, where the scroll view cuts them.
    /// </summary>
    public IReadOnlyList<Rect> GetRowRects(Rect inRect)
    {
        var list = GetListRect(inRect);
        var rows = choice.Rows;
        var rects = new Rect[rows.Count];

        for (var i = 0; i < rects.Length; i++)
        {
            var indent = RowIndent * rows[i].Depth;
            rects[i] = new Rect(list.x + indent, list.y + i * RowHeight, list.width - UIConstants.ScrollbarWidth - indent, RowHeight);
        }

        return rects;
    }

    // A row with rows under it: a click on its name folds or unfolds what stands under it — the mark before the name
    // says which way —; where the row has a button of its own, the name alone folds (the button is the game's radio or
    // checkbox at the row's right edge, and the press on it chooses or switches the row). A row without rows under it:
    // the game's radio button with the row's text — a press chooses it —, or the game's labeled checkbox — a press
    // switches it. A rule's row is a plain label, in grey where the rule does not fit the window's target.
    private void DrawRow(Rect rect, PresetLoadRow row)
    {
        if (row.IsFoldable)
        {
            Widgets.DrawHighlightIfMouseover(rect);
            var name = row.IsChoosable || row.IsCheckable ? new Rect(rect.x, rect.y, rect.width - 24f, rect.height) : rect;

            if (Widgets.ButtonInvisible(name))
            {
                choice.Toggle(row);
            }

            Widgets.Label(name, (row.IsExpanded ? OpenMark : FoldedMark) + row.Label.ToString());

            if (row.IsChoosable && Widgets.RadioButton(rect.x + rect.width - 24f, rect.y + rect.height / 2f - 12f, row.IsChosen))
            {
                choice.Select(row);
            }

            if (row.IsCheckable)
            {
                var on = row.IsChecked;

                Widgets.Checkbox(rect.x + rect.width - 24f, rect.y + rect.height / 2f - 12f, ref on);

                if (on != row.IsChecked)
                {
                    choice.ToggleCheck(row);
                }
            }

            return;
        }

        if (row.IsChoosable)
        {
            if (Widgets.RadioButtonLabeled(rect, row.Label.ToString(), row.IsChosen))
            {
                choice.Select(row);
            }

            return;
        }

        if (row.IsCheckable)
        {
            var on = row.IsChecked;

            Widgets.CheckboxLabeled(rect, row.Label.ToString(), ref on);

            if (on != row.IsChecked)
            {
                choice.ToggleCheck(row);
            }

            return;
        }

        var color = GUI.color;

        if (row.IsMuted)
        {
            GUI.color = Color.gray;
        }

        Widgets.Label(rect, row.Label.ToString());
        GUI.color = color;
    }
}
