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

    public override bool IsDuplicate(BasePriorityRule other) =>
        other is TraitGeneralPriorityRule rule && has == rule.has && type == rule.type && inheritability == rule.inheritability;

    public bool Covers(TraitGeneralPriorityRule other)
    {
        if (inheritability != other.inheritability)
        {
            return false;
        }

        // "Any trait" covers "positive/negative only" for "has".
        if (type == other.type || (has && type == TraitType.Both && other.type != TraitType.Both))
        {
            return true;
        }

        // "Without positive/negative" covers "without any trait".
        return !has && type != TraitType.Both && other.type == TraitType.Both;
    }

    // A specific positive/negative trait ⊆ the matching "has" general rule.
    public bool Covers(TraitPriorityRule other) =>
        other.has == has &&
        inheritability == TraitInheritability.Both &&
        type != TraitType.Both &&
        other.trait != null &&
        other.trait.isBad == (type == TraitType.Negative);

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
