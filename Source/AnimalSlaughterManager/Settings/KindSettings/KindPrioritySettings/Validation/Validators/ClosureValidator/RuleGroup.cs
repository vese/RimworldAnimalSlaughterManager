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
    /// its row and its number; every claim is a rule of this group. The message then tells of the group's sets
    /// (<see cref="SetsInfo"/>): those the rules above closed, and that this rule closes none.</summary>
    protected void MarkRedundant(Action<int, string> addProblem, int index, IEnumerable<int> closers, IEnumerable<int> claimers)
    {
        var names = closers.Distinct().OrderBy(n => n).Select(n => RuleNamingHelper.GetNameWithNumber(rulesByIndex[n], n));
        string headline = ASMKeys.ValidationRedundant.Translate(string.Join(", ", names));

        addProblem(index, headline + SetsInfo(index, claimers, closes: false));
    }

    /// <summary>Marks the rule exhausting: it has closed the last open state. The message names no rule; it tells of
    /// the group's sets — those the rules above closed and the one this rule does. <paramref name="claimers"/> are
    /// the rules that hold a claim by now, this one among them once it has claimed.</summary>
    protected void MarkExhausts(Action<int, string> addProblem, int index, IEnumerable<int> claimers)
    {
        string headline = ASMKeys.ValidationExhausts.Translate();

        addProblem(index, headline + SetsInfo(index, claimers, closes: true));
    }

    /// <summary>
    /// The group's sets as a message tells of them, on the lines after its own (Specs/validation-rules.md, «Множества в
    /// сообщении о закрытии»): the sets the rules above closed — one per rule that holds a claim — and, with
    /// <paramref name="closes"/>, the one the rule closes. A set is named by the caption of the rule that closed it,
    /// without the number: the caption with the number is a rule's name, for the player to go and fix; here the
    /// message tells which animals are taken.
    /// </summary>
    private string SetsInfo(int index, IEnumerable<int> claimers, bool closes)
    {
        string Sets(IEnumerable<int> rules) => string.Join(", ", rules.Distinct().OrderBy(i => i).Select(i => ASMKeys.ValidationSetRef.Translate(rulesByIndex[i].Label)));

        // The arguments are made before the key is taken: a key goes straight to Translate — the assembly is read for
        // keys carried elsewhere untranslated.
        var closed = Sets(claimers.Where(i => i != index));
        var ownSet = Sets([index]);
        string above = ASMKeys.ValidationSetsClosedAbove.Translate(closed);
        string own = closes ? ASMKeys.ValidationSetsCloses.Translate(ownSet) : ASMKeys.ValidationSetsClosesNone.Translate();

        return "\n" + above + "\n" + own;
    }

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
