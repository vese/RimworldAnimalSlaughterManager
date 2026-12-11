using RimWorld;
using System;
using System.Collections.Generic;
using Verse;


namespace ASM;

public class TrainingGeneralPriorityRule : BasePriorityRule
{
    public TrainingGeneralType type = TrainingGeneralType.PartialOrFull;

    public override string Label => type.Label();

    public override BasePriorityRule Clone() => new TrainingGeneralPriorityRule() { type = type };

    public override BasePriorityRulePreset ToPreset() => new TrainingGeneralRulePreset { Type = type.ToString() };

    public TrainingGeneralPriorityRule()
    {
    }

    public TrainingGeneralPriorityRule(TrainingGeneralRulePreset preset)
    {
        if (System.Enum.TryParse(preset.Type, out TrainingGeneralType parsed))
        {
            type = parsed;
        }
    }


    public override bool Matches(Pawn? p) => type.Matches(p);

    public override void ExposeData()
    {
        Scribe_Values.Look(ref type, "type", TrainingGeneralType.PartialOrFull);
    }

    private static readonly Type[] traitSetTypes = [typeof(TrainingRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is TrainingGeneralPriorityRule rule && type == rule.type;

    protected override void ChangeVariantInternal() => type = type.Next();
}
