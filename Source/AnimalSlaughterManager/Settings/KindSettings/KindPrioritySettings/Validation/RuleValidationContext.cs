using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Per-validation accumulator: for each rule asks its rule groups (IRuleGroup), creates or reuses them, lets them take
/// the rule's data and registers the rule's validators; after the pass every registered validator runs once.
/// </summary>
public sealed class RuleValidationContext
{
    private readonly Dictionary<Type, IRuleGroup> sets = new();
    private readonly Dictionary<Type, IRuleSetValidator> validators = new();
    private readonly Dictionary<Type, List<(int index, BasePriorityRule rule)>> rulesByType = new();

    public IEnumerable<IRuleGroup> Sets => sets.Values;

    public IEnumerable<IRuleSetValidator> Validators => validators.Values;

    /// <summary>Rules by rule type, with their indices — same-type checks run over these lists.</summary>
    public IReadOnlyDictionary<Type, List<(int index, BasePriorityRule rule)>> RulesByType => rulesByType;

    /// <summary>The kind whose rule lists are validated — given to the groups whose closure depends on it
    /// (<see cref="IKindRuleGroup"/>); null when no kind is given.</summary>
    public ThingDef? Kind { get; }

    public RuleValidationContext() : this(null)
    {
    }

    public RuleValidationContext(ThingDef? kind)
    {
        Kind = kind;
    }

    /// <summary>Stores the rule: feeds its rule groups, indexes it by type and registers its validators.</summary>
    public void Add(BasePriorityRule rule, int index)
    {
        if (!rulesByType.TryGetValue(rule.GetType(), out var typed))
        {
            typed = [];
            rulesByType[rule.GetType()] = typed;
        }

        typed.Add((index, rule));

        foreach (var setType in rule.RuleGroupTypes)
        {
            if (!sets.TryGetValue(setType, out var set))
            {
                set = (IRuleGroup)Activator.CreateInstance(setType)!;
                sets[setType] = set;

                if (set is IKindRuleGroup kindGroup)
                {
                    kindGroup.Kind = Kind;
                }
            }

            set.Accept(rule, index);
        }

        foreach (var validator in rule.Validators)
        {
            validators.TryAdd(validator.GetType(), validator);
        }
    }
}
