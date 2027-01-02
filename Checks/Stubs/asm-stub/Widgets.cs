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

        public static void CheckboxLabeled(Rect rect, string label, ref bool checkOn, bool disabled = false, Texture2D? texChecked = null, Texture2D? texUnchecked = null, bool placeCheckboxNearText = false, bool paintable = false)
        {
            LabeledChecks.Add((rect, label, checkOn));
        }

        /// <summary>
        /// Every checkbox without a label drawn since the harness last cleared the list: its rect, the label of the slider
        /// of its row (the last one drawn; empty without a slider before it) and whether the box was ticked at that moment.
        /// </summary>
        public static List<(Rect rect, string row, bool ticked)> Checks { get; } = new();

        /// <summary>
        /// The last checkbox without a label drawn: the label of its row's slider and whether the box was ticked; null
        /// without one — for a harness that holds no reference to the rect of the game.
        /// </summary>
        public static (string row, bool ticked)? LastCheck => Checks.Count == 0 ? null : (Checks[Checks.Count - 1].row, Checks[Checks.Count - 1].ticked);

        /// <summary>
        /// The checkbox of the game without a label (the checkbox of the enabling of a measurement in its weight row).
        /// Vanilla's signature (checked against 1.7). Nothing is drawn: the rect, the row and the state are remembered
        /// (Checks), the row is told among what the frame drew (Listing_Standard.Drawn, as "check &lt;label of the row's
        /// slider&gt;") and the click queued on it — in Listing_Standard.Clicks, by the same line — turns the box, as the
        /// mouse does in the game on the frame of the click.
        /// </summary>
        public static void Checkbox(float x, float y, ref bool checkOn, float size = 24f, bool disabled = false, bool paintable = false, Texture2D? texChecked = null, Texture2D? texUnchecked = null)
        {
            string row = Listing_Standard.Sliders.Count == 0 ? "" : Listing_Standard.Sliders[Listing_Standard.Sliders.Count - 1].Label;
            Checks.Add((new Rect(x, y, size, size), row, checkOn));
            Listing_Standard.Drawn.Add($"check {row}");

            if (Listing_Standard.Clicks.Remove($"check {row}"))
            {
                checkOn = !checkOn;
            }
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

        /// <summary>
        /// Every label drawn since the harness last cleared the list: its rect, its text, whether it was the game's
        /// one-line label with an ellipsis (LabelEllipses), and the font standing when it was drawn.
        /// </summary>
        public static List<(Rect rect, string label, bool ellipsed, GameFont font)> Labels { get; } = new();

        public static void Label(Rect rect, string label)
        {
            Labels.Add((rect, label, false, Text.Font));
        }

        // Vanilla's overload: a call with a TaggedString (a translated key) binds to it.
        public static void Label(Rect rect, TaggedString label)
        {
            Labels.Add((rect, label.ToString(), false, Text.Font));
        }

        // Vanilla's: the label cut with an ellipsis to the width of its rect — one line, however long the text.
        public static void LabelEllipses(Rect rect, string label)
        {
            Labels.Add((rect, label, true, Text.Font));
        }

        /// <summary>
        /// Every scroll view opened since the harness last cleared the list: the rect it was given — what is seen of
        /// it — and the rect of its content; the content taller than the rect scrolls.
        /// </summary>
        public static List<(Rect outRect, Rect viewRect)> ScrollViews { get; } = new();

        public static void BeginScrollView(Rect outRect, ref Vector2 scrollPosition, Rect viewRect, bool showScrollbars = true)
        {
            ScrollViews.Add((outRect, viewRect));
        }

        public static void EndScrollView()
        {
        }
    }
}
