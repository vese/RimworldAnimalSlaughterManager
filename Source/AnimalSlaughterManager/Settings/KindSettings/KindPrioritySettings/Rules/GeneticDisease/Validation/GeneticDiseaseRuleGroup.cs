using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>The genetic disease axis: the «has»/«has not» states, closed by rule flags.</summary>
public sealed class GeneticDiseaseRuleGroup : RuleGroup<GeneticDiseaseRuleGroup>
{
    protected override void AcceptData(BasePriorityRule rule) { }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        int? closedHas = null;
        int? closedNotHas = null;

        // The rules that have closed a state by now — the sets a message tells of.
        IEnumerable<int> GetClosers() => new[] { closedHas, closedNotHas }.Where(closer => closer.HasValue).Select(closer => closer.GetValueOrDefault());

        foreach (var (index, rule) in GetOrderedRules())
        {
            var has = ((GeneticDiseasePriorityRule)rule).has;
            var alreadyClosed = has ? closedHas : closedNotHas;

            if (alreadyClosed is int closer)
            {
                MarkRedundant(addProblem, index, [closer], GetClosers());
                continue;
            }

            if (has)
            {
                closedHas = index;
            }
            else
            {
                closedNotHas = index;
            }

            if (closedHas.HasValue && closedNotHas.HasValue)
            {
                MarkExhausts(addProblem, index, GetClosers());
            }
        }
    }
}
