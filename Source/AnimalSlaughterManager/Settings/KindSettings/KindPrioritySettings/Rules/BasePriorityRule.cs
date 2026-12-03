using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

public abstract class BasePriorityRule : IExposable
{
    /// <summary>
    /// True when a def this rule references failed to resolve on load (its mod is disabled); such entries are no-ops
    /// and get pruned.
    /// </summary>
    public virtual bool HasNullDef { get; } = false;

    /// <summary>The rule's preset model.</summary>
    public abstract BasePriorityRulePreset ToPreset();

    public abstract string Label { get; }
    public abstract BasePriorityRule Clone();
    public abstract void ExposeData();

    /// <summary>
    /// The rule groups this rule takes part in; empty for a rule that is not validated. The context asks the rule for
    /// them and does the rest itself.
    /// </summary>
    public virtual IEnumerable<Type> RuleGroupTypes => Type.EmptyTypes;

    /// <summary>The validators this rule needs.</summary>
    public virtual IEnumerable<IRuleSetValidator> Validators => [];

    public abstract bool Matches(Pawn? p);

    /// <summary>True when the other rule is an identical duplicate; coverage is ICoversRule&lt;TOther&gt;.</summary>
    public virtual bool IsDuplicate(BasePriorityRule other) => false;

    public void ChangeVariant()
    {
        ChangeVariantInternal();
        SettingsChangeTracker.Raise();
    }

    protected virtual void ChangeVariantInternal() { }
}
