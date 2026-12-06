using RimWorld;
using System;
using System.Collections.Generic;
using Verse;


namespace ASM;

public class TraitGeneralPriorityRule : BasePriorityRule, ICoversRule<TraitGeneralPriorityRule>, ICoversRule<TraitPriorityRule>
{
    public bool has = true;
    public TraitType type = TraitType.Both;
    public TraitInheritability inheritability = TraitInheritability.Both;

    public override string Label => type switch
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

    public override BasePriorityRule Clone() => new TraitGeneralPriorityRule() { has = has, type = type, inheritability = inheritability };

    public override BasePriorityRulePreset ToPreset() => new PriorityTraitGeneralRulePreset
    {
        Has = has,
        Type = type.ToString(),
        Inheritability = inheritability.ToString()
    };

    public TraitGeneralPriorityRule()
    {
    }

    public TraitGeneralPriorityRule(PriorityTraitGeneralRulePreset preset)
    {
        has = preset.Has;

        if (System.Enum.TryParse(preset.Type, out TraitType parsedType))
        {
            type = parsedType;
        }

        if (System.Enum.TryParse(preset.Inheritability, out TraitInheritability parsedInherit))
        {
            inheritability = parsedInherit;
        }
    }


    private static readonly Type[] traitSetTypes = [typeof(AnimalTraitSet)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new CoverageValidator<TraitGeneralPriorityRule, TraitGeneralPriorityRule>(), new CoverageValidator<TraitGeneralPriorityRule, TraitPriorityRule>(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) =>
        other is TraitGeneralPriorityRule rule && has == rule.has && type == rule.type && inheritability == rule.inheritability;

    public bool Covers(TraitGeneralPriorityRule other)
    {
        if (has != other.has)
        {
            return false;
        }

        // "Has a trait of the class": the wider class takes in the narrower one.
        // "Has no trait of the class": the narrower class leaves more animals without one.
        return has
            ? Encloses(type, other.type) && Encloses(inheritability, other.inheritability)
            : Encloses(other.type, type) && Encloses(other.inheritability, inheritability);
    }

    // A specific trait is within a "has" rule when it is one of the traits the general rules look at, and its
    // polarity and inheritability fit the rule's filters.
    public bool Covers(TraitPriorityRule other) =>
        has &&
        other.has &&
        other.trait != null &&
        AtsApi.IsAnimalTraitDef(other.trait) &&
        (type == TraitType.Both || other.trait.isBad == (type == TraitType.Negative)) &&
        inheritability.Matches(other.trait);

    // "Any" takes in both of the others; otherwise only the same value does.
    private static bool Encloses(TraitType wider, TraitType narrower) => wider == TraitType.Both || wider == narrower;

    private static bool Encloses(TraitInheritability wider, TraitInheritability narrower) => wider == TraitInheritability.Both || wider == narrower;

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

    // Whether the pawn carries a known trait of the polarity and inheritability the rule names.
    private bool HasTrait(Pawn? p, bool? isBad = null)
    {
        foreach (var def in AtsApi.KnownTraitDefs)
        {
            if (p.HasTrait(def)
                && (!isBad.HasValue || def.isBad == isBad.Value)
                && inheritability.Matches(def))
            {
                return true;
            }
        }

        return false;
    }
    public override bool Matches(Pawn? p) => type switch
    {
        TraitType.Both => HasTrait(p) == has,
        TraitType.Positive => HasTrait(p, false) == has,
        TraitType.Negative => HasTrait(p, true) == has,
        _ => throw new NotImplementedException(),
    };

    public override string? GetKindWarning(ThingDef animalDef) =>
        TraitApplicabilityMarks.NamesApplicableTrait(this, animalDef) ? null : ASMKeys.TraitSetNotApplicableTip.Translate().Resolve();

    // Whether ATS gives the kind at least one trait of the rule's polarity and inheritability.
    internal bool HasApplicableTrait(ThingDef animalDef)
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

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Values.Look(ref type, "type", TraitType.Both);
        Scribe_Values.Look(ref inheritability, "inheritability", TraitInheritability.Both);
    }
}
