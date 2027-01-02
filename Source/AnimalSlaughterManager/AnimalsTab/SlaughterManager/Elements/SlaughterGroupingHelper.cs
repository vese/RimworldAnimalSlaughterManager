using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Pure classification and grouping logic for the slaughter manager window (<c>Specs/slaughter-manager-window.md</c>,
/// spec 10): classifies kinds by mod, type category, or gatherable body resource, partitions an already-ordered
/// config list into non-empty groups preserving row order, formats group headers, computes scroll content height,
/// and persists mode changes to mod settings.
/// </summary>
internal static class SlaughterGroupingHelper
{
    // Package IDs (case-insensitive) whose kinds belong to the Dragons category in ByType mode.
    private static readonly string[] DragonPackageIds = ["onyxae.dragonsdescent", "ravvy.DD.Void.Addon"];

    public static bool IsDragon(ThingDef? def) =>
        def?.modContentPack?.PackageId is string id && DragonPackageIds.Contains(id, StringComparer.OrdinalIgnoreCase);

    public static bool IsBird(ThingDef? def) =>
        def != null && def.race?.body != null && def.race.body == DefDatabase<BodyDef>.GetNamedSilentFail("Bird");

    public static bool HasBodyResourceComp(ThingDef? def) =>
        def?.comps != null && def.comps.Any(c => c?.compClass != null && typeof(CompHasGatherableBodyResource).IsAssignableFrom(c.compClass));

    public static bool HasGatherableResource(ThingDef? def)
    {
        if (def == null || def.comps == null)
        {
            return false;
        }

        return HasBodyResourceComp(def) || def.GetCompProperties<CompProperties_EggLayer>() != null;
    }

    public static bool IsTrainable(ThingDef? def) =>
        def?.race?.trainability is TrainabilityDef trainability && trainability != TrainabilityDefOf.None;

    public static string GetGroup(SlaughterGroupingMode mode, ThingDef? def)
    {
        if (mode == SlaughterGroupingMode.None)
        {
            return "";
        }

        if (def == null)
        {
            return ASMKeys.GroupOther.Translate();
        }

        if (mode == SlaughterGroupingMode.ByMod)
        {
            return def.modContentPack?.Name is string name && name.Length > 0 ? name : ASMKeys.GroupOther.Translate();
        }

        if (mode == SlaughterGroupingMode.ByType)
        {
            if (IsDragon(def)) return ASMKeys.GroupDragons.Translate();

            if (def.race != null && def.race.Insect) return ASMKeys.GroupInsects.Translate();

            if (IsBird(def)) return ASMKeys.GroupBirds.Translate();

            if (HasGatherableResource(def)) return ASMKeys.GroupGatherable.Translate();

            if (IsTrainable(def)) return ASMKeys.GroupTrainable.Translate();

            return ASMKeys.GroupOther.Translate();
        }

        if (mode == SlaughterGroupingMode.ByResource)
        {
            if (def.comps != null)
            {
                if (def.GetCompProperties<CompProperties_Milkable>() != null) return ASMKeys.GroupMilk.Translate();

                if (def.GetCompProperties<CompProperties_Shearable>() != null) return ASMKeys.GroupWool.Translate();

                if (def.GetCompProperties<CompProperties_EggLayer>() != null) return ASMKeys.GroupEggs.Translate();
            }

            if (HasBodyResourceComp(def)) return ASMKeys.GroupOtherResources.Translate();

            return ASMKeys.GroupOther.Translate();
        }

        return ASMKeys.GroupOther.Translate();
    }

    public static List<(string Label, List<AutoSlaughterConfig> Rows)> GetGroups(
        SlaughterGroupingMode mode,
        List<AutoSlaughterConfig>? ordered,
        IReadOnlyList<ModContentPack>? runningMods)
    {
        if (ordered == null || ordered.Count == 0)
        {
            return [];
        }

        if (mode == SlaughterGroupingMode.None)
        {
            var rows = ordered.Where(c => c?.animal != null).ToList();
            return rows.Count > 0 ? [("", rows)] : [];
        }

        if (mode == SlaughterGroupingMode.ByMod)
        {
            string otherLabel = ASMKeys.GroupOther.Translate();
            var byMod = new SortedDictionary<int, (string Label, List<AutoSlaughterConfig> Rows)>();
            var otherRows = new List<AutoSlaughterConfig>();

            foreach (var config in ordered)
            {
                if (config?.animal == null)
                {
                    continue;
                }

                ModContentPack? pack = config.animal.modContentPack;

                if (pack != null && runningMods != null)
                {
                    int index = runningMods.IndexOf(pack);

                    if (index >= 0 && !string.IsNullOrEmpty(pack.Name))
                    {
                        if (!byMod.TryGetValue(index, out var entry))
                        {
                            entry = (pack.Name, new List<AutoSlaughterConfig>());
                            byMod[index] = entry;
                        }

                        entry.Rows.Add(config);
                        continue;
                    }
                }

                otherRows.Add(config);
            }

            var result = new List<(string Label, List<AutoSlaughterConfig> Rows)>(byMod.Count + (otherRows.Count > 0 ? 1 : 0));

            foreach (var entry in byMod.Values)
            {
                result.Add(entry);
            }

            if (otherRows.Count > 0)
            {
                result.Add((otherLabel, otherRows));
            }

            return result;
        }

        string[] order = mode switch
        {
            SlaughterGroupingMode.ByType =>
            [
                ASMKeys.GroupDragons.Translate(),
                ASMKeys.GroupInsects.Translate(),
                ASMKeys.GroupBirds.Translate(),
                ASMKeys.GroupGatherable.Translate(),
                ASMKeys.GroupTrainable.Translate(),
                ASMKeys.GroupOther.Translate(),
            ],
            SlaughterGroupingMode.ByResource =>
            [
                ASMKeys.GroupMilk.Translate(),
                ASMKeys.GroupWool.Translate(),
                ASMKeys.GroupEggs.Translate(),
                ASMKeys.GroupOtherResources.Translate(),
                ASMKeys.GroupOther.Translate(),
            ],
            _ => [ASMKeys.GroupOther.Translate()],
        };

        var buckets = new List<AutoSlaughterConfig>[order.Length];

        for (int i = 0; i < order.Length; i++)
        {
            buckets[i] = new List<AutoSlaughterConfig>();
        }

        foreach (var config in ordered)
        {
            if (config?.animal == null)
            {
                continue;
            }

            string group = GetGroup(mode, config.animal);
            int bucketIndex = Array.IndexOf(order, group);

            if (bucketIndex < 0)
            {
                bucketIndex = order.Length - 1;
            }

            buckets[bucketIndex].Add(config);
        }

        var groups = new List<(string Label, List<AutoSlaughterConfig> Rows)>(order.Length);

        for (int i = 0; i < order.Length; i++)
        {
            if (buckets[i].Count > 0)
            {
                groups.Add((order[i], buckets[i]));
            }
        }

        return groups;
    }

    public static string GetGroupLabel(string label, int count) => $"{label} ({count})";

    public static float GetContentHeight(SlaughterGroupingMode mode, int rows, int groups) =>
        SlaughterColumns.HeaderH + SlaughterColumns.RowGap
        + rows * (SlaughterColumns.RowH + SlaughterColumns.RowGap)
        + (mode == SlaughterGroupingMode.None ? 0f : groups * (SlaughterColumns.GroupHeaderH + SlaughterColumns.RowGap));

    public static TaggedString GetModeLabel(SlaughterGroupingMode mode) => mode switch
    {
        SlaughterGroupingMode.ByMod => ASMKeys.GroupingModeMod.Translate(),
        SlaughterGroupingMode.ByType => ASMKeys.GroupingModeType.Translate(),
        SlaughterGroupingMode.ByResource => ASMKeys.GroupingModeResource.Translate(),
        _ => ASMKeys.GroupingModeNone.Translate(),
    };

    public static void SetMode(SlaughterGroupingMode mode)
    {
        ASMMod.Settings.slaughterGroupingMode = mode;
        ASMMod.Settings.Write();
    }

    private static int IndexOf(this IReadOnlyList<ModContentPack> list, ModContentPack item)
    {
        var comparer = EqualityComparer<ModContentPack>.Default;

        for (int i = 0; i < list.Count; i++)
        {
            if (comparer.Equals(list[i], item))
            {
                return i;
            }
        }

        return -1;
    }
}
