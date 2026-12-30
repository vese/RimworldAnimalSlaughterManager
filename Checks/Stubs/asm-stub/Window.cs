// Vanilla's base of the mod's windows: what a dialog overrides or sets — a table reaches only the members a window
// declares itself. Nothing here draws. The closing is vanilla's in its steps (Close, OnCloseRequest, PreClose,
// PostClose; the stack does the rest — Menus.cs).
using UnityEngine;

namespace Verse
{
    public class Window
    {
        public bool doCloseX;
        public bool draggable;
        public bool resizeable;
        public bool absorbInputAroundWindow;
        public string? optionalTitle;

        // Vanilla's only constructor: the mod's windows name its parameter when they call the base.
        public Window(IWindowDrawing? customWindowDrawing = null)
        {
        }

        public virtual Vector2 InitialSize => new(0f, 0f);

        // Vanilla's margin of a window, each edge of the four: a window that sizes itself by its contents counts it.
        protected virtual float Margin => 18f;

        // Vanilla's, once a frame for every window of the stack, before anything is drawn.
        public virtual void WindowUpdate()
        {
        }

        public virtual void DoWindowContents(Rect inRect)
        {
        }

        // Vanilla's: the window asks the stack to remove it; the sound is played unless told not to.
        public virtual void Close(bool doCloseSound = true)
        {
            Find.WindowStack.TryRemove(this, doCloseSound);
        }

        // Vanilla's: false keeps the window open.
        public virtual bool OnCloseRequest()
        {
            return true;
        }

        public virtual void PreClose()
        {
        }

        public virtual void PostClose()
        {
        }
    }
}
