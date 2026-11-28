using System.Collections.Generic;

using Verse;

namespace ASM;

/// <summary>The individually protected pawns of a map (by thing ID): the shield column, the
/// pawn gizmo and the slaughter pipeline consult it. Exposed inline by ASM_MapComp — the
/// fields stay direct children of the comp node, keeping the save format of the old saves
/// (where the set lived on the comp itself).</summary>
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
