using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The individually protected animals of a game, by thing ID. Kept by the game's component (<see cref="ASM_GameComp"/>),
/// one for the whole game: an animal keeps its thing ID wherever it goes — another map, a caravan, a transport pod, a
/// gravship —, so the protection is the animal's and travels with it. Before the protection became the game's, each map's component kept its own
/// records (<see cref="LegacySavedProtection"/> reads them, <see cref="ASM_MapComp"/> hands them over at the load of
/// the map).
/// </summary>
public class IndividualProtectionSettings : IExposable
{
    public HashSet<int> protectedPawnIDs = [];

    public bool Any => protectedPawnIDs.Count > 0;

    public bool IsProtected(Pawn p) => p != null && protectedPawnIDs.Contains(p.thingIDNumber);

    public void Toggle(Pawn p)
    {
        if (p == null)
        {
            return;
        }

        if (!protectedPawnIDs.Add(p.thingIDNumber))
        {
            protectedPawnIDs.Remove(p.thingIDNumber);
        }

        // Toggling changes the slaughter list — invalidate every settings cache.
        SettingsChangeTracker.Raise();
    }

    /// <summary>
    /// Takes records that were kept elsewhere — those of a save written before the protection became the game's
    /// (<see cref="ASM_MapComp.FinalizeInit"/>). They are already the player's choice, made when it was last asked: the
    /// lists are rebuilt as every map is loaded anyway, so nobody is told.
    /// </summary>
    public void Adopt(IEnumerable<int> ids)
    {
        foreach (var id in ids)
        {
            protectedPawnIDs.Add(id);
        }
    }

    public void ExposeData()
    {
        Scribe_Collections.Look(ref protectedPawnIDs, "protectedPawnIDs", LookMode.Value);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            protectedPawnIDs ??= [];
        }
    }
}
