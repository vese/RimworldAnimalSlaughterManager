using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>Dragon genome axis: the «with»/«without» states, closed by rule flags.</summary>
public sealed class DragonGenomeRuleGroup : RuleGroup<DragonGenomeRuleGroup>
{
    protected override void AcceptData(BasePriorityRule rule) { }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        int? closedWith = null;
        int? closedWithout = null;

        // The rules that have closed a state by now — the sets a message tells of.
        IEnumerable<int> GetClosers() => new[] { closedWith, closedWithout }.Where(closer => closer.HasValue).Select(closer => closer.GetValueOrDefault());

        foreach (var (index, rule) in GetOrderedRules())
        {
            var has = ((DragonGenomePriorityRule)rule).has;
            var alreadyClosed = has ? closedWith : closedWithout;

            if (alreadyClosed is int closer)
            {
                MarkRedundant(addProblem, index, [closer], GetClosers());
                continue;
            }

            if (has)
            {
                closedWith = index;
            }
            else
            {
                closedWithout = index;
            }

            if (closedWith.HasValue && closedWithout.HasValue)
            {
                MarkExhausts(addProblem, index, GetClosers());
            }
        }
    }
}
