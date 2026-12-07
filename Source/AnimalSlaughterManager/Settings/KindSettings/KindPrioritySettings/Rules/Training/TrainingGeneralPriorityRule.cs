using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

public class TrainingGeneralPriorityRule : BasePriorityRule, ICoversRule<TrainingGeneralPriorityRule>, ICoversRule<TrainingPriorityRule>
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

    // A kind the game trains in no skill has nothing left to learn: "fully trained" matches every animal of it, so
    // that level has nothing to warn about.
    public override string? GetKindWarning(ThingDef animalDef) =>
        type == TrainingGeneralType.Full || TrainingApplicability.IsTrainableKind(animalDef) ? null : ASMKeys.TrainingSetNotApplicableTip.Translate().Resolve();

    public override void ExposeData()
    {
        Scribe_Values.Look(ref type, "type", TrainingGeneralType.PartialOrFull);
    }

    private static readonly Type[] traitSetTypes = [typeof(TrainingRuleGroup)];

    public override IEnumerable<Type> RuleGroupTypes => traitSetTypes;

    public override IEnumerable<IRuleSetValidator> Validators => [new DuplicateValidator(), new CoverageValidator<TrainingGeneralPriorityRule, TrainingGeneralPriorityRule>(), new CoverageValidator<TrainingGeneralPriorityRule, TrainingPriorityRule>(), new SetClosureValidator()];

    public override bool IsDuplicate(BasePriorityRule other) => other is TrainingGeneralPriorityRule rule && type == rule.type;

    /// Fully trained ⊆ any training.
    public bool Covers(TrainingGeneralPriorityRule other) =>
        type == other.type ||
        (type == TrainingGeneralType.PartialOrFull && other.type == TrainingGeneralType.Full);

    /// Fully trained ⇒ every skill the kind can be trained in is learned.
    public bool Covers(TrainingPriorityRule other) => type == TrainingGeneralType.Full && other.has;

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

    // Whether the animal has learned every skill the game lets its kind be trained in — the rule that also tells a
    // skill rule's row whether the skill is for the kind (TrainingApplicability). A skill the kind is not given is
    // never learned, so counting it would keep "fully trained" from ever matching; a kind the game trains in no
    // skill has nothing left to learn, and every animal of it is fully trained. Nor is a skill counted that the game
    // never reports as learned: one that asks for more wits than the animal has, tag or no tag
    // (Pawn_TrainingTracker.HasLearned).
    private static bool AllTrained(Pawn? p)
    {
        var tracker = p?.training;
        var kind = p?.def;

        if (tracker == null || kind == null)
        {
            return false;
        }

        var trainability = kind.race?.trainability;

        foreach (var td in TrainableUtility.TrainableDefsInListOrder)
        {
            bool canBeLearned = td.requiredTrainability == null || trainability == null
                || trainability.intelligenceOrder >= td.requiredTrainability.intelligenceOrder;

            if (canBeLearned && TrainingApplicability.IsApplicableToKind(td, kind) && !tracker.HasLearned(td))
            {
                return false;
            }
        }

        return true;
    }
}
