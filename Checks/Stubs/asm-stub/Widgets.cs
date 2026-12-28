// What a dialog of the mod draws with — the labeled checkbox of the game (Dialog_ConfirmGlobalChange draws its
// "don't show again" row with it). Vanilla's namespaces, names and parameters — a call names the optional parameters
// too, so they are all here. Nothing is drawn: the rect, the label and the state of the box are remembered, and a
// harness judges the placing of the row by its rect against the box's (Messages.cs). A text button remembers its call
// too (the vanilla "Manage auto-slaughter" one of the Animals tab and the slaughter manager's) and answers the click
// queued on its label (Clicks), as the mouse does in the game on the frame of the click.
using System.Collections.Generic;
using UnityEngine;

namespace Verse
{
    public static class Widgets
    {
        /// <summary>
        /// The size of a checkbox of the game: the labeled one is drawn in the 24 px at the right edge of its rect,
        /// in the middle of the rect's height.
        /// </summary>
        public const float CheckboxSize = 24f;

        /// <summary>
        /// Every labeled checkbox drawn since the harness last cleared the list: its rect, its label and whether the
        /// box was ticked at that moment.
        /// </summary>
        public static List<(Rect rect, string label, bool ticked)> LabeledChecks { get; } = new();

        public static bool ButtonText(Rect rect, TaggedString label, bool drawBackground = true, bool doMouseoverSound = true, bool active = true, TextAnchor? overrideTextAnchor = null) =>
            ButtonText(rect, (string)label, drawBackground, doMouseoverSound, active, overrideTextAnchor);

        public static void Label(Rect rect, string label) { }

        public static void Label(Rect rect, TaggedString label) { }

        public static void CheckboxLabeled(Rect rect, string label, ref bool checkOn, bool disabled = false, Texture2D? texChecked = null, Texture2D? texUnchecked = null, bool placeCheckboxNearText = false, bool paintable = false)
        {
            LabeledChecks.Add((rect, label, checkOn));
        }

        /// <summary>
        /// The labels of the buttons the next ButtonText calls press: one click each, then the label is gone.
        /// </summary>
        public static HashSet<string> Clicks { get; } = new();

        /// <summary>
        /// Every text button drawn since the harness last cleared the list: its rect and its label.
        /// </summary>
        public static List<(Rect Rect, string Label)> Buttons { get; } = new();

        /// <summary>
        /// The text button of a row of the game — the dropdown of a row draws its button with it (Ui/Dropdown.cs), the
        /// vanilla "Manage auto-slaughter" one of the Animals tab and the slaughter manager's. Nothing is drawn: the button
        /// remembers its rect and its label (Buttons), tells its label among what the frame drew (Listing_Standard.Drawn,
        /// as "button <label>") and answers the click queued on its label — in Clicks or in the listing's own list
        /// (Listing_Standard.Clicks) — as the mouse does in the game on the frame of the click.
        /// </summary>
        public static bool ButtonText(Rect rect, string label, bool drawBackground = true, bool doMouseoverSound = true, bool active = true, TextAnchor? overrideTextAnchor = null)
        {
            Buttons.Add((rect, label));
            Listing_Standard.Drawn.Add($"button {label}");

            bool pressed = Clicks.Remove(label);

            return Listing_Standard.Clicks.Remove(label) || pressed;
        }
    }
}
