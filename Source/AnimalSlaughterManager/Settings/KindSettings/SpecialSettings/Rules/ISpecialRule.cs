using Verse;

namespace ASM;

/// <summary>
/// An element of a special-rules list (protection or force-cull): a scribed rule that knows whether it matches a pawn
/// and its preset model. The condition rules (ConditionSpecialRule) are the mod's; an integration may bring rule
/// types of its own.
/// </summary>
public interface ISpecialRule
{
    bool HasNullDef { get; }

    bool Matches(Pawn? pawn);

    ISpecialRule Copy();

    BaseSpecialRulePreset ToPreset();
}
