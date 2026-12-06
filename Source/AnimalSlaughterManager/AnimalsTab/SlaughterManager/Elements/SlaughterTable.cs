using RimWorld;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>The table itself: the configured kinds (present animals first) inside a scroll
/// view, the header on top and the zebra rows below.</summary>
internal static class SlaughterTable
{
    private const float RowGap = 2f;

    public static void Draw(Rect outRect, ASM_MapComp comp, Map map, ref Vector2 scroll, ref int paintCol, ref bool paintValue)
    {
        var configs = map?.autoSlaughterManager?.configs;

        if (configs == null)
        {
            return;
        }

        var sorted = configs
            .Where(c => c?.animal != null)
            .OrderBy(c => CountTotal(map!, c.animal) > 0 ? 0 : 1)
            .ThenBy(c => c.animal.LabelCap.ToString())
            .ToList();

        float contentH = SlaughterColumns.HeaderH + RowGap + sorted.Count * (SlaughterColumns.RowH + RowGap);
        var (view, _) = ScrollViewLayout.GetLayout(outRect, SlaughterColumns.TableWidth, contentH, RowGap);
        Widgets.BeginScrollView(outRect, ref scroll, view);

        SlaughterTableHeader.Draw(new Rect(view.x, view.y, SlaughterColumns.TableWidth, SlaughterColumns.HeaderH));

        float cy = view.y + SlaughterColumns.HeaderH + RowGap;
        int index = 0;

        foreach (var config in sorted)
        {
            Rect row = new Rect(view.x, cy, SlaughterColumns.TableWidth, SlaughterColumns.RowH);
            SlaughterTableRow.Draw(row, config, comp, map!, index, ref paintCol, ref paintValue);
            cy += SlaughterColumns.RowH + RowGap;
            index++;
        }

        Widgets.EndScrollView();
    }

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
        // An animal of a kind without sexes counts where the engine's buckets put it: with the females.
        bool sexless = KindSex.IsSexless(def);

        foreach (var pa in map.mapPawns.SpawnedColonyAnimals)
        {
            if (pa.def != def)
            {
                continue;
            }

            bool femaleSide = pa.gender == Gender.Female || (sexless && pa.gender == Gender.None);
            bool isPregnant = femaleSide && PregnancyAndEggUtility.IsPregnantOrCarryingEgg(pa);
            bool isBonded = pa.relations.GetDirectRelationsCount(PawnRelationDefOf.Bond) > 0;

            if ((countPregnant || !isPregnant) && (countBonded || !isBonded))
            {
                total++;
                bool repro = pa.ageTracker.CurLifeStage.reproductive;

                if (pa.gender == Gender.Male) { if (repro) m++; else my++; }
                else if (femaleSide) { if (repro) f++; else fy++; }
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
