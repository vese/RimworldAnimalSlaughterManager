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

        public static void CheckboxLabeled(Rect rect, string label, ref bool checkOn, bool disabled = false, Texture2D? texChecked = null, Texture2D? texUnchecked = null, bool placeCheckboxNearText = false, bool paintable = false)
        {
            LabeledChecks.Add((rect, label, checkOn));
        }
    }
}
