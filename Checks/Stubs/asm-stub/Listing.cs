// Stand-ins for the game's Listing and Listing_Standard: the settings window of a mod's entry class lists its
// checkboxes through them, and the calls of a mod name both classes — Begin and End are declared in Listing,
// CheckboxLabeled in Listing_Standard. Outside the game nothing is drawn and no rect is laid out: Begin forgets the
// previous frame, CheckboxLabeled records its call and its tooltip and — when the table queued a click on its label
// (Clicks) — ticks the box back, as a click on the row does in the game on the frame of the click.
using System.Collections.Generic;
using UnityEngine;

namespace Verse
{
    public abstract class Listing
    {
        public virtual void Begin(Rect rect) { }

        public virtual void End() { }
    }

    public class Listing_Standard : Listing
    {
        /// <summary>The labels of the boxes the next CheckboxLabeled calls tick: one click each, then the label is gone.</summary>
        public static HashSet<string> Clicks { get; } = new();

        /// <summary>The boxes of the frame: their labels and whether they were ticked when drawn.</summary>
        public static List<(string Label, bool Ticked)> Boxes { get; } = new();

        /// <summary>The tooltips of the boxes of the frame: the label of the box and the text of its tooltip, null without one.</summary>
        public static List<(string Label, string? Tooltip)> Tips { get; } = new();

        public override void Begin(Rect rect)
        {
            Boxes.Clear();
            Tips.Clear();
        }

        public void CheckboxLabeled(string label, ref bool checkOn, string? tooltip = null, float height = 0f, float labelPct = 1f)
        {
            Boxes.Add((label, checkOn));
            Tips.Add((label, tooltip));

            if (Clicks.Remove(label))
            {
                checkOn = !checkOn;
            }
        }
    }
}
