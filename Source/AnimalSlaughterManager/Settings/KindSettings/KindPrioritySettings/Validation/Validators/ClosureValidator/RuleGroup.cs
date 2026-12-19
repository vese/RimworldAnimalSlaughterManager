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
    private readonly Dictionary<int, BasePriorityRule> rulesByIndex = new();

    public IReadOnlyDictionary<Type, List<(int index, BasePriorityRule rule)>> Rules => rules;

    public void Accept(BasePriorityRule rule, int index)
    {
        if (!rules.TryGetValue(rule.GetType(), out var list))
        {
            list = [];
            rules[rule.GetType()] = list;
        }

        list.Add((index, rule));
        rulesByIndex[index] = rule;
        AcceptData(rule);
    }

    /// <summary>Take the concrete data (def names, polarity) from the rules of this group.</summary>
    protected abstract void AcceptData(BasePriorityRule rule);

    public abstract void ValidateClosure(Action<int, string> addProblem);

    /// <summary>The group's rules in list order.</summary>
    protected IEnumerable<(int index, BasePriorityRule rule)> GetOrderedRules() =>
        rules.Values.SelectMany(list => list).OrderBy(entry => entry.index);

    /// <summary>Marks the rule redundant, naming the rules that together close its states — each by the caption of
    /// its row and its number; every claim is a rule of this group.</summary>
    protected void MarkRedundant(Action<int, string> addProblem, int index, IEnumerable<int> closers)
    {
        // A duplicate of an earlier rule of the group is told of by the duplicate message alone.
        if (IsDuplicateOfEarlier(index))
        {
            return;
        }

        var names = closers.Distinct().OrderBy(n => n).Select(n => RuleNamingHelper.GetNameWithNumber(rulesByIndex[n], n));
        addProblem(index, ASMKeys.ValidationRedundant.Translate(string.Join(", ", names)));
    }

    protected static void MarkExhausts(Action<int, string> addProblem, int index)
    {
        addProblem(index, ASMKeys.ValidationExhausts.Translate());
    }

    /// <summary>Whether an earlier rule of the group is the rule's duplicate — asked of the earlier rule, as the
    /// duplicate validator asks it.</summary>
    private bool IsDuplicateOfEarlier(int index) =>
        rulesByIndex.Any(entry => entry.Key < index && entry.Value.IsDuplicate(rulesByIndex[index]));

    /// <summary>Whether the rule that closed a state still counts: it must exist and, with
    /// <paramref name="active"/> set, be in it.</summary>
    protected static bool HasActiveClaim(int? claimer, ICollection<int>? active) =>
        claimer.HasValue && (active is null || active.Contains(claimer.Value));

    /// <summary>The claimers that alone still cover the redundant rule: each one, latest first, is
    /// dropped while the remaining ones suffice.</summary>
    protected static IEnumerable<int> GetNeededClaimers(IEnumerable<int> claimers, Func<ICollection<int>, bool> covered)
    {
        var needed = claimers.ToHashSet();

        foreach (var claimer in needed.OrderByDescending(n => n).ToList())
        {
            needed.Remove(claimer);

            if (!covered(needed))
            {
                needed.Add(claimer);
            }
        }

        return needed;
    }
}
