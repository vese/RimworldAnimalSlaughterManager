using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The asking before a change of a global age direction (the "General" tab, GlobalSettingsChangeHelper): the vanilla
/// message box — the text, «Confirm» and «GoBack» — with the lists of the kinds the change reaches and does not
/// reach under the text — a list with nothing in it is not drawn —, and one more row over its buttons, the
/// "don't show again" box.
/// Confirmed with the box ticked, it turns the asking off (ASMSettings.confirmGlobalChange) and writes the mod's
/// settings at once: the game writes them only where they are asked for, and this window is not the mod's settings
/// window. The mod's settings window turns the asking back on. The window that opened the asking closes it with
/// itself (Dialog_KindSlaughterSettings.PreClose).
/// </summary>
public class Dialog_ConfirmGlobalChange : Dialog_MessageBox
{
    /// <summary>The row of the box: the vanilla height of a row with a labeled checkbox, and the gap between it and the buttons.</summary>
    private const float BoxRowHeight = 28f;
    private const float BoxRowGap = 6f;

    /// <summary>The width of the game's message box (Dialog_MessageBox.InitialSize); its height is not taken — the window is as tall as its contents.</summary>
    private const float BoxWidth = 640f;

    // The lists under the text of the box: the air over them and under them, and the air between the two lists.
    // A line of the lists is a line of the small font with the mod's padding (lineHeight).
    private const float ListsGap = 10f;
    private const float KindIndent = 2f * UIConstants.GapX;

    /// <summary>
    /// What the lists keep when the screen has no more room: three lines — a title and two kinds. A lower window
    /// would take the lists away altogether.
    /// </summary>
    private const float ListsLeastLines = 3f;

    /// <summary>
    /// The most the lists take however many kinds there are: ten lines — the titles and the lines of kinds together,
    /// the air between the lists not counted. More kinds do not make the window taller: the lists scroll, as in a
    /// window of the game with a list — its size stands and the list scrolls inside.
    /// </summary>
    private const float ListsMostLines = 10f;

    private readonly Answer answer;

    // The game's line of the small font with the mod's padding, read when the window opens: the lists are measured
    // in it (InitialSize) and drawn in it.
    private readonly float lineHeight;

    public Dialog_ConfirmGlobalChange(TaggedString text, (List<ThingDef> Reached, List<ThingDef> NotReached) kinds, int kindsWithoutSettings, Action confirmedAct)
        : this(new Answer(text, kinds, kindsWithoutSettings, confirmedAct))
    {
    }

    // The base constructor names the confirm actions before the dialog exists: they are the answer's, and the answer
    // keeps the state of the box and the lists for the same reason.
    private Dialog_ConfirmGlobalChange(Answer answer)
        : base(answer.Text, "Confirm".Translate(), answer.Confirm, "GoBack".Translate(), null, null, false, answer.Confirm, static delegate { })
    {
        this.answer = answer;

        // The measures of the game's box, taken as it takes them: in the small font, the text in the width the box
        // gives it (the window's inner width less its scroll bar). Taken once here, where the window is still to be
        // sized by them (InitialSize); the box measures its text again on its own, drawing.
        var font = Text.Font;
        Text.Font = GameFont.Small;
        lineHeight = Text.LineHeight + 2f * UIConstants.TextPaddingY;
        answer.Measure(Text.CalcHeight(answer.Text.ToString(), BoxWidth - 2f * Margin - UIConstants.ScrollbarWidth), lineHeight);
        Text.Font = font;
    }

    /// <summary>The "don't show again" box of the asking: unticked when the window opens.</summary>
    public bool DontShowAgain
    {
        get => answer.dontShowAgain;
        set => answer.dontShowAgain = value;
    }

    /// <summary>The kinds the change reaches — the first list, as the asking shows it; the kinds without settings of their own among them take it through the globals, not from the confirming.</summary>
    public IReadOnlyList<ThingDef> GetReachedKinds() => answer.kinds.Reached;

    /// <summary>The kinds the change does not reach — the second list, as the asking shows it.</summary>
    public IReadOnlyList<ThingDef> GetNotReachedKinds() => answer.kinds.NotReached;

    /// <summary>The kinds without settings of their own that the change reaches and the lists do not name: the first list tells their number in its last line.</summary>
    public int GetKindsWithoutSettingsCount() => answer.kindsWithoutSettings;

