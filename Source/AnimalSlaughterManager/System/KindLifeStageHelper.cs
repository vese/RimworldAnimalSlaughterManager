using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Which of a kind's life stages its rule lists may offer, read from the kind's def — the one place both
/// families ask. The game holds a race's stages in its list (race.lifeStageAges — LifeStageAge.def and the
/// age the stage begins at); an animal's current stage is its ageTracker.CurLifeStage, the def itself.
/// Selectable are the extra stages: everything from the first reproductive stage on — the baby and the
/// juvenile before it are what the young buckets already cover. Kindless and for a kind without extra
/// stages there is nothing to offer: a kind whose reproductive stage is its last one has no extra stages —
/// the adult bucket already covers that stage, and its lists offer nothing new.
/// </summary>
internal static class KindLifeStageHelper
{
    /// <summary>The kind's selectable stages, in the race list's order: the first stage with reproductive
    /// and every one after it; a def twice in the list is one stage (its first occurrence). Empty without a
    /// kind, without a race list, without a reproductive stage in it, and for the kind whose reproductive
    /// stage is its last one — no extra stages, nothing new to offer.</summary>
    public static IReadOnlyList<LifeStageDef> GetSelectableStages(ThingDef? kind)
    {
        var defs = kind?.race?.lifeStageAges?.Where(age => age.def != null).Select(age => age.def!).ToList();

        if (defs == null)
        {
            return [];
        }

        var at = defs.FindIndex(def => def.reproductive);

        if (at < 0 || at == defs.Count - 1)
        {
            return [];
        }

        var stages = new List<LifeStageDef>();

        for (var i = at; i < defs.Count; i++)
        {
            if (!stages.Contains(defs[i]))
            {
                stages.Add(defs[i]);
            }
        }

        return stages;
    }

    /// <summary>Whether the stage is one the kind's lists may offer — see <see cref="GetSelectableStages"/>.
    /// The add menu, a preset applied to the kind and a list's copy pasted into another list ask this alike.</summary>
    public static bool IsSelectableStage(ThingDef? kind, LifeStageDef? stage) =>
        stage != null && GetSelectableStages(kind).Contains(stage);

    /// <summary>Whether the def is one of the kind's stages at all — any of the race list's, not only the
    /// selectable ones. The warning about a stage the kind's animals never have is about these alone: a
    /// stage the kind has but its lists do not offer — the adult one of a kind without extra stages, a rule
    /// come from a save — works, and «not» it matches every other animal, so it carries no warning.</summary>
    public static bool IsStageOfKind(ThingDef? kind, LifeStageDef? stage) =>
        stage != null && kind?.race?.lifeStageAges?.Any(age => age.def == stage) == true;
}
