using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>
/// The general trait — «any trait», positive, negative, by inheritability: its label, whether a pawn carries one, its
/// next variant and whether ATS gives a kind one. Functions of the fields they name: whoever holds the fields calls
/// them with its own.
/// </summary>
public static class TraitGeneral
{
    public static string Label(bool has, TraitType type, TraitInheritability inheritability) => type switch
    {
        TraitType.Both => inheritability switch
        {
            TraitInheritability.Both => (has ? ASMKeys.CondTraitHas : ASMKeys.CondTraitMissing).Translate(),
            TraitInheritability.Inheritable => (has ? ASMKeys.CondInheritableTraitHas : ASMKeys.CondInheritableTraitMissing).Translate(),
            TraitInheritability.NonInheritable => (has ? ASMKeys.CondNonInheritableTraitHas : ASMKeys.CondNonInheritableTraitMissing).Translate(),
            _ => throw new NotImplementedException(),
        },
        TraitType.Positive => inheritability switch
        {
            TraitInheritability.Both => (has ? ASMKeys.CondPositiveHas : ASMKeys.CondPositiveMissing).Translate(),
            TraitInheritability.Inheritable => (has ? ASMKeys.CondInheritablePositiveHas : ASMKeys.CondInheritablePositiveMissing).Translate(),
            TraitInheritability.NonInheritable => (has ? ASMKeys.CondNonInheritablePositiveHas : ASMKeys.CondNonInheritablePositiveMissing).Translate(),
            _ => throw new NotImplementedException(),
        },
        TraitType.Negative => inheritability switch
        {
            TraitInheritability.Both => (has ? ASMKeys.CondNegativeHas : ASMKeys.CondNegativeMissing).Translate(),
            TraitInheritability.Inheritable => (has ? ASMKeys.CondInheritableNegativeHas : ASMKeys.CondInheritableNegativeMissing).Translate(),
            TraitInheritability.NonInheritable => (has ? ASMKeys.CondNonInheritableNegativeHas : ASMKeys.CondNonInheritableNegativeMissing).Translate(),
            _ => throw new NotImplementedException(),
        },
        _ => throw new NotImplementedException(),
    };

    // «Has / missing», then the trait type; once both have made a full round — the inheritability.
    public static (bool Has, TraitType Type, TraitInheritability Inheritability) Next(bool has, TraitType type, TraitInheritability inheritability)
    {
        has = !has;

        if (!has)
        {
            return (has, type, inheritability);
        }

        type = type switch
        {
            TraitType.Both => TraitType.Positive,
            TraitType.Positive => TraitType.Negative,
            TraitType.Negative => TraitType.Both,
            _ => throw new NotImplementedException(),
        };

        if (type != TraitType.Both)
        {
            return (has, type, inheritability);
        }

        inheritability = inheritability switch
        {
            TraitInheritability.Both => TraitInheritability.Inheritable,
            TraitInheritability.Inheritable => TraitInheritability.NonInheritable,
            TraitInheritability.NonInheritable => TraitInheritability.Both,
            _ => throw new NotImplementedException(),
        };

        return (has, type, inheritability);
    }

    public static bool Matches(Pawn? pawn, bool has, TraitType type, TraitInheritability inheritability) => type switch
    {
        TraitType.Both => Has(pawn, null, inheritability) == has,
        TraitType.Positive => Has(pawn, false, inheritability) == has,
        TraitType.Negative => Has(pawn, true, inheritability) == has,
        _ => throw new NotImplementedException(),
    };

    // Whether the pawn carries a known trait of the polarity and inheritability named.
    private static bool Has(Pawn? pawn, bool? isBad, TraitInheritability inheritability)
    {
        foreach (var def in AtsApi.KnownTraitDefs)
        {
            if (pawn.HasTrait(def)
                && (!isBad.HasValue || def.isBad == isBad.Value)
                && inheritability.Matches(def))
            {
                return true;
            }
        }

        return false;
    }

    // Whether ATS gives the kind at least one trait of the polarity and inheritability named.
    public static bool NamesApplicableTrait(TraitType type, TraitInheritability inheritability, ThingDef animalDef)
    {
        foreach (var def in AtsApi.KnownTraitDefs)
        {
            if (inheritability.Matches(def) && (type == TraitType.Both || def.isBad == (type == TraitType.Negative))
                && AtsApi.IsTraitApplicableToKind(def, animalDef))
            {
                return true;
            }
        }

        return false;
    }
}