    /// <summary>
    /// The «Confirm» button and Enter: the change is made, and with the box ticked the asking is turned off and the
    /// mod's settings written. The window closes after it, as after either button of a message box.
    /// </summary>
    public void Confirm() => answer.Confirm();

    /// <summary>
    /// The window of the game's box, as wide as the game makes it and as tall as the text, the lists and the row of
    /// the box take — but no taller than ten lines of the lists (ListsMostLines), and leaving the screen's margins
    /// above and below itself: then the lists keep what is left of the room, as long as that is three lines
    /// (ListsLeastLines); on a screen with less room than that the three lines win and the window goes over the
    /// margins. (The window's own two margins are counted outside the lists: hence the screen's four.) With no
    /// list to draw the lists take no line at all.
    /// </summary>
    public override Vector2 InitialSize => new(BoxWidth, 2f * Margin + answer.textHeight + 2f * ListsGap + (answer.HasLists() ? Mathf.Max(ListsLeastLines * lineHeight, Mathf.Min(Mathf.Min(answer.ListsHeight, UI.screenHeight - 4f * Margin - answer.textHeight - 2f * ListsGap - BoxRowGap - BoxRowHeight - ButtonHeight), answer.GetListsMostHeight(lineHeight))) : 0f) + BoxRowGap + BoxRowHeight + ButtonHeight);

    /// <summary>
    /// The vanilla box — the text and its buttons — in the whole rect, then the lists of the kinds between the text
    /// and the row of the box, and the row right over the buttons: as the checkboxes stand in the game's own
    /// Dialog_ConfirmModUpload. The box keeps its place — the buttons in the last ButtonHeight of the rect, the text
    /// from the top of the rect down to them —, and the lists take the room under the text down to the row, a gap
    /// on either side. Neither is drawn in a shorter rect: the box's buttons are tied to the low edge of the rect and
    /// would rise together with the text, the row under them.
    /// The lists are drawn in the small font they were measured in, whatever font the box leaves after its text — in
    /// 1.7 the small one, which the box does not give back —; the font is returned as it was found, as in the
    /// constructor.
    /// </summary>
    public override void DoWindowContents(Rect inRect)
    {
        base.DoWindowContents(inRect);
        var font = Text.Font;
        Text.Font = GameFont.Small;
        DrawLists(new Rect(inRect.x, inRect.y + answer.textHeight + ListsGap, inRect.width, GetBoxRowTop(inRect) - inRect.y - answer.textHeight - 2f * ListsGap));
        Text.Font = font;
        Widgets.CheckboxLabeled(new Rect(inRect.x, GetBoxRowTop(inRect), inRect.width, BoxRowHeight), ASMKeys.ConfirmGlobalChangeDontShowAgain.Translate(), ref answer.dontShowAgain);
    }

    /// <summary>The top of the row of the box: a gap above the buttons.</summary>
    private static float GetBoxRowTop(Rect inRect) => inRect.height - ButtonHeight - BoxRowGap - BoxRowHeight;

    // Both lists in one scroll view, the reached kinds first — each one that has a line to show: a list with
    // neither a kind to name nor a number to tell is not drawn and takes no line. Each title stays with its kinds,
    // and the scroll bar is spent on the lists alone — what does not fit scrolls, as in the mod's other lists
    // (PresetList). With neither list there is no scroll view.
    private void DrawLists(Rect rect)
    {
        if (!answer.HasLists())
        {
            return;
        }

        var view = new Rect(0f, 0f, rect.width - UIConstants.ScrollbarWidth, Mathf.Max(answer.ListsHeight, rect.height));
        Widgets.BeginScrollView(rect, ref answer.scroll, view);
        var y = 0f;

        if (answer.HasFirstList())
        {
            y = DrawList(view, y, ASMKeys.ConfirmGlobalChangeReached.Translate(answer.GetReachedCount()), answer.kinds.Reached, answer.GetNumberLine()) + ListsGap;
        }

        if (answer.HasSecondList())
        {
            DrawList(view, y, ASMKeys.ConfirmGlobalChangeNotReached.Translate(answer.kinds.NotReached.Count), answer.kinds.NotReached);
        }

        Widgets.EndScrollView();
    }

