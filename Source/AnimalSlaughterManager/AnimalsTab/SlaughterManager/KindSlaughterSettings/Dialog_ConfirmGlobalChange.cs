using System;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The asking before a change of a global age direction (the "General" tab, GlobalSettingsChangeHelper): the vanilla
/// message box — the text, «Confirm» and «GoBack» — over one more row, the "don't show again" box. Confirmed with the
/// box ticked, it turns the asking off (ASMSettings.confirmGlobalChange) and writes the mod's settings at once: the
/// game writes them only where they are asked for, and this window is not the mod's settings window. The mod's
/// settings window turns the asking back on. The window that opened the asking closes it with itself
/// (Dialog_KindSlaughterSettings.PreClose).
/// </summary>
public class Dialog_ConfirmGlobalChange : Dialog_MessageBox
{
    /// <summary>The row of the box: the vanilla height of a row with a labeled checkbox, and the gap above it.</summary>
    private const float BoxRowHeight = 28f;
    private const float BoxRowGap = 6f;

    private readonly Answer answer;

    public Dialog_ConfirmGlobalChange(TaggedString text, Action confirmedAct)
        : this(new Answer(text, confirmedAct))
    {
    }

    // The base constructor names the confirm actions before the dialog exists: they are the answer's, and the answer
    // keeps the state of the box for the same reason.
    private Dialog_ConfirmGlobalChange(Answer answer)
        : base(answer.Text, "Confirm".Translate(), answer.Confirm, "GoBack".Translate(), null, null, false, answer.Confirm, static delegate { })
    {
        this.answer = answer;
    }

    /// <summary>The "don't show again" box of the asking: unticked when the window opens.</summary>
    public bool dontShowAgain
    {
        get => answer.dontShowAgain;
        set => answer.dontShowAgain = value;
    }

    /// <summary>
    /// The «Confirm» button and Enter: the change is made, and with the box ticked the asking is turned off and the
    /// mod's settings written. The window closes after it, as after either button of a message box.
    /// </summary>
    public void Confirm() => answer.Confirm();

    public override void DoWindowContents(Rect inRect)
    {
        // The vanilla box takes all but the room of the row; the row stands under its buttons.
        var box = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - BoxRowGap - BoxRowHeight);
        base.DoWindowContents(box);
        Widgets.CheckboxLabeled(new Rect(inRect.x, box.yMax + BoxRowGap, inRect.width, BoxRowHeight), ASMKeys.ConfirmGlobalChangeDontShowAgain.Translate(), ref answer.dontShowAgain);
    }

    private sealed class Answer
    {
        public bool dontShowAgain;

        private readonly Action confirmedAct;

        public Answer(TaggedString text, Action confirmedAct)
        {
            Text = text;
            this.confirmedAct = confirmedAct;
        }

        public TaggedString Text { get; }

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
