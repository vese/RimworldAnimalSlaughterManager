using System;

namespace ASM;

/// <summary>
/// The injury axis: the rules by one injury and the two rules by any injury — by the wounds that still heal and
/// by the lasting ones, a scar or a body part that is gone. The rules name this group by the kind of their
/// hediff. The closure itself — per-injury «has it / has it not» flags and the two states of the animal — is the
/// hediff set's.
/// </summary>
public sealed class InjuryRuleGroup : HediffSetRuleGroup<InjuryRuleGroup>
{
    // An injury is in one of two states: a wound that still heals, or a lasting one.
    protected override int PartCount => 2;

    protected override (string Hediff, bool Has)? FlagOf(BasePriorityRule rule) =>
        rule is HediffPriorityRule { hediff: not null } specific ? (specific.hediff.defName, specific.has) : null;

    protected override (int Part, bool In)? AnyOf(BasePriorityRule rule) =>
        rule is HediffAnyPriorityRule any ? (Part: any.kind == HediffAnyKind.LastingInjury ? 1 : 0, In: any.has) : null;
}
