// The game's button gizmo: what its click does (action). The mod's gizmo patch of the individual protection fills it in
// with the opening of the kind's settings window; outside the game the harness does not press it.
namespace Verse
{
    public class Command_Action : Command
    {
        public Action? action;
    }
}
