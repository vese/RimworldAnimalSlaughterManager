using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>The condition of the general trait — «any trait», positive or negative, by inheritability.</summary>
public sealed class TraitGeneralCondition : SpecialListCondition
{
    public bool has = true;
    public TraitType type = TraitType.Both;
    public TraitInheritability inheritability = TraitInheritability.Both;

    public TraitGeneralCondition()
    {
    }

    public TraitGeneralCondition(TraitGeneralConditionPreset preset)
    {
        has = preset.Has;
        if (Enum.TryParse(preset.Type, out TraitType parsedType))
        {
            type = parsedType;
        }
        if (Enum.TryParse(preset.Inheritability, out TraitInheritability parsedInherit))
        {
            inheritability = parsedInherit;
        }
    }

    public override string Label => type switch
    {
        TraitType.Both => inheritability switch
        {
            TraitInheritability.Both => (has ? ATSKeys.CondTraitHas : ATSKeys.CondTraitMissing).Translate(),
            TraitInheritability.Inheritable => (has ? ATSKeys.CondInheritableTraitHas : ATSKeys.CondInheritableTraitMissing).Translate(),
            TraitInheritability.NonInheritable => (has ? ATSKeys.CondNonInheritableTraitHas : ATSKeys.CondNonInheritableTraitMissing).Translate(),
            _ => throw new NotImplementedException(),
        },
        TraitType.Positive => inheritability switch
        {
            TraitInheritability.Both => (has ? ATSKeys.CondPositiveHas : ATSKeys.CondPositiveMissing).Translate(),
            TraitInheritability.Inheritable => (has ? ATSKeys.CondInheritablePositiveHas : ATSKeys.CondInheritablePositiveMissing).Translate(),
            TraitInheritability.NonInheritable => (has ? ATSKeys.CondNonInheritablePositiveHas : ATSKeys.CondNonInheritablePositiveMissing).Translate(),
            _ => throw new NotImplementedException(),
        },
        TraitType.Negative => inheritability switch
        {
            TraitInheritability.Both => (has ? ATSKeys.CondNegativeHas : ATSKeys.CondNegativeMissing).Translate(),
            TraitInheritability.Inheritable => (has ? ATSKeys.CondInheritableNegativeHas : ATSKeys.CondInheritableNegativeMissing).Translate(),
            TraitInheritability.NonInheritable => (has ? ATSKeys.CondNonInheritableNegativeHas : ATSKeys.CondNonInheritableNegativeMissing).Translate(),
            _ => throw new NotImplementedException(),
        },
        _ => throw new NotImplementedException(),
    };

    public override bool Matches(Pawn? pawn) => type switch
    {
        TraitType.Both => HasTrait(pawn) == has,
        TraitType.Positive => HasTrait(pawn, false) == has,
        TraitType.Negative => HasTrait(pawn, true) == has,
        _ => throw new NotImplementedException(),
    };

    // The notice is about the kind, and its icon is one for both variants: «with» a set the kind has no trait of
    // matches no animal of the kind, «without» such a set matches every one of them — the texts differ.
    public override string? GetKindWarning(ThingDef animalDef) =>
        TraitApplicabilityMarks.NamesApplicableTrait(type, inheritability, animalDef)
            ? null
            : (has ? ATSKeys.TraitSetNotApplicableTip : ATSKeys.TraitSetCoversAllTip).Translate().Resolve();

    // «Has / missing», then the trait type; once both have made a full round — the inheritability.
    protected override void ChangeVariantInternal()
    {
        has = !has;
        if (!has)
        {
            return;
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
            return;
        }
        inheritability = inheritability switch
        {
            TraitInheritability.Both => TraitInheritability.Inheritable,
            TraitInheritability.Inheritable => TraitInheritability.NonInheritable,
            TraitInheritability.NonInheritable => TraitInheritability.Both,
            _ => throw new NotImplementedException(),
        };
    }

    public override SpecialListCondition Clone() => new TraitGeneralCondition { has = has, type = type, inheritability = inheritability };

    public override SpecialListConditionPreset ToPreset() => new TraitGeneralConditionPreset
    {
        Has = has,
        Type = type.ToString(),
        Inheritability = inheritability.ToString()
    };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Values.Look(ref type, "type", TraitType.Both);
        Scribe_Values.Look(ref inheritability, "inheritability", TraitInheritability.Both);
    }

    // Whether the pawn carries a known trait of the polarity and inheritability the condition names.
    private bool HasTrait(Pawn? pawn, bool? isBad = null)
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
}
