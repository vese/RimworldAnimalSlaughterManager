using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>Pregnancy axis: the «pregnant»/«not pregnant» states, closed by rule flags.</summary>
public sealed class PregnancyRuleGroup : RuleGroup<PregnancyRuleGroup>
{
    protected override void AcceptData(BasePriorityRule rule) { }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        int? closedPregnant = null;
        int? closedNotPregnant = null;

        // The rules that have closed a state by now — the sets a message tells of.
        IEnumerable<int> GetClaimers() => new[] { closedPregnant, closedNotPregnant }.Where(closer => closer.HasValue).Select(closer => closer.GetValueOrDefault());

        foreach (var (index, rule) in GetOrderedRules())
        {
            var has = ((PregnancyPriorityRule)rule).has;
            var alreadyClosed = has ? closedPregnant : closedNotPregnant;

            if (alreadyClosed is int closer)
            {
                MarkRedundant(addProblem, index, [closer], GetClaimers());
                continue;
            }

            if (has)
            {
                closedPregnant = index;
            }
            else
            {
                closedNotPregnant = index;
            }

            if (closedPregnant.HasValue && closedNotPregnant.HasValue)
            {
                MarkExhausts(addProblem, index, GetClaimers());
            }
        }
    }
}