    /// <summary>
    /// One list in the view — one that is drawn, and so has a kind to name or a number to tell: its title with
    /// the number of the kinds, then a line per kind, and the line of the number of the kinds without settings of
    /// their own under them, when the asking has one: it belongs to the kinds of this list. A kind's line is the
    /// kind's label in one line: the game's label with an ellipsis, which cuts a name too long for the line instead
    /// of wrapping it over the next kind, as the lines are measured one line each. Returns the low edge of what was
    /// drawn.
    /// </summary>
    private float DrawList(Rect view, float y, TaggedString title, List<ThingDef> kinds, string? number = null)
    {
        Widgets.Label(new Rect(view.x, y, view.width, Text.LineHeight), title);
        y += lineHeight;
        var line = new Rect(view.x + KindIndent, y, view.width - KindIndent, Text.LineHeight);

        foreach (var kind in kinds)
        {
            Widgets.LabelEllipses(line, kind.LabelCap.ToString());
            line.y += lineHeight;
        }

        if (number != null)
        {
            Widgets.Label(line, number);
            line.y += lineHeight;
        }

        return line.y;
    }

    private sealed class Answer
    {
        public bool dontShowAgain;
        public Vector2 scroll;

        private readonly Action confirmedAct;
        public readonly int kindsWithoutSettings;

        public Answer(TaggedString text, (List<ThingDef> Reached, List<ThingDef> NotReached) kinds, int kindsWithoutSettings, Action confirmedAct)
        {
            Text = text;
            this.kinds = kinds;
            this.kindsWithoutSettings = kindsWithoutSettings;
            this.confirmedAct = confirmedAct;
        }

        public TaggedString Text { get; }

        public (List<ThingDef> Reached, List<ThingDef> NotReached) kinds;

        /// <summary>The height of the text of the box in the small font.</summary>
        public float textHeight;

        /// <summary>The height of the lists as drawn: the titles, the lines — one for the number — and the air between them when both are drawn; a list that is not drawn takes none of it.</summary>
        public float ListsHeight;

        /// <summary>The text of the last line of the first list: the number of the kinds without settings of its own — null when there is no such kind.</summary>
        public string? GetNumberLine() => kindsWithoutSettings > 0 ? ASMKeys.ConfirmGlobalChangeKindsWithoutSettings.Translate(kindsWithoutSettings).ToString() : null;

        /// <summary>The number in the title of the first list: the kinds it names by a line and the kinds without settings of its own that its last line tells.</summary>
        public int GetReachedCount() => kinds.Reached.Count + kindsWithoutSettings;

        /// <summary>Whether the first list is drawn: it has a kind to name or a number to tell.</summary>
        public bool HasFirstList() => kinds.Reached.Count > 0 || kindsWithoutSettings > 0;

        /// <summary>Whether the second list is drawn: it has a kind to name.</summary>
        public bool HasSecondList() => kinds.NotReached.Count > 0;

        /// <summary>Whether there is a list to draw at all.</summary>
        public bool HasLists() => HasFirstList() || HasSecondList();

        /// <summary>
        /// The most the lists take: ten lines, and the air between them when both are drawn — it is not counted
        /// in the ten, and with one list there is none.
        /// </summary>
        public float GetListsMostHeight(float lineHeight) => ListsMostLines * lineHeight + (HasFirstList() && HasSecondList() ? ListsGap : 0f);

        public void Measure(float textHeight, float lineHeight)
        {
            this.textHeight = textHeight;
            ListsHeight = (GetLineCount(HasFirstList(), kinds.Reached, kindsWithoutSettings > 0) + GetLineCount(HasSecondList(), kinds.NotReached, false)) * lineHeight + (HasFirstList() && HasSecondList() ? ListsGap : 0f);
        }

        /// <summary>The lines of one list: none when it is not drawn; else its title, a line per kind and the number's line when there is one.</summary>
        private static int GetLineCount(bool drawn, List<ThingDef> kinds, bool hasNumber) => drawn ? 1 + kinds.Count + (hasNumber ? 1 : 0) : 0;

        public void Confirm()
        {
            confirmedAct();

            if (dontShowAgain)
            {
                ASMMod.Settings.confirmGlobalChange = false;

                // At once: the game writes a mod's settings only where they are asked for — the mod's settings
                // window on closing, and the options window — and neither is open here.
                ASMMod.Settings.Write();
            }
        }
    }
}
