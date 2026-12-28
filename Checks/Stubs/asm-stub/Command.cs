// The base of the game's gizmo commands: what the gizmo patch of the individual protection fills in for its toggle and
// its button — the label, the description and the icon. The game's drawing, its tooltip and its click are not here.
// In the game the fields are settable by the mod as they are here (the reference assemblies of 1.6 and 1.7 agree).
using UnityEngine;

namespace Verse
{
    public abstract class Command : Gizmo
    {
        public string? defaultLabel;

        public string? defaultDesc;

        // Vanilla's is UnityEngine.Texture: an icon may be a Texture2D or a render texture; the mod's gizmos give Texture2D.
        public Texture? icon;
    }
}
