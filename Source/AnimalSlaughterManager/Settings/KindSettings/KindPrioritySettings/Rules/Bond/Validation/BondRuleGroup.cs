using System;

namespace ASM;

/// <summary>Bond axis: the «bonded»/«not bonded» states, closed by rule flags.</summary>
public sealed class BondRuleGroup : RuleGroup<BondRuleGroup>
{
    protected override void AcceptData(BasePriorityRule rule) { }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        int? closedBonded = null;
        int? closedNotBonded = null;

        foreach (var (index, rule) in GetOrderedRules())
        {
            var has = ((BondPriorityRule)rule).has;
            var alreadyClosed = has ? closedBonded : closedNotBonded;

            if (alreadyClosed is int closer)
            {
                MarkRedundant(addProblem, index, [closer]);
                continue;
            }

            if (has)
            {
                closedBonded = index;
            }
            else
            {
                closedNotBonded = index;
            }

            if (closedBonded.HasValue && closedNotBonded.HasValue)
            {
                MarkExhausts(addProblem, index);
            }
        }
    }
}
