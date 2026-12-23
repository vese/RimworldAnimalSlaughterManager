// The alert at the edge of the screen, as far as the mod's alert of the conflicts in the priority lists overrides it:
// what it answers about its activity and what its description and its click read of the game. The game's drawing and the
// taking of the click are not here — outside the game the click's step is the alert's own static one, which OnClick
// calls and the harness calls. The signatures are the game's (decompiled source); what a harness sets by hand instead
// of the game is said so at it.
using Verse;

namespace RimWorld
{
    public enum AlertPriority : byte
    {
        Medium,
        High,
        Critical
    }

    public struct AlertReport
    {
        public static AlertReport Active => new() { active = true };

        public static AlertReport Inactive => default;

        public bool active;
    }

    public abstract class Alert
    {
        protected AlertPriority defaultPriority;

        public abstract AlertReport GetReport();

        public virtual TaggedString GetExplanation() => default;

        public virtual string GetLabel() => "";

        protected virtual void OnClick()
        {
        }
    }

    // The game's own sounds (the [DefOf] static class SoundDefOf); MapSelected is the one the game plays for a switch of
    // a map made by the player (RimWorld/SoundDefOf.cs:119).
    public static class SoundDefOf
    {
        public static SoundDef MapSelected = new() { defName = "MapSelected" };
    }
}

namespace RimWorld.Planet
{
    // The world renderer's question the alert asks (RimWorld.Planet/WorldRendererUtility.cs:47: WorldSelected — the
    // planet is shown over the current map). In the game it follows the render mode; a harness sets it as the game does
    // when the world is shown and when it is left.
    public static class WorldRendererUtility
    {
        public static bool WorldSelected { get; set; }
    }

    // Vanilla's MapParent (RimWorld.Planet/MapParent.cs:11), the settlement, the caravan, the site a map belongs to: as
    // far as the mod reads a map's name from it — WorldObject.LabelCap, on the base (Menus.cs).
    public class MapParent : WorldObject;
}

namespace Verse
{
    // Vanilla's SoundDef: nothing is played outside the game — the stand-in counts the plays on its def (SoundStarter).
    public class SoundDef : Def
    {
        public int PlaysOnCamera;
    }
}

namespace Verse.Sound
{
    // Vanilla's SoundStarter, as far as a sound is played on the camera (Verse.Sound/SoundStarter.cs: PlayOneShotOnCamera —
    // the extension the mod's assembly names): nothing is played outside the game, the def counts the call.
    public static class SoundStarter
    {
        public static void PlayOneShotOnCamera(this SoundDef soundDef, Map? onlyThisMap = null) => soundDef.PlaysOnCamera++;
    }
}
