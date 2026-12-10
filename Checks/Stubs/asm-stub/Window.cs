// Vanilla's base of the mod's windows: what a dialog overrides or sets — a table reaches only the members a window
// declares itself. Nothing here draws or closes.
using UnityEngine;

namespace Verse
{
    public class Window
    {
        public bool doCloseX;
        public bool draggable;
        public bool resizeable;

        // Vanilla's only constructor: the mod's windows name its parameter when they call the base.
        public Window(IWindowDrawing? customWindowDrawing = null)
        {
        }

        public virtual Vector2 InitialSize => new(0f, 0f);

        public virtual void DoWindowContents(Rect inRect)
        {
        }

        public virtual void PostClose()
        {
        }
    }
}
