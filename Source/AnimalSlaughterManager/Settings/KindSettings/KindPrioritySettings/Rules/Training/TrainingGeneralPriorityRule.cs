using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

public class TrainingGeneralPriorityRule : BasePriorityRule
{
    public TrainingGeneralType type = TrainingGeneralType.PartialOrFull;

    public override string Label => type switch
    {
        TrainingGeneralType.None => ASMKeys.CondTrainingNone.Translate(),
        TrainingGeneralType.Partial => ASMKeys.CondTrainingPartial.Translate(),
        TrainingGeneralType.PartialOrFull => ASMKeys.CondTrainingPartialOrFull.Translate(),
        TrainingGeneralType.Full => ASMKeys.CondTrainingFull.Translate(),
        _ => throw new NotImplementedException(),
    };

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


    public override bool Matches(Pawn? p) => type switch
    {
        TrainingGeneralType.None => !HasAnyTraining(p),
        TrainingGeneralType.Partial => HasAnyTraining(p) && !AllTrained(p),
        TrainingGeneralType.PartialOrFull => HasAnyTraining(p),
        TrainingGeneralType.Full => AllTrained(p),
        _ => throw new NotImplementedException(),
    };

    // A kind the game trains in no skill: «not trained» and «fully trained» match every animal of it — there is
    // nothing to learn — and the notice says so; the two levels between them match no animal, and the notice is about
    // the kind. Of one animal «fully trained» asks the game itself (AllTrained).
    public override string? GetKindWarning(ThingDef animalDef)
    {
        if (TrainingApplicabilityHelper.IsTrainableKind(animalDef))
        {
            return null;
        }

        return (type is TrainingGeneralType.None or TrainingGeneralType.Full ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip).Translate().Resolve();
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref type, "type", TrainingGeneralType.PartialOrFull);
    }

    private static readonly Type[] traitSetTypes = [typeof(TrainingRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is TrainingGeneralPriorityRule rule && type == rule.type;

    protected override void ChangeVariantInternal() => type = type switch
    {
        TrainingGeneralType.None => TrainingGeneralType.Partial,
        TrainingGeneralType.Partial => TrainingGeneralType.PartialOrFull,
        TrainingGeneralType.PartialOrFull => TrainingGeneralType.Full,
        TrainingGeneralType.Full => TrainingGeneralType.None,
        _ => throw new NotImplementedException(),
    };

    private static bool HasAnyTraining(Pawn? p)
    {
        var tracker = p?.training;

        if (tracker == null)
        {
            return false;
        }

        foreach (var td in TrainableUtility.TrainableDefsInListOrder)
        {
            if (tracker.HasLearned(td))
            {
                return true;
            }
        }

        return false;
    }

    // Whether the animal has learned every skill the game lets it be trained in — asked of the game about the animal
    // itself (TrainingApplicabilityHelper.IsApplicableToPawn): by its own trainability and size. A skill the game does
    // not offer the animal is never learned, so counting it would keep "fully trained" from ever matching; an animal
    // the game trains in no skill has nothing left to learn, and is fully trained. Nor is a skill counted that the game
    // never reports as learned, whatever wrote it to the animal (Pawn_TrainingTracker.HasLearned).
    private static bool AllTrained(Pawn? p)
    {
        var tracker = p?.training;

        if (tracker == null || p?.def == null)
        {
            return false;
        }

        foreach (var td in TrainableUtility.TrainableDefsInListOrder)
        {
            if (TrainingApplicabilityHelper.IsApplicableToPawn(td, p) && !tracker.HasLearned(td))
            {
                return false;
            }
        }

        return true;
    }
}
