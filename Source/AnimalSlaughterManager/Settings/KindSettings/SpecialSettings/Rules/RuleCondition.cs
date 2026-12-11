using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The condition of a rule of the special lists (ConditionSpecialRule.condition): a rule of the priority lists,
/// taken through the special lists' own class. The add menu offers the priority lists' own entries
/// (IRuleOptionsSource); a chosen rule becomes a condition here. The priority rules know nothing of the special
/// rules — this class is the one that holds the rule and tells the special rules what they need about it.
/// </summary>
public sealed class RuleCondition
{
    private BasePriorityRule rule;

    public RuleCondition(BasePriorityRule rule)
    {
        this.rule = rule;
    }

    /// <summary>True when a def the rule references failed to resolve on load; the special rule is dropped then.</summary>
    public bool HasNullDef => rule.HasNullDef;

    public string Label => rule.Label;

    /// <summary>
    /// The age groups a special rule can take with this condition: the rule's age menu offers these alone, and a rule
    /// of another age group gets the widest of them (ConditionSpecialRule.FitScope).
    /// </summary>
    public IReadOnlyList<AgeScope> AgeScopes => rule.AgeScopes;

    /// <summary>The sexes a special rule can take with this condition — see AgeScopes.</summary>
    public IReadOnlyList<GenderScope> GenderScopes => rule.GenderScopes;

    public bool Matches(Pawn? pawn) => rule.Matches(pawn);

    /// <summary>
    /// A notice for the rule's row when the condition cannot work for the kind's animals as they can be in this game;
    /// null when there is nothing to notice. A notice, not a validation problem: the rule stays in the list and keeps
    /// matching.
    /// </summary>
    public string? GetKindWarning(ThingDef animalDef) => rule.GetKindWarning(animalDef);

    /// <summary>Switches the condition to its other variant, if it has one.</summary>
    public void ChangeVariant() => rule.ChangeVariant();

    public RuleCondition Clone() => new(rule.Clone());

    /// <summary>The condition's preset model.</summary>
    public RuleConditionPreset ToPreset() => new(rule.ToPreset());

    /// <summary>
    /// Scribes a special rule's condition. The save holds the rule itself under the special rule's label — the
    /// element's class is the rule's own —, and the condition is built around the rule as the rule is read.
    /// </summary>
    public static void Look(ref RuleCondition? condition, string label)
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            var saving = condition?.rule;

            Scribe_Deep.Look(ref saving, label);
        }
        else if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            BasePriorityRule? loaded = null;

            Scribe_Deep.Look(ref loaded, label);
            condition = loaded != null ? new RuleCondition(loaded) : null;
        }
    }
}
