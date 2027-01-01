// A gizmo at the edge of the screen, as far as the gizmo patch of the individual protection (Patch_PawnGizmos) reaches
// it: the base of the game's commands. Nothing is drawn and no click is taken here — outside the game the harness asks
// the command's own state and runs its own action. The signatures are the game's (the reference assemblies of 1.6 and
// 1.7 agree); the fields the mod fills in are the commands' own (Command.cs, Command_Toggle.cs, Command_Action.cs).
namespace Verse
{
    public abstract class Gizmo
    {
    }
}
