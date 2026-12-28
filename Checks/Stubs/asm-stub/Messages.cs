// What a window's PreClose reports through: the red message and the message box — and the base of a dialog of the
// mod derived from that box (Dialog_ConfirmGlobalChange). Vanilla's namespaces, names and parameters — a call names
// the constructor's optional parameters too, so they are all here; the message is remembered, the box is a window
// the stack keeps, and its fields hold what the constructor was given, as the game's do. Nothing here draws or
// closes; a harness reads the fields and calls the actions itself — and, having told the box to draw, judges the
// place of what the mod added by the rects against the one the box was given (the box only remembers it).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Verse
{
    public class MessageTypeDef : Def
    {
    }

    public static class Messages
    {
        public static List<string> Shown { get; } = new();

        public static void Message(string text, MessageTypeDef def, bool historical = true)
        {
            Shown.Add(text);
        }
    }

    public enum WindowLayer
    {
        GameUI,
        Dialog,
        SubSuper,
        Super
    }

    public class Dialog_MessageBox : Window
    {
        public TaggedString text;
        public string? title;
        public string? buttonAText;
        public Action? buttonAAction;
        public bool buttonADestructive;
        public string? buttonBText;
        public Action? buttonBAction;
        public Action? acceptAction;
        public Action? cancelAction;

        public Dialog_MessageBox(TaggedString text, string? buttonAText = null, Action? buttonAAction = null, string? buttonBText = null, Action? buttonBAction = null, string? title = null, bool buttonADestructive = false, Action? acceptAction = null, Action? cancelAct = null, WindowLayer layer = WindowLayer.Dialog)
        {
            this.text = text;
            this.buttonAText = buttonAText;
            this.buttonAAction = buttonAAction;
            this.buttonADestructive = buttonADestructive;
            this.buttonBText = buttonBText;
            this.buttonBAction = buttonBAction;
            this.title = title;
            this.acceptAction = acceptAction;
            cancelAction = cancelAct;
        }

        // Vanilla's own confirmation (reset-confirm-check reaches it): the buttons are the game's own keys —
        // "Confirm" and "GoBack"; Enter is the confirming (acceptAction), Esc runs an action that does nothing and
        // closes. The parameters are the game's in 1.6 and in 1.7 alike.
        public static Dialog_MessageBox CreateConfirmation(TaggedString text, Action confirmedAct, bool destructive = false, string? title = null, WindowLayer layer = WindowLayer.Dialog) =>
            new Dialog_MessageBox(text, "Confirm".Translate(), confirmedAct, "GoBack".Translate(), null, title, destructive, confirmedAct, delegate { }, layer);

        // The game's own height of the box's buttons (Dialog_MessageBox): they stand in the last ButtonHeight of the rect's height.
        protected const float ButtonHeight = 35f;

        /// <summary>
        /// The rect the box was last told to draw in, as the game's box takes it: its text from the top of the rect to
        /// its low edge less the buttons and the gap before them, its buttons in the last ButtonHeight of the rect's
        /// height. The stand-in draws nothing — it remembers the rect.
        /// </summary>
        public static Rect? DrawnIn { get; private set; }

        public override void DoWindowContents(Rect inRect)
        {
            DrawnIn = inRect;
        }

        /// <summary>Where the buttons of the box stand in the rect it was last told to draw in; nothing before that.</summary>
        public static Rect Buttons => DrawnIn is { } box ? new Rect(box.x, box.height - ButtonHeight, box.width, ButtonHeight) : default;
    }
}

namespace RimWorld
{
    public static class MessageTypeDefOf
    {
        public static Verse.MessageTypeDef NegativeEvent = new();
        public static Verse.MessageTypeDef TaskCompletion = new();
        public static Verse.MessageTypeDef RejectInput = new();
    }
}
