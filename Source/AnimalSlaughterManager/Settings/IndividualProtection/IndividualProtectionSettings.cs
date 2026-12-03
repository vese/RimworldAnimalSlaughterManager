using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The individually protected pawns of a map, by thing ID. Exposed inline by ASM_MapComp — the save format of
/// main.</summary>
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

    public void ExposeData()
    {
        Scribe_Collections.Look(ref protectedPawnIDs, "protectedPawnIDs", LookMode.Value);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            protectedPawnIDs ??= [];
        }
    }
}
