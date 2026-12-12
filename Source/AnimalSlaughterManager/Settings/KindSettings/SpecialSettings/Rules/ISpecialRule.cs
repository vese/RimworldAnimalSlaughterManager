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

    /// <summary>
    /// False when no animal of the kind can ever be what the rule tests for, by the game's own rules — the
    /// pregnancy for a kind whose animals never get pregnant. Such a rule is not offered for the kind and is left
    /// out when a preset is applied to the kind; one already in a list, from a save, stays with its notice. True
    /// without a kind.
    /// </summary>
    bool WorksForKind(ThingDef? animalDef);

    ISpecialRule Copy();

    BaseSpecialRulePreset ToPreset();
}
