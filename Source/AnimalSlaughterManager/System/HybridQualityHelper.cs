using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// The hybrid quality of Vanilla Genetics Expanded, read without a reference to the mod: a kind has the quality when
/// its comps hold a CompProperties whose compClass is GeneticRim.CompHybrid by its full name, and an animal's quality is
/// the «quality» field of its comp of that class — a QualityCategory of the game. The mod is told by names alone, so
/// with the mod off — or after it renamed the field or made it of another type — nothing is found and nothing fails.
/// The answer depends on the mod's data alone, so the rule of the priority lists and the condition of the special
/// lists share it; each keeps its own matching.
/// </summary>
internal static class HybridQualityHelper
{
    /// <summary>The full name of the mod's comp class, as the mod adds it to its hybrid races.</summary>
    public const string CompTypeName = "GeneticRim.CompHybrid";

    /// <summary>The name of the comp's field that holds the hybrid's quality.</summary>
    public const string QualityFieldName = "quality";

    // The quality field of a comp type, by the type: null when the type has none. Asked on every matching of a rule.
    private static readonly Dictionary<Type, FieldInfo?> QualityFields = new();

    /// <summary>Whether the kind's animals have a hybrid quality: the kind's comps name the mod's comp class. False
    /// without a kind — with the mod off no kind does, and nothing is offered or brought by a preset.</summary>
    public static bool IsHybridQualityKind(ThingDef? kind)
    {
        var comps = kind?.comps;

        if (comps == null)
        {
            return false;
        }

        foreach (var comp in comps)
        {
            if (comp?.compClass?.FullName == CompTypeName)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The animal's hybrid quality, as the mod's comp of the animal keeps it. False — without an exception — for an
    /// animal without the comp, with a comp whose class merely shares the short name, with a comp that has no such field
    /// or one of another type, and for a value outside the game's enumeration: an animal the mod never graded.
    /// </summary>
    public static bool TryGetQuality(Pawn? pawn, out QualityCategory quality)
    {
        quality = default;

        var comps = pawn?.GetComps<ThingComp>();

        if (comps == null)
        {
            return false;
        }

        foreach (var comp in comps)
        {
            if (comp == null || comp.GetType().FullName != CompTypeName)
            {
                continue;
            }

            var field = GetQualityField(comp.GetType());

            if (field == null || field.FieldType != typeof(QualityCategory))
            {
                return false;
            }

            if (field.GetValue(comp) is not QualityCategory value || !Enum.IsDefined(typeof(QualityCategory), value))
            {
                return false;
            }

            quality = value;
            return true;
        }

        return false;
    }

    private static FieldInfo? GetQualityField(Type compType)
    {
        if (!QualityFields.TryGetValue(compType, out var field))
        {
            field = compType.GetField(QualityFieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            QualityFields[compType] = field;
        }

        return field;
    }
}
