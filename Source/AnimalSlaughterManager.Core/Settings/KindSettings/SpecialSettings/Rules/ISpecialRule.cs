using Verse;

namespace ASM;

/// <summary>An element of a special-rules list (protection or force-cull): an opaque, copyable
/// scribed rule that knows whether it matches a pawn and its own preset model. The concrete
/// element types belong to the integrations.</summary>
public interface ISpecialRule
{
    bool HasNullDef { get; }

    bool Matches(Pawn? pawn);

    ISpecialRule Copy();

    BaseSpecialRulePreset ToPreset();
}
