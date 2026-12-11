using System;

namespace ASM;

/// <summary>
/// The implant axis: the rules by one implant and the rule by any implant — the rules that name this group,
/// which a rule does by the kind of its hediff. The closure itself — per-implant «has it / has it not» flags
/// and the aggregate «has none» and «has any of them» — is the hediff set's.
/// </summary>
public sealed class ImplantRuleGroup : HediffSetRuleGroup<ImplantRuleGroup>
{
    protected override int PartCount => 1;

    protected override (string Hediff, bool Has)? FlagOf(BasePriorityRule rule) =>
        rule is HediffPriorityRule { hediff: not null } specific ? (specific.hediff.defName, specific.has) : null;

    protected override (int Part, bool In)? AnyOf(BasePriorityRule rule) => rule is HediffAnyPriorityRule any ? (Part: 0, In: any.has) : null;
}
