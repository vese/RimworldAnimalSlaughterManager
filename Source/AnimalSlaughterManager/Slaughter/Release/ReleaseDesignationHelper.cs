using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Brings the game's designations «Release to the wild» of a map in line with the map's release list — the surplus
/// of the kinds set to release it rather than slaughter it (surplus-release.md). The mod only sets and removes the
/// designation; the work, the message and the thought are the game's own (WorkGiver_ReleaseAnimalsToWild).
/// </summary>
public static class ReleaseDesignationHelper
{
    /// <summary>How often a map marked dirty asks for its lists, so that a designation stands before a colonist
    /// looks for the work (ASM_MapComp.MapComponentTick).</summary>
    public const int SyncIntervalTicks = 60;

    /// <summary>
    /// Whether a map has designations of the mod to bring in line: a kind in the release mode, or a designation of
    /// the mod's still standing.
    /// </summary>
    public static bool IsInUse(SlaughterSettings settings, List<Pawn> own) =>
        own.Count > 0 || settings.kindSettings.Values.Any(kind => kind != null && kind.surplusAction == SurplusAction.Release);

    /// <summary>
    /// Sets the designation on every animal of <paramref name="release"/> that has neither it nor the game's
    /// «Slaughter» one — the player's hand is stronger, as the game's own slaughter designator leaves a release alone —
    /// and removes the designation the mod gave an animal of <paramref name="previous"/> that is no longer in the list,
    /// while the animal is still on this map. A designation the player set by hand to an animal that was not in the
    /// mod's list is left alone both ways. Returns the animals whose designation is the mod's own: the next call's
    /// previous.
    /// </summary>
    public static List<Pawn> Sync(Map map, List<Pawn> release, List<Pawn> previous)
    {
        var manager = map.designationManager;
        var own = new List<Pawn>(release.Count);

        foreach (var pawn in previous)
        {
            if (pawn.Map == map && !release.Contains(pawn))
            {
                var designation = manager.DesignationOn(pawn, DesignationDefOf.ReleaseAnimalToWild);

                if (designation != null)
                {
                    manager.RemoveDesignation(designation);
                }
            }
        }

        foreach (var pawn in release)
        {
            if (manager.DesignationOn(pawn, DesignationDefOf.ReleaseAnimalToWild) != null)
            {
                // The one the mod set last time is still its own; one that came from nowhere is the player's.
                if (previous.Contains(pawn))
                {
                    own.Add(pawn);
                }

                continue;
            }

            // Off this map — nothing to designate; under the player's «Slaughter» — left to it.
            if (pawn.Map != map || manager.DesignationOn(pawn, DesignationDefOf.Slaughter) != null)
            {
                continue;
            }

            manager.AddDesignation(new Designation(pawn, DesignationDefOf.ReleaseAnimalToWild));
            own.Add(pawn);
        }

        return own;
    }
}
