// A stand-in for the game's TooltipHandler and TipSignal: the button of the slaughter manager on the Animals tab
// (Patch_AnimalsTab_Button) gives its tooltip through them. Vanilla's namespaces, names and parameters — a call names
// the optional parameters too. Outside the game no tooltip is drawn: the call is remembered by nobody.
using System;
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
        public static void TipRegion(Rect rect, TipSignal tip)
        {
        }

        public static void TipRegion(Rect rect, Func<string> textGetter, int uniqueId)
        {
        }
    }
}
