using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// What a condition rule of the special lists tests an animal with (ConditionSpecialRule.condition). The contract is
/// the special lists' own: the rules of the priority lists are conditions — BasePriorityRule implements it — and the
/// add menu takes them from the priority lists' own sources (IRuleOptionsSource). A condition's preset model is that
/// of a priority rule (BasePriorityRulePreset).
/// </summary>
public interface ISpecialRuleCondition : IExposable
{
    /// <summary>True when a def the condition references failed to resolve on load; the rule is dropped then.</summary>
    bool HasNullDef { get; }

    string Label { get; }

    /// <summary>
    /// The age groups a special rule can take with this condition: the rule's age menu offers these alone, and a rule
    /// of another age group gets the widest of them (ConditionSpecialRule.FitScope).
    /// </summary>
    IReadOnlyList<AgeScope> AgeScopes { get; }

    /// <summary>The sexes a special rule can take with this condition — see AgeScopes.</summary>
    IReadOnlyList<GenderScope> GenderScopes { get; }

    bool Matches(Pawn? pawn);

    /// <summary>
    /// A notice for the rule's row when the condition cannot work for the kind's animals as they can be in this game;
    /// null when there is nothing to notice. A notice, not a validation problem: the rule stays in the list and keeps
    /// matching.
    /// </summary>
    string? GetKindWarning(ThingDef animalDef);

    /// <summary>Switches the condition to its other variant, if it has one.</summary>
    void ChangeVariant();

    ISpecialRuleCondition Clone();

    BasePriorityRulePreset ToPreset();
}
