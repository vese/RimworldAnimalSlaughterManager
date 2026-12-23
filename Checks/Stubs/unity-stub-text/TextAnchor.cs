// A stand-in for UnityEngine.TextRenderingModule: the alignment a text button may draw its label in. The patch of
// the Animals tab (Patch_AnimalsTab_Button) names TextAnchor in the signature of the game's Widgets.ButtonText whose
// call it skips, and the mod's assembly binds the type to this module, not to CoreModule. Only the type: nothing is
// drawn.
namespace UnityEngine
{
    public enum TextAnchor
    {
        UpperLeft,
        UpperCenter,
        UpperRight,
        MiddleLeft,
        MiddleCenter,
        MiddleRight,
        LowerLeft,
        LowerCenter,
        LowerRight
    }
}
