using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

public abstract class BasePriorityRule : ISpecialRuleCondition
{
    /// <summary>
    /// True when a def this rule references failed to resolve on load (its mod is disabled); such entries are no-ops
    /// and get pruned.
    /// </summary>
    public virtual bool HasNullDef { get; } = false;

    /// <summary>The rule's preset model.</summary>
    public abstract BasePriorityRulePreset ToPreset();

    ISpecialRuleConditionPreset ISpecialRuleCondition.ToPreset() => ToPreset();

    public abstract string Label { get; }
    public abstract BasePriorityRule Clone();

    ISpecialRuleCondition ISpecialRuleCondition.Clone() => Clone();
    public abstract void ExposeData();

    /// <summary>
    /// The rule groups this rule takes part in; empty for a rule that is not validated. The context asks the rule for
    /// them and does the rest itself.
    /// </summary>
    public virtual IEnumerable<Type> RuleGroupTypes => Type.EmptyTypes;

    /// <summary>The validators this rule needs.</summary>
    public virtual IEnumerable<IRuleSetValidator> Validators => [];

    public abstract bool Matches(Pawn? p);

    /// <summary>True when the other rule is an identical duplicate; the rules a rule makes redundant are found by
    /// the closure of its group (<see cref="IRuleGroup"/>).</summary>
    public virtual bool IsDuplicate(BasePriorityRule other) => false;

    /// <summary>
    /// A notice for the rule's row when the rule cannot work for the kind's animals as they can be in this game;
    /// null when there is nothing to notice. A notice, not a validation problem: the rule stays in the list and
    /// keeps matching. Asked on every redraw of the row.
    /// </summary>
    public virtual string? GetKindWarning(ThingDef animalDef) => null;

    /// <summary>
    /// The age groups a special rule can take with this condition: the rule's age menu offers these alone, and a
    /// rule of another age group gets the widest of them (ConditionSpecialRule.FitScope). Every group by default
    /// (RulesConstants.AnyAgeScope).
    /// </summary>
    public virtual IReadOnlyList<AgeScope> AgeScopes => RulesConstants.AnyAgeScope;

    /// <summary>The sexes a special rule can take with this condition — see AgeScopes.</summary>
    public virtual IReadOnlyList<GenderScope> GenderScopes => RulesConstants.AnyGenderScope;

    public void ChangeVariant()
    {
        ChangeVariantInternal();
        SettingsChangeTracker.Raise();
    }

    protected virtual void ChangeVariantInternal() { }
}
