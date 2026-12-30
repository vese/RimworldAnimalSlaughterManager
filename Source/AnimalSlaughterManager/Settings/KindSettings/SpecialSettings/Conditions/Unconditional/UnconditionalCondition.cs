using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The condition without a trait: met by every animal of the kind. A rule with it holds the first N animals of the age
/// group and the sex of its row, whatever traits they carry. It has no variant (HasVariant): a click on the label
/// changes nothing. Its entry goes to the protection list alone (UnconditionalConditionOptionsSource,
/// IProtectOnlyConditionSource); for a kind without sexes the condition cannot work — the rule keeps males or females
/// and the kind has neither — so the entry is not offered and a preset brings no such rule (WorksForKind).
/// </summary>
public sealed class UnconditionalCondition : SpecialListCondition
{
    // Males and females alone: the rule keeps one sex, and a pair is two rules. Any is not among them.
    private static readonly GenderScope[] sexedScopes = [GenderScope.Male, GenderScope.Female];

    public UnconditionalCondition()
    {
    }

    public UnconditionalCondition(UnconditionalConditionPreset preset)
    {
    }

    public override string Label => ASMKeys.CondGeneralUnconditional.Translate();

    public override IReadOnlyList<GenderScope> GenderScopes => sexedScopes;

    /// <summary>False: there is no variant, and the label's tip has no line about the click.</summary>
    public override bool HasVariant => false;

    /// <summary>True: a force-cull rule of this condition is left out when a list is read (SpecialRulesSet.RemoveProtectOnlyRules).</summary>
    public override bool IsProtectOnly => true;

    public override bool Matches(Pawn? pawn) => pawn != null;

    public override string? GetInfoTip() => ASMKeys.CondUnconditionalTip.Translate().Resolve();

    public override string? GetKindWarning(ThingDef animalDef) =>
        WorksForKind(animalDef) ? null : ASMKeys.UnconditionalSexlessTip.Translate().Resolve();

    public override bool WorksForKind(ThingDef? animalDef) => !KindSexHelper.IsSexless(animalDef);

    public override SpecialListCondition Clone() => new UnconditionalCondition();

    public override SpecialListConditionPreset ToPreset() => new UnconditionalConditionPreset();

    public override void ExposeData()
    {
    }
}
