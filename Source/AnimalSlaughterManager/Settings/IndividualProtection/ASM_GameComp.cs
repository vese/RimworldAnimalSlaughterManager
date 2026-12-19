using Verse;

namespace ASM;

/// <summary>
/// The mod's component of the game: the one place the individual protection is kept
/// (<see cref="IndividualProtectionSettings"/>). Nothing of it belongs to a map — the protection is the animal's, and
/// the animal keeps its thing ID on any map, in a caravan and on a gravship. The game makes the component itself for
/// every game, a new one and a save written without it (<c>Game.FillComponents</c>: an instance of every non-abstract
/// subclass of <see cref="GameComponent"/>), and saves it among the game's components. Asked for through
/// <see cref="IndividualProtectionHelper"/>.
/// </summary>
public class ASM_GameComp : GameComponent
{
    public IndividualProtectionSettings individualProtection = new();

    // The game's constructor of a component (Activator.CreateInstance(type, game)); the game itself is not kept.
    public ASM_GameComp(Game game)
    {
    }

    public override void ExposeData()
    {
        individualProtection.ExposeData();
    }
}
