using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>The table itself: the configured kinds (present animals first) inside a scroll
/// view, the header on top, optional group separators and the zebra rows below.</summary>
internal static class SlaughterTable
{
    public static void Draw(Rect outRect, ASM_MapComp comp, Map map, ref Vector2 scroll, ref int paintCol, ref bool paintValue, ref PregnantSlaughterMode paintMode)
    {
        var configs = map?.autoSlaughterManager?.configs;

        if (configs == null)
        {
            return;
        }

        var sorted = GetOrderedConfigs(map!, configs);
        var mode = ASMMod.Settings.slaughterGroupingMode;
        var groups = SlaughterGroupingHelper.GetGroups(mode, sorted, LoadedModManager.RunningModsListForReading);

        float contentH = SlaughterGroupingHelper.GetContentHeight(mode, sorted.Count, groups.Count);
        var (view, _) = ScrollViewLayout.GetLayout(outRect, SlaughterColumns.TableWidth, contentH, SlaughterColumns.RowGap);
        Widgets.BeginScrollView(outRect, ref scroll, view);

        SlaughterTableHeader.Draw(new Rect(view.x, view.y, SlaughterColumns.TableWidth, SlaughterColumns.HeaderH));

        float cy = view.y + SlaughterColumns.HeaderH + SlaughterColumns.RowGap;
        int index = 0;

        foreach (var group in groups)
        {
            if (mode != SlaughterGroupingMode.None)
            {
                GUI.BeginGroup(new Rect(view.x, cy, SlaughterColumns.TableWidth, SlaughterColumns.GroupHeaderH));
                float sy = 0f;
                Widgets.ListSeparator(ref sy, SlaughterColumns.TableWidth, SlaughterGroupingHelper.GetGroupLabel(group.Label, group.Rows.Count));
                GUI.EndGroup();
                cy += SlaughterColumns.GroupHeaderH + SlaughterColumns.RowGap;
            }

            foreach (var config in group.Rows)
            {
                Rect row = new Rect(view.x, cy, SlaughterColumns.TableWidth, SlaughterColumns.RowH);
                SlaughterTableRow.Draw(row, config, comp, map!, index, ref paintCol, ref paintValue, ref paintMode);
                cy += SlaughterColumns.RowH + SlaughterColumns.RowGap;
                index++;
            }
        }

        Widgets.EndScrollView();
    }

    /// <summary>The table's rows in the order they are drawn: a row for every config with an animal — the kinds that
    /// have animals on the map first, the rest below, each group by name. The list given is left as it is.</summary>
    public static List<AutoSlaughterConfig> GetOrderedConfigs(Map map, List<AutoSlaughterConfig> configs) =>
        configs
            .Where(c => c?.animal != null)
            .OrderBy(c => CountTotal(map, c.animal) > 0 ? 0 : 1)
            .ThenBy(c => c.animal.LabelCap.ToString())
            .ToList();

    public static int CountTotal(Map map, ThingDef def)
    {
        int t = 0;

        foreach (var pa in map.mapPawns.SpawnedColonyAnimals)
        {
            if (pa.def == def)
            {
                t++;
            }
        }

        return t;
    }

    public static void CountKind(Map map, ThingDef def, AutoSlaughterConfig config, ASM_MapComp comp, out int total, out int m, out int my, out int f, out int fy, out int preg, out int bond)
    {
        total = m = my = f = fy = preg = bond = 0;
        // The total and sex×age counts reflect only animals that can be slaughtered: when the
        // pregnant/bonded toggle is off, those animals are not counted toward them.
        bool countPregnant = comp.settings.pregnantSlaughter.Resolve(def, config.allowSlaughterPregnant) != PregnantSlaughterMode.Never;
        bool countBonded = config.allowSlaughterBonded;
        // An animal of a kind without sexes counts with the females, as the engine's buckets take it; one of a sex the
        // kind's buckets don't have counts in no column and in the total only, as in the engine.
        bool sexless = KindSexHelper.IsSexless(def);

        foreach (var pa in map.mapPawns.SpawnedColonyAnimals)
        {
            if (pa.def != def)
            {
                continue;
            }

            bool femaleSide = !sexless ? pa.gender == Gender.Female : pa.gender == Gender.None;
            bool inColumns = femaleSide || !sexless && pa.gender == Gender.Male;
            bool isPregnant = femaleSide && PregnancyAndEggUtility.IsPregnantOrCarryingEgg(pa);
            bool isBonded = pa.relations.GetDirectRelationsCount(PawnRelationDefOf.Bond) > 0;

            if ((countPregnant || !isPregnant) && (countBonded || !isBonded))
            {
                total++;

                if (inColumns)
                {
                    bool repro = pa.ageTracker.CurLifeStage.reproductive;

                    if (femaleSide) { if (repro) f++; else fy++; }
                    else { if (repro) m++; else my++; }
                }
            }

            if (isPregnant)
            {
                preg++;
            }

            if (isBonded)
            {
                bond++;
            }
        }
    }
}
