// The game's toggle gizmo: what it shows (isActive — asked every frame) and what its click does (toggleAction). The
// mod's gizmo patch of the individual protection fills in both; outside the game the harness asks the first and runs
// the second itself.
namespace Verse
{
    public class Command_Toggle : Command
    {
        public Func<bool>? isActive;

        public Action? toggleAction;
    }
}
