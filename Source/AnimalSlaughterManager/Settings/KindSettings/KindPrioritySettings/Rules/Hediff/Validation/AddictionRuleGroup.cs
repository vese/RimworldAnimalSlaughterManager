using System;

namespace ASM;

/// <summary>
/// The addiction axis: the rules by one addiction — added as an effect or as a disease — and the rule by any
/// addiction. The rules name this group by the mark of their hediff's definition. The closure itself —
/// per-addiction «has it / has it not» flags and the aggregate «has none» and «has any of them» — is the hediff set's.
/// </summary>
public sealed class AddictionRuleGroup : HediffSetRuleGroup<AddictionRuleGroup>
{
    protected override int PartCount => 1;

    protected override (string Hediff, bool Has)? FlagOf(BasePriorityRule rule) => rule switch
    {
        HediffPriorityRule { hediff: not null, hediff.IsAddiction: true } specific => (specific.hediff.defName, specific.has),
        DiseasePriorityRule { disease: not null, disease.IsAddiction: true } disease => (disease.disease.defName, disease.has),
        _ => null,
    };

    protected override (int Part, bool In)? AnyOf(BasePriorityRule rule) =>
        rule is HediffAnyPriorityRule { kind: HediffAnyKind.Addiction } any ? (Part: 0, In: any.has) : null;
}
