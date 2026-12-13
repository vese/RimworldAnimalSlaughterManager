using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>The pregnancy condition: whether the animal is pregnant or carrying an egg.</summary>
public sealed class PregnancyCondition : SpecialListCondition
{
    public bool has = true;

    // Only adult females get pregnant, so a rule with this condition is about them alone.
    private static readonly AgeScope[] adultScopes = [AgeScope.Adult];
    private static readonly GenderScope[] femaleScopes = [GenderScope.Female];

    public PregnancyCondition()
    {
    }

    public PregnancyCondition(PregnancyConditionPreset preset)
    {
        has = preset.Has;
    }

    public override string Label => has ? ASMKeys.CondPregnantHas.Translate() : ASMKeys.CondPregnantMissing.Translate();

    public override IReadOnlyList<AgeScope> AgeScopes => adultScopes;

    public override IReadOnlyList<GenderScope> GenderScopes => femaleScopes;
    public override string? ScopeTip => ASMKeys.CondPregnantScopeTip.Translate();

    public override bool Matches(Pawn? pawn) => PregnancyAndEggUtility.IsPregnantOrCarryingEgg(pawn) == has;

    // Both variants carry the notice: in a kind that cannot get pregnant «pregnant» matches nothing and «not
    // pregnant» everything.
    public override string? GetKindWarning(ThingDef animalDef) =>
        WorksForKind(animalDef) ? null : ASMKeys.PregnancyImpossibleTip.Translate().Resolve();

    public override bool WorksForKind(ThingDef? animalDef) => KindSexHelper.CanGetPregnant(animalDef);

    protected override void ChangeVariantInternal() => has = !has;

    public override SpecialListCondition Clone() => new PregnancyCondition { has = has };

    public override SpecialListConditionPreset ToPreset() => new PregnancyConditionPreset { Has = has };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref has, "has", true);
    }
}
