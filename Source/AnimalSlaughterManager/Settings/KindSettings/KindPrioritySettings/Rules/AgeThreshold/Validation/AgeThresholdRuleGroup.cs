using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>
/// Age threshold axis (Specs/validation-rules.md, «Спека 12»): the age in whole years, two half-lines — «under the
/// threshold» and «not less than it»; an age exactly at a threshold is «not less than». A rule claims the half-line of
/// its direction from its own threshold. Rules of other groups close nothing here.
/// </summary>
public sealed class AgeThresholdRuleGroup : RuleGroup<AgeThresholdRuleGroup>
{
    // What the rules above have claimed: the rules that claimed «under», and those that claimed «not less than» — every
    // claim of its own, the message of redundancy names those of them that are needed.
    private readonly List<(int index, int years)> under = [];
    private readonly List<(int index, int years)> atLeast = [];

    protected override void AcceptData(BasePriorityRule rule) { }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        // Both half-lines are claimed and leave no age between the thresholds: «under A» closes every age under A,
        // «not less than B» every age from B on — together every age when B is not above A.
        bool IsFull() =>
            under.Count > 0 && atLeast.Count > 0 && atLeast.Min(claim => claim.years) <= under.Max(claim => claim.years);

        // The half-line the `holder` rule claimed holds the whole half-line of the `current` rule: one direction, and
        // a threshold that is not narrower — «under» not lower, «not less than» not higher.
        static bool IsInsideHolder(AgeThresholdPriorityRule current, int holderYears) =>
            current.atLeast ? holderYears <= current.years : holderYears >= current.years;

        // The rules that have claimed a state by now — the sets a message tells of.
        IEnumerable<int> GetClosers() => under.Concat(atLeast).Select(claim => claim.index);

        foreach (var (index, rule) in GetOrderedRules())
        {
            if (rule is not AgeThresholdPriorityRule current)
            {
                continue;
            }

            var same = current.atLeast ? atLeast : under;
            var holders = same.Where(claim => IsInsideHolder(current, claim.years)).Select(claim => claim.index).ToList();

            if (IsFull())
            {
                MarkRedundant(addProblem, index, GetClosers(), GetClosers());
                continue;
            }

            if (holders.Count > 0)
            {
                MarkRedundant(addProblem, index, GetNeededClaimers(holders, left => left.Count > 0), GetClosers());
                continue;
            }

            (current.atLeast ? atLeast : under).Add((index, current.years));

            if (IsFull())
            {
                MarkExhausts(addProblem, index, GetClosers());
            }
        }
    }
}
