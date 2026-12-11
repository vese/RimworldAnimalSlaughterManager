using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>The condition of the general training level: not trained, trained partially or trained fully.</summary>
public sealed class TrainingGeneralCondition : SpecialRuleCondition
{
    public TrainingGeneralType type = TrainingGeneralType.PartialOrFull;

    public TrainingGeneralCondition()
    {
    }

    public TrainingGeneralCondition(TrainingGeneralConditionPreset preset)
    {
        if (Enum.TryParse(preset.Type, out TrainingGeneralType parsed))
        {
            type = parsed;
        }
    }

    public override string Label => type.Label();

    public override bool Matches(Pawn? pawn) => type.Matches(pawn);

    protected override void ChangeVariantInternal() => type = type.Next();

    public override SpecialRuleCondition Clone() => new TrainingGeneralCondition { type = type };

    public override SpecialRuleConditionPreset ToPreset() => new TrainingGeneralConditionPreset { Type = type.ToString() };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref type, "type", TrainingGeneralType.PartialOrFull);
    }
}
