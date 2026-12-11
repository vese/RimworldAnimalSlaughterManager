using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>The condition of the general trait — «any trait», positive or negative, by inheritability.</summary>
public sealed class TraitGeneralCondition : SpecialRuleCondition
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

    public override string Label => TraitGeneral.Label(has, type, inheritability);

    public override bool Matches(Pawn? pawn) => TraitGeneral.Matches(pawn, has, type, inheritability);

    public override string? GetKindWarning(ThingDef animalDef) =>
        TraitApplicabilityMarks.NamesApplicableTrait(this, animalDef) ? null : ASMKeys.TraitSetNotApplicableTip.Translate().Resolve();

    protected override void ChangeVariantInternal() => (has, type, inheritability) = TraitGeneral.Next(has, type, inheritability);

    public override SpecialRuleCondition Clone() => new TraitGeneralCondition { has = has, type = type, inheritability = inheritability };

    public override SpecialRuleConditionPreset ToPreset() => new TraitGeneralConditionPreset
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
}
