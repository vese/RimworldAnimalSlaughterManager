#pragma warning disable CS0612, CS0618
namespace ASM;

/// <summary>
/// Legacy trait conditions → the ATS rules: the serialized form stores the ATS enum names
/// (polarity), which only this integration understands.
/// </summary>
public sealed class LegacyTraitConditions : ILegacyConditionConverter
{
    public BasePriorityRule? Convert(SlaughterCondition condition) => condition.type switch
    {
        CondType.Trait => new TraitPriorityRule
        {
            has = condition.has,
            trait = condition.trait,
        },
        CondType.HasPositiveTrait => new TraitGeneralPriorityRule
        {
            has = condition.has,
            type = TraitType.Positive,
        },
        CondType.HasNegativeTrait => new TraitGeneralPriorityRule
        {
            has = condition.has,
            type = TraitType.Negative,
        },
        _ => null,
    };
}
