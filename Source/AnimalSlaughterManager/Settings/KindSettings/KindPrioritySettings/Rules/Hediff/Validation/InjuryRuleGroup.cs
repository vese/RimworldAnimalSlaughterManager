using System;

namespace ASM;

/// <summary>
/// The injury axis: the rules by one injury and the rule by any injury — the rules that name this group, which a
/// rule does by the kind of its hediff. The closure itself — per-injury «has it / has it not» flags and the
/// aggregate «has none» and «has any of them» — is the hediff set's.
/// </summary>
public sealed class InjuryRuleGroup : HediffSetRuleGroup<InjuryRuleGroup>
{
    protected override (string Hediff, bool Has)? FlagOf(BasePriorityRule rule) =>
        rule is HediffPriorityRule { hediff: not null } specific ? (specific.hediff.defName, specific.has) : null;

    protected override bool? AnyOf(BasePriorityRule rule) => rule is HediffAnyPriorityRule any ? any.has : null;
}
