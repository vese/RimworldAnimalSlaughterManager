using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The individually protected pawns as the saves before the protection became the game's kept them: in each map's own component, under
/// <c>protectedPawnIDs</c> of the comp node — the format of main. Read, never written: when the map is loaded, its
/// component hands the records over to the game's protection (<see cref="ASM_MapComp.FinalizeInit"/>) and empties this
/// set, and the map's node is not written anymore — so a protection lifted on another map does not come back at the
/// next load of this one. A save without the node leaves the set empty.
/// </summary>
public class LegacySavedProtection : IExposable
{
    private HashSet<int> protectedPawnIDs = [];

    /// <summary>The records the save brought, by thing ID; empty once they were handed over.</summary>
    public IReadOnlyCollection<int> IDs => protectedPawnIDs;

    /// <summary>The whole set of records, taken: they go to the caller, and nothing stays here.</summary>
    public HashSet<int> GetAll()
    {
        var taken = protectedPawnIDs;
        protectedPawnIDs = [];
        return taken;
    }

    public void ExposeData()
    {
        // Only the current format is written: the protection of a map is the game's now.
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            return;
        }

        Scribe_Collections.Look(ref protectedPawnIDs, "protectedPawnIDs", LookMode.Value);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            protectedPawnIDs ??= [];
        }
    }
}
