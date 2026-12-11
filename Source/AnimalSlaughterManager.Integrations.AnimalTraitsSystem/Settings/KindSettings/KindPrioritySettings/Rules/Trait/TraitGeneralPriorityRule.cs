using RimWorld;
using System;
using System.Collections.Generic;
using Verse;


namespace ASM;

public class TraitGeneralPriorityRule : BasePriorityRule
{
    public bool has = true;
    public TraitType type = TraitType.Both;
    public TraitInheritability inheritability = TraitInheritability.Both;

    public override string Label => TraitGeneral.Label(has, type, inheritability);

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

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) =>
        other is TraitGeneralPriorityRule rule && has == rule.has && type == rule.type && inheritability == rule.inheritability;

    protected override void ChangeVariantInternal() => (has, type, inheritability) = TraitGeneral.Next(has, type, inheritability);

    public override bool Matches(Pawn? p) => TraitGeneral.Matches(p, has, type, inheritability);

    public override string? GetKindWarning(ThingDef animalDef) =>
        TraitApplicabilityMarks.NamesApplicableTrait(this, animalDef) ? null : ASMKeys.TraitSetNotApplicableTip.Translate().Resolve();

    internal bool HasApplicableTrait(ThingDef animalDef) => TraitGeneral.NamesApplicableTrait(type, inheritability, animalDef);

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Values.Look(ref type, "type", TraitType.Both);
        Scribe_Values.Look(ref inheritability, "inheritability", TraitInheritability.Both);
    }
}
