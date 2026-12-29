using System;

namespace ASM;

/// <summary>
/// The infection axis: the rules by one infection — added as a disease or as a hediff of another kind — and the rule
/// by any infection. The rules name this group by the mark of their hediff's definition. The closure itself —
/// per-infection «has it / has it not» flags and the aggregate «has none» and «has any of them» — is the hediff set's.
/// </summary>
public sealed class InfectionRuleGroup : HediffSetRuleGroup<InfectionRuleGroup>
{
    protected override int PartCount => 1;

    protected override (string Hediff, bool Has)? FlagOf(BasePriorityRule rule) => rule switch
    {
        HediffPriorityRule { hediff: not null, hediff.isInfection: true } specific => (specific.hediff.defName, specific.has),
        DiseasePriorityRule { disease: not null, disease.isInfection: true } disease => (disease.disease.defName, disease.has),
        _ => null,
    };

    protected override (int Part, bool In)? AnyOf(BasePriorityRule rule) =>
        rule is HediffAnyPriorityRule { kind: HediffAnyKind.Infection } any ? (Part: 0, In: any.has) : null;
}
