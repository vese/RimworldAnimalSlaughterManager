// The game's text holder as far as the mod reaches it outside the game: a window's constants count one line of the
// small font; the anchor the dropdown of a row sets around its label and puts back. Nothing here knows the game's
// fonts or draws.
using UnityEngine;

namespace Verse
{
    public static class Text
    {
        public static float LineHeight => 20f;

        public static TextAnchor Anchor { get; set; }
    }
}
