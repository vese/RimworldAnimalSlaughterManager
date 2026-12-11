using System;

namespace ASM;

/// <summary>
/// The disease axis: the rules by one disease and the rule by any disease. The closure itself — per-disease «sick
/// with it / not sick with it» flags and the aggregate «healthy» and «sick with any of them» — is the hediff set's.
/// </summary>
public sealed class HealthRuleGroup : HediffSetRuleGroup<HealthRuleGroup>
{
    protected override int PartCount => 1;

    protected override (string Hediff, bool Has)? FlagOf(BasePriorityRule rule) =>
        rule is DiseasePriorityRule { disease: not null } specific ? (specific.disease.defName, specific.has) : null;

    protected override (int Part, bool In)? AnyOf(BasePriorityRule rule) => rule is DiseaseAnyPriorityRule any ? (Part: 0, In: any.has) : null;
}
