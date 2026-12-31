using System;
using Verse;

namespace ASM;

/// <summary>
/// The condition without a trait: met by every animal of the kind. A rule with it holds the first N animals of the age
/// group and the sex of its row, whatever traits they carry. It has no variant (HasVariant): a click on the label
/// changes nothing. Its entry goes to the protection list alone (UnconditionalConditionOptionsSource,
/// IProtectOnlyConditionSource).
/// </summary>
public sealed class UnconditionalCondition : SpecialListCondition
{
    public UnconditionalCondition()
    {
    }

    public UnconditionalCondition(UnconditionalConditionPreset preset)
    {
    }

    public override string Label => ASMKeys.CondGeneralUnconditional.Translate();

    /// <summary>False: there is no variant, and the label's tip has no line about the click.</summary>
    public override bool HasVariant => false;

    /// <summary>True: a force-cull rule of this condition is left out when a list is read (SpecialRulesSet.RemoveProtectOnlyRules).</summary>
    public override bool IsProtectOnly => true;

    public override bool Matches(Pawn? pawn) => pawn != null;

    public override string? GetInfoTip() => ASMKeys.CondUnconditionalTip.Translate().Resolve();

    public override SpecialListCondition Clone() => new UnconditionalCondition();

    public override SpecialListConditionPreset ToPreset() => new UnconditionalConditionPreset();

    public override void ExposeData()
    {
    }
}
