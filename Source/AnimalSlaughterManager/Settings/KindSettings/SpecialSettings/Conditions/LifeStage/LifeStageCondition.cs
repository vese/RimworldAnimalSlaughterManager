using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>The life-stage condition: whether the animal's current stage is the chosen one. The age group
/// follows the stage — the adults for a reproductive one, the young for any other — and is fixed so: the
/// rule's age button shows the one value and does not open, with a tip of why; the sex stays a choice of
/// the player's.</summary>
public sealed class LifeStageCondition : SpecialListCondition
{
    public bool has = true;
    public LifeStageDef? stage;

    public LifeStageCondition()
    {
    }

    public LifeStageCondition(LifeStageConditionPreset preset)
    {
        has = preset.Has;
        stage = preset.LifeStage == null ? null : (LifeStageDef?)GenDefDatabase.GetDef(typeof(LifeStageDef), preset.LifeStage, false);
    }

    public override bool HasNullDef => stage == null;

    public override string Label => (has ? ASMKeys.CondLifeStageIs : ASMKeys.CondLifeStageNot).Translate(NameOf(stage));

    // The stage's age group alone; a rule without a def — a dead entry the load prunes — answers with the
    // young group, the narrower of the two, until then.
    private static readonly AgeScope[] adultScopes = [AgeScope.Adult];
    private static readonly AgeScope[] youngScopes = [AgeScope.Young];

    public override IReadOnlyList<AgeScope> AgeScopes => stage?.reproductive == true ? adultScopes : youngScopes;

    public override string? ScopeTip => (stage?.reproductive == true ? ASMKeys.CondLifeStageAdultScopeTip : ASMKeys.CondLifeStageYoungScopeTip).Translate(NameOf(stage));

    public override bool Matches(Pawn? pawn) => stage != null && (pawn?.ageTracker?.CurLifeStage == stage) == has;

    // Both variants carry the notice: a stage the kind's animals never have «has» matches nothing and «not»
    // everything. A stage the kind has but its lists do not offer — the adult one of a kind without extra
    // stages, a rule come from a save — works and carries no notice.
    public override string? GetKindWarning(ThingDef animalDef) =>
        animalDef != null && !KindLifeStageHelper.IsStageOfKind(animalDef, stage) ? ASMKeys.LifeStageAbsentTip.Translate(NameOf(stage)).Resolve() : null;

    public override bool WorksForKind(ThingDef? animalDef) => animalDef == null || KindLifeStageHelper.IsSelectableStage(animalDef, stage);

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new LifeStageCondition { has = has, stage = stage };

    public override SpecialListConditionPreset ToPreset() => new LifeStageConditionPreset { Has = has, LifeStage = stage?.defName };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
        Scribe_Defs.Look(ref stage, "stage");
    }

    private static string NameOf(Def? def) => def == null ? ConditionConstants.MissingLabel : def.LabelCap.ToString();
}
