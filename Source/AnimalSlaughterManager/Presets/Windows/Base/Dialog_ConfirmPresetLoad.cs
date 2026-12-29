using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The question of a Load of a preset of a broader scope: the game's message box — the text, «Load» and «No» — with
/// the rows of the choice of the load source under the text (PresetLoadChoice): the caption at the left, the button
/// of the options at the right — a click opens the game's float menu, over the question. One option is no choice:
/// the button shows it and does not press. «No», Esc and the cross change nothing, as in the box without the rows;
/// the question leaves with the preset window that asked it (Dialog_PresetBrowser.PreClose).
/// </summary>
public sealed class Dialog_ConfirmPresetLoad : Dialog_MessageBox
{
    /// <summary>The air over the rows and under them; a row is a button high, the rows a gap apart.</summary>
    private const float RowsGap = 10f;

    /// <summary>The width of the game's message box (Dialog_MessageBox.InitialSize); its height is not taken — the
    /// window is as tall as its text and the rows.</summary>
    private const float BoxWidth = 640f;

    private readonly PresetLoadChoice choice;

    // The text's height, measured when the window opens: the window is sized by it (InitialSize) and the rows stand under it.
    private readonly float textHeight;

    /// <summary>The rows of the choice the window shows and the source they add up to — as the window was asked with them.</summary>
    public PresetLoadChoice Choice => choice;

    /// <param name="confirmed">What «Load» does: the load of the preset with the source chosen by then
    /// (PresetLoadChoice.Source — read at the confirming, not at the asking).</param>
    public Dialog_ConfirmPresetLoad(TaggedString text, PresetLoadChoice choice, Action confirmed)
        : base(text, ASMKeys.LoadPreset.Translate(), confirmed, ASMKeys.No.Translate(), null, null, false, null, delegate { })
    {
        this.choice = choice;
        doCloseX = true;

        // The text is measured as the game's box measures it: in the small font, in the width the box gives it (the inner
        // width less its scroll bar). Taken once, where the window is yet to be sized by it (InitialSize).
        var font = Text.Font;
        Text.Font = GameFont.Small;
        textHeight = Text.CalcHeight(text.ToString(), BoxWidth - 2f * Margin - UIConstants.ScrollbarWidth);
        Text.Font = font;
    }

    /// <summary>
    /// The game's box, as wide as it makes it and as tall as its text and the rows take: the text, a gap, the rows a
    /// gap apart, a gap, the buttons.
    /// </summary>
    public override Vector2 InitialSize => new(BoxWidth,
        2f * Margin + textHeight + RowsGap + choice.Rows.Count * UIConstants.ButtonHeight + Mathf.Max(0, choice.Rows.Count - 1) * UIConstants.GapY + RowsGap + ButtonHeight);

    /// <summary>
    /// The game's box — the text and its buttons — in the whole rect, then the rows between the text and the buttons.
    /// The box is drawn in the whole rect and in no shorter one: its buttons are tied to the low edge of the rect and
    /// a shorter rect would raise them, the rows under them.
    /// </summary>
    public override void DoWindowContents(Rect inRect)
    {
        base.DoWindowContents(inRect);
        var font = Text.Font;
        Text.Font = GameFont.Small;
        var rects = GetRowRects(inRect);

        for (var i = 0; i < rects.Count; i++)
        {
            DrawRow(rects[i], choice.Rows[i]);
        }

        Text.Font = font;
    }

    /// <summary>
    /// The rects of the rows: under the text — a gap over them —, each a button high, a gap apart, in the width of the
    /// box's text; the window is tall enough for them to end a gap above the buttons (InitialSize). The one method
    /// for the drawing and for the check of the layout.
    /// </summary>
    public IReadOnlyList<Rect> GetRowRects(Rect inRect)
    {
        var rows = choice.Rows;
        var rects = new Rect[rows.Count];
        var top = inRect.y + textHeight + RowsGap;

        for (var i = 0; i < rows.Count; i++)
        {
            rects[i] = new Rect(inRect.x, top + i * (UIConstants.ButtonHeight + UIConstants.GapY), inRect.width, UIConstants.ButtonHeight);
        }

        return rects;
    }

    // A row: the caption at the left, the button of the options at the right — as wide as a third of the row; the
    // caption's line is set to the middle of the row's height. With one option the button shows it, disabled.
    private static void DrawRow(Rect rect, PresetLoadRow row)
    {
        var buttonWidth = rect.width / 3f;
        var lineTop = rect.y + (rect.height - Text.LineHeight) / 2f;
        Widgets.Label(new Rect(rect.x, lineTop, rect.width - buttonWidth - UIConstants.GapX, Text.LineHeight), row.Caption);
        Dropdown.Draw(rect.xMax - buttonWidth, rect.y, buttonWidth, row.CurrentLabel, row.MenuOptions(), row.IsPressable);
    }
}
