using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace ASM;

/// <summary>
/// Whether a kind carries the dragon genome — the genome Dragon Genetics gives its hybrids through the hybrid
/// extension of Vanilla Genetics Expanded (<c>GeneticRim.DefExtension_Hybrid</c> on the kind's PawnKindDef). The answer
/// is about the kind and comes from the mods' own data: the extension is found by its type name and its two genome
/// fields are read by their names, so the mod needs no reference to the other mod's assembly — without Vanilla Genetics
/// Expanded the type is not loaded and the answer is «no». Both fields are the same to the question: the genome swap
/// toggles of Dragon Genetics exchange them. The answer depends on the mods' data alone, so the rules of the priority
/// lists and the conditions of the special lists share it. Both ask for it on every redraw of a row; the set of races
/// carrying the dragon genome is built once from the loaded kinds and kept until the defs are reloaded
/// (<see cref="DefListCache{T}"/>).
/// </summary>
internal static class DragonGenomeHelper
{
    /// <summary>The full name of the hybrid extension, as Vanilla Genetics Expanded defines it.</summary>
    public const string ExtensionTypeName = "GeneticRim.DefExtension_Hybrid";

    /// <summary>The defName of the dragon genome — Dragon Genetics' own, not Vanilla Genetics Expanded's.</summary>
    public const string DragonGenomeDefName = "GR_DragonGenetic";

    private static readonly string[] genomeFieldNames = ["dominantGenome", "secondaryGenome"];

    // The genome fields of an extension type, in the order of the names above; null for a field the type does not
    // have. Found once per type.
    private static readonly Dictionary<Type, FieldInfo?[]> genomeFields = [];

    private static readonly HashSet<ThingDef> emptyKinds = [];

    // All loaded kinds cached until a def reload, plus the set of races carrying the dragon genome derived from that
    // snapshot. Tracking the database count alongside the cache catches harnesses that append kinds between lookups,
    // while in the game the count stays fixed between reloads and lookups never enumerate AllDefs.
    private static DefListCache<PawnKindDef> allKinds = new();
    private static IReadOnlyList<PawnKindDef>? cachedKinds;
    private static int cachedKindCount = -1;
    private static HashSet<ThingDef> dragonGenomeKinds = emptyKinds;

    /// <summary>Whether the def — a PawnKindDef of the kind — carries the hybrid extension with the dragon genome in
    /// its dominant or secondary field. False without the extension, with another genome in both fields or with empty
    /// fields; whatever goes wrong in the reflection reads as «no».</summary>
    public static bool IsDragonGenomeDef(Def? def)
    {
        var extensions = def?.modExtensions;

        if (extensions == null)
        {
            return false;
        }

        foreach (var extension in extensions)
        {
            if (extension == null || extension.GetType().FullName != ExtensionTypeName)
            {
                continue;
            }

            return HasDragonGenome(extension);
        }

        return false;
    }

    private static bool HasDragonGenome(DefModExtension extension)
    {
        try
        {
            var type = extension.GetType();

            if (!genomeFields.TryGetValue(type, out var fields))
            {
                fields = new FieldInfo?[genomeFieldNames.Length];

                for (var i = 0; i < genomeFieldNames.Length; i++)
                {
                    fields[i] = type.GetField(genomeFieldNames[i], BindingFlags.Public | BindingFlags.Instance);
                }

                genomeFields[type] = fields;
            }

            foreach (var field in fields)
            {
                if (field?.GetValue(extension) is Def genome && genome.defName == DragonGenomeDefName)
                {
                    return true;
                }
            }
        }
        catch (Exception)
        {
            // A type of another mod is asked by name and by fields: whatever went wrong, the answer is «no».
        }

        return false;
    }

    /// <summary>Whether animals of the kind carry the dragon genome — some PawnKindDef of the race does; true without
    /// a kind.</summary>
    public static bool IsDragonGenomeKind(ThingDef? animalDef)
    {
        if (animalDef == null)
        {
            return true;
        }

        return GetDragonGenomeKinds().Contains(animalDef);
    }

    private static HashSet<ThingDef> GetDragonGenomeKinds()
    {
        var count = DefDatabase<PawnKindDef>.AllDefs.Count();

        if (count == 0)
        {
            if (cachedKindCount != 0)
            {
                allKinds = new DefListCache<PawnKindDef>();
                cachedKinds = null;
                cachedKindCount = 0;
                dragonGenomeKinds = emptyKinds;
            }

            return emptyKinds;
        }

        if (count != cachedKindCount)
        {
            allKinds = new DefListCache<PawnKindDef>();
            cachedKindCount = count;
        }

        var kinds = allKinds.Get(GetAllKinds);

        if (!ReferenceEquals(kinds, cachedKinds))
        {
            dragonGenomeKinds = BuildDragonGenomeKinds(kinds);
            cachedKinds = kinds;
        }

        return dragonGenomeKinds;
    }

    private static IReadOnlyList<PawnKindDef> GetAllKinds() => [.. DefDatabase<PawnKindDef>.AllDefs];

    private static HashSet<ThingDef> BuildDragonGenomeKinds(IReadOnlyList<PawnKindDef> kinds)
    {
        var races = new HashSet<ThingDef>();

        foreach (var kind in kinds)
        {
            if (kind.race != null && IsDragonGenomeDef(kind))
            {
                races.Add(kind.race);
            }
        }

        return races;
    }
}
