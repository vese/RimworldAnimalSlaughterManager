// Stand-ins for the game's Listing and Listing_Standard: the settings window of a mod's entry class lists its
// checkboxes and its buttons through them, and the calls of a mod name both classes — Begin, End and Gap are
// declared in Listing, CheckboxLabeled and ButtonText in Listing_Standard. Outside the game nothing is drawn and
// no rect is laid out: Begin forgets the previous frame, CheckboxLabeled records its call and its tooltip and — when the table
// queued a click on its label (Clicks) — ticks the box back, as a click on the row does in the game on the frame
// of the click; ButtonText records its call and tells the click queued on its label the same way.
using System.Collections.Generic;
using UnityEngine;

namespace Verse
{
    public abstract class Listing
    {
        // Vanilla Listing.curY: where the next row of the frame begins. Begin sets it at the top of the rect; GetRect hands
        // a row out and moves it on, Gap moves it on alone. Only the rows a mod asks for by their height are laid out
        // (GetRect); the checkboxes and the buttons of the listing record themselves and lay nothing out.
        public float curY;

        public float ColumnWidth { get; private set; }

        public virtual void Begin(Rect rect)
        {
            curY = rect.y;
            ColumnWidth = rect.width;
        }

        public virtual void End() { }

        public void Gap(float gapHeight = 12f)
        {
            curY += gapHeight;
        }

        public Rect GetRect(float height, float widthPct = 1f)
        {
            var rect = new Rect(0f, curY, ColumnWidth * widthPct, height);
            curY += height;

            return rect;
        }
    }

    public class Listing_Standard : Listing
    {
        /// <summary>The labels of the boxes the next CheckboxLabeled calls tick and of the buttons the next ButtonText
        /// calls press: one click each, then the label is gone.</summary>
        public static HashSet<string> Clicks { get; } = new();

        /// <summary>The boxes of the frame: their labels and whether they were ticked when drawn.</summary>
        public static List<(string Label, bool Ticked)> Boxes { get; } = new();

        /// <summary>The tooltips of the boxes of the frame: the label of the box and the text of its tooltip, null without one.</summary>
        public static List<(string Label, string? Tooltip)> Tips { get; } = new();
        /// <summary>The labels of the buttons of the frame (ButtonText), in the order of the frame.</summary>
        public static List<string> Buttons { get; } = new();

        /// <summary>The sliders of the frame (SliderLabeled), in its order: the label of the row, the value drawn and the bounds of the slider.</summary>
        public static List<(string Label, float Value, float Min, float Max)> Sliders { get; } = new();

        /// <summary>The values the next SliderLabeled calls with these labels return: one value each, then it is gone — as the
        /// clicks of the boxes (Clicks). A label carries the value it was drawn with, so a queued value is keyed by the label
        /// of the frame before the change.</summary>
        public static Dictionary<string, float> SliderValues { get; } = new();

        /// <summary>Everything the frame drew, in its order: a box as "box &lt;label&gt;", a button as "button &lt;label&gt;", a slider as "slider &lt;label&gt;".</summary>
        public static List<string> Drawn { get; } = new();

        public override void Begin(Rect rect)
        {
            base.Begin(rect);
            Boxes.Clear();
            Tips.Clear();
            Buttons.Clear();
            Sliders.Clear();
            Drawn.Clear();
        }

        public void CheckboxLabeled(string label, ref bool checkOn, string? tooltip = null, float height = 0f, float labelPct = 1f)
        {
            Boxes.Add((label, checkOn));
            Tips.Add((label, tooltip));
            Drawn.Add($"box {label}");

            if (Clicks.Remove(label))
            {
                checkOn = !checkOn;
            }
        }

        // Vanilla's signature (checked against 1.7; the 1.6 build takes it the same): the label takes labelPct of the row
        // with the tooltip on it, the slider takes the rest. A value queued on the label (SliderValues) is returned on the
        // frame of the "drag", as the game's widget does; the slider does not round — the mod snaps the value itself.
        public float SliderLabeled(string label, float val, float min, float max, float labelPct = 0.5f, string? tooltip = null)
        {
            Sliders.Add((label, val, min, max));
            Tips.Add((label, tooltip));
            Drawn.Add($"slider {label}");

            return SliderValues.Remove(label, out float queued) ? queued : val;
        }

        // Vanilla's signature, the same in 1.6 and in 1.7. A click queued on the label (Clicks) presses the button:
        // it tells true on the frame of the click, as the game's widget does.
        public bool ButtonText(string label, string? highlightTag = null, float widthPct = 1f)
        {
            Buttons.Add(label);
            Drawn.Add($"button {label}");

            return Clicks.Remove(label);
        }
    }
}
