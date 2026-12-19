using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The game's individual protection for whoever asks — the slaughter list, the gizmo, the column and the map component
/// that hands over the records of an old save. The store is looked up in the current game at every ask: the game is
/// replaced without telling anyone (another save, a new game, the main menu), and a reference kept from the game before
/// would answer for the game before. Outside a game — the main menu, a table without one — there is no protection.
/// </summary>
public static class IndividualProtectionHelper
{
    /// <summary>The protection of the game being played; null outside a game.</summary>
    public static IndividualProtectionStore? Protection =>
        Current.Game?.GetComponent<ASM_GameComp>()?.individualProtection;

    public static bool IsProtected(Pawn pawn) => Protection?.IsProtected(pawn) ?? false;

    /// <summary>Switches the animal's protection; outside a game there is nothing to switch.</summary>
    public static void Toggle(Pawn pawn) => Protection?.Toggle(pawn);

    /// <summary>
    /// Whether a colony animal standing on the map is individually protected — the only thing of the protection that
    /// makes the mod's list stand in for the game's on a map (<see cref="SlaughterListBuilder.ReplacesGameList"/>): the
    /// game's list takes the colony animals of the map alone, so an animal protected elsewhere, or not on a map at all,
    /// is no reason to replace it here. The store is taken once, before the animals are walked: the question comes at
    /// every request of the slaughter list.
    /// </summary>
    public static bool HasProtectedOnMap(Map map)
    {
        var protection = Protection;

        return protection != null && (map?.mapPawns?.SpawnedColonyAnimals.Any(pawn => protection.IsProtected(pawn)) ?? false);
    }
}
