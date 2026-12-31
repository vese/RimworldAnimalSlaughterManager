// A stand-in for the game's TooltipHandler and TipSignal: the button of the slaughter manager on the Animals tab
// (Patch_AnimalsTab_Button) gives its tooltip through them. Vanilla's namespaces, names and parameters — a call names
// the optional parameters too. Outside the game no tooltip is drawn: the text of the call is remembered (Tips) — a
// harness judges by the texts what the frame hung.
using System.Collections.Generic;
using UnityEngine;

namespace Verse
{
    public struct TipSignal
    {
        public string text;

        public TipSignal(string text)
        {
            this.text = text;
        }

        public static implicit operator TipSignal(string value) => new(value);

        public static implicit operator TipSignal(TaggedString value) => new(value.Resolve());
    }

    public static class TooltipHandler
    {
        /// <summary>The texts of the tooltips the frame hung, in the order of the frame; the rects are not kept — a table
        /// that judges a placing of its own asks the widgets for their rects.</summary>
        public static List<string?> Tips { get; } = new();

        public static void TipRegion(Rect rect, TipSignal tip)
        {
            Tips.Add(tip.text);
        }

        public static void TipRegion(Rect rect, string text, int priority = -1)
        {
            Tips.Add(text);
        }
    }
}
