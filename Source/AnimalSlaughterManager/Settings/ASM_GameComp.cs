using Verse;

namespace ASM;

/// <summary>
/// The mod's component of the game — two stores that belong to no map. The individual protection
/// (<see cref="IndividualProtectionStore"/>): the protection is the animal's, and the animal keeps its thing ID on any
/// map, in a caravan and on a gravship. The stock of a gravship flight (<see cref="GravshipSettingsStore"/>): a copy of
/// the launch map's settings, kept while the ship flies — the launch map may be left behind. The game makes the component
/// itself for every game, a new one and a save written without it (<c>Game.FillComponents</c>: an instance of every
/// non-abstract subclass of <see cref="GameComponent"/>), and saves it among the game's components. Asked for through
/// <see cref="IndividualProtectionHelper"/> and <see cref="GravshipSettingsHelper"/>.
/// </summary>
public class ASM_GameComp : GameComponent
{
    public IndividualProtectionStore individualProtection = new();
    public GravshipSettingsStore gravshipSettings = new();

    // The game's constructor of a component (Activator.CreateInstance(type, game)); the game itself is not kept.
    public ASM_GameComp(Game game)
    {
    }

    public override void ExposeData()
    {
        individualProtection.ExposeData();
        gravshipSettings.ExposeData();
    }
}
