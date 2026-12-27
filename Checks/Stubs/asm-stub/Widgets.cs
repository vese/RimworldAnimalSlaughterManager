// What a dialog of the mod draws with — the labeled checkbox of the game (Dialog_ConfirmGlobalChange draws its
// "don't show again" row with it). Vanilla's namespaces, names and parameters — a call names the optional parameters
// too, so they are all here. Nothing is drawn: the rect, the label and the state of the box are remembered, and a
// harness judges the placing of the row by its rect against the box's (Messages.cs).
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

        /// <summary>
        /// The button of a row of the game (the dropdown of a row draws its button with it, Ui/Dropdown.cs) and the
        /// label. Nothing is drawn: the button records its label among what the frame drew (Listing_Standard.Drawn, as
        /// "button <label>") and tells the click queued on its label (Clicks), as the listing's own button does; the label
        /// records nothing — the order of the frame is told by the boxes and the buttons.
        /// </summary>
        public static bool ButtonText(Rect rect, string label, bool drawBackground = true, bool doMouseoverSound = true, bool active = true, TextAnchor? overrideTextAnchor = null)
        {
            Listing_Standard.Drawn.Add($"button {label}");

            return Listing_Standard.Clicks.Remove(label);
        }

        public static bool ButtonText(Rect rect, TaggedString label, bool drawBackground = true, bool doMouseoverSound = true, bool active = true, TextAnchor? overrideTextAnchor = null) =>
            ButtonText(rect, (string)label, drawBackground, doMouseoverSound, active, overrideTextAnchor);

        public static void Label(Rect rect, string label) { }

        public static void Label(Rect rect, TaggedString label) { }

        public static void CheckboxLabeled(Rect rect, string label, ref bool checkOn, bool disabled = false, Texture2D? texChecked = null, Texture2D? texUnchecked = null, bool placeCheckboxNearText = false, bool paintable = false)
        {
            LabeledChecks.Add((rect, label, checkOn));
        }
    }

    public readonly struct TipSignal
    {
        public TipSignal(string text, int priority = -1)
        {
            Text = text;
        }

        public string? Text { get; }

        public static implicit operator TipSignal(string text) => new(text);

        public static implicit operator TipSignal(TaggedString tagged) => new(tagged.RawText);
    }

    public static class TooltipHandler
    {
        /// <summary>The texts of the tooltips the frame hung, in the order of the frame; the rects are not kept — a table
        /// that judges a placing of its own asks the widgets for their rects.</summary>
        public static List<string?> Tips { get; } = new();

        public static void TipRegion(Rect rect, TipSignal tip) => Tips.Add(tip.Text);

        public static void TipRegion(Rect rect, string text, int priority = -1) => Tips.Add(text);
    }
}
