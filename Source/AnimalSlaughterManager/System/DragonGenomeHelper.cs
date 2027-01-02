using System;
using System.Collections.Generic;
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
/// lists and the conditions of the special lists share it. Both ask for it on every redraw of a row; the answer is
/// cheap and is not kept.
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

        foreach (var kind in DefDatabase<PawnKindDef>.AllDefs)
        {
            if (kind.race == animalDef && IsDragonGenomeDef(kind))
            {
                return true;
            }
        }

        return false;
    }
}
