using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// Base rule group: registers rules with indices; concrete groups take their data in <see cref="AcceptData"/> and run
/// the closure check in <see cref="ValidateClosure"/>.
/// </summary>
public abstract class RuleGroup<TSelf> : IRuleGroup where TSelf : RuleGroup<TSelf>, new()
{
    private readonly Dictionary<Type, List<(int index, BasePriorityRule rule)>> rules = new();

    public IReadOnlyDictionary<Type, List<(int index, BasePriorityRule rule)>> Rules => rules;

    public void Accept(BasePriorityRule rule, int index)
    {
        if (!rules.TryGetValue(rule.GetType(), out var list))
        {
            list = [];
            rules[rule.GetType()] = list;
        }

        list.Add((index, rule));
        AcceptData(rule);
    }

    /// <summary>Take the concrete data (def names, polarity) from the rules of this group.</summary>
    protected abstract void AcceptData(BasePriorityRule rule);

    public abstract void ValidateClosure(Action<int, string> addProblem);

    /// <summary>The group's rules in list order.</summary>
    protected IEnumerable<(int index, BasePriorityRule rule)> OrderedRules() =>
        rules.Values.SelectMany(list => list).OrderBy(entry => entry.index);

    /// <summary>Marks the rule redundant, listing the 1-based numbers of the rules that
    /// closed its states.</summary>
    protected static void MarkRedundant(Action<int, string> addProblem, int index, IEnumerable<int> closers)
    {
        var numbers = closers.Distinct().OrderBy(n => n).Select(n => n + 1);
        addProblem(index, ASMKeys.ValidationRedundant.Translate(string.Join(", ", numbers)));
    }

    protected static void MarkExhausts(Action<int, string> addProblem, int index)
    {
        addProblem(index, ASMKeys.ValidationExhausts.Translate());
    }
}
