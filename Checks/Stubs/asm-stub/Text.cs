// The game's text holder as far as the mod reaches it outside the game: a window's constants count one line of the
// small font (LineHeight — 20 px), a dialog that sizes itself by its text sets the font before it measures it (Font —
// only remembered) and measures it (CalcHeight) — by the stand-in's rule: CharWidth pixels a character, as many
// characters to a line as the width takes, a line at the least; the anchor the dropdown of a row sets around its label
// and puts back. Nothing here knows the game's fonts or draws.
using System;
using UnityEngine;

namespace Verse
{
    public enum GameFont
    {
        Tiny,
        Small,
        Medium,
        Large
    }

    public static class Text
    {
        public static float LineHeight => 20f;

        /// <summary>A character of the text, as the stand-in counts the lines of a text.</summary>
        public const float CharWidth = 7f;

        /// <summary>The font the game's code sets before it measures or draws; the stand-in only keeps it.</summary>
        public static GameFont Font { get; set; }

        /// <summary>
        /// The height of the text in the width: CharWidth pixels a character, as many characters to a line as the
        /// width takes, a line at the least — and a line is the line of the font standing, as in the game, where the
        /// fonts differ in height: the small one is LineHeight, the medium and the large one are taller. A dialog
        /// that measures its text without setting the small font gets another height.
        /// </summary>
        public static float CalcHeight(string text, float width)
        {
            var line = Font switch { GameFont.Medium => 28f, GameFont.Large => 36f, _ => LineHeight };
            var perLine = Math.Max(1, (int)(width / CharWidth));

            return Math.Max(1, (text.Length + perLine - 1) / perLine) * line;
        }

        public static TextAnchor Anchor { get; set; }
    }
}
