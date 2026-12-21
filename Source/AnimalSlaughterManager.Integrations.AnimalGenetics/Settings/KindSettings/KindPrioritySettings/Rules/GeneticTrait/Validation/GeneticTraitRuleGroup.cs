using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>
/// Genetic trait axis (Specs/validation-rules.md, «Спека 11»): per genetic trait two half-lines of values — «below the threshold»
/// and «above it»; a value exactly at a threshold is in neither. A rule claims the half-line of its direction
/// from its own threshold. Rules of different genetic traits are independent: a genetic trait's claims close nothing of another's.
/// </summary>
public sealed class GeneticTraitRuleGroup : RuleGroup<GeneticTraitRuleGroup>
{
    // What the rules above have claimed of a genetic trait: the index of the rule that claimed «below» and of the one
    // that claimed «above»; null while unclaimed.
    private sealed class Claim
    {
        public int? Below;

        public int? Above;
    }

    private readonly Dictionary<string, Claim> claims = new(); // defName of the genetic trait → what is claimed

    protected override void AcceptData(BasePriorityRule rule)
    {
        if (rule is GeneticTraitPriorityRule { geneticTrait: not null } geneticTraitRule && !claims.ContainsKey(geneticTraitRule.geneticTrait.defName))
        {
            claims[geneticTraitRule.geneticTrait.defName] = new Claim();
        }
    }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        // The claimer's threshold is asked of the claimer rule itself.
        var rules = Rules[typeof(GeneticTraitPriorityRule)];
        var byIndex = rules.ToDictionary(entry => entry.index, entry => (GeneticTraitPriorityRule)entry.rule);

        // Both half-lines are claimed and leave no value between the thresholds: below A closes everything
        // under A, above B everything over B — together everything when A is above B.
        bool IsFull(Claim claim) =>
            claim.Below is int below && claim.Above is int above && byIndex[below].threshold > byIndex[above].threshold;

        // The half-line the `holder` rule claimed holds the whole half-line of `current`: one direction, and
        // a threshold that is not narrower — «below» not higher, «above» not lower.
        static bool IsInsideHolder(GeneticTraitPriorityRule current, GeneticTraitPriorityRule holder) =>
            current.above == holder.above &&
            (current.above ? holder.threshold <= current.threshold : holder.threshold >= current.threshold);

        // The rules that have claimed a state by now — the sets a message tells of.
        static IEnumerable<int> GetClosers(Claim claim) =>
            new[] { claim.Below, claim.Above }.Where(claimer => claimer.HasValue).Select(claimer => claimer!.Value);

        foreach (var (index, rule) in GetOrderedRules())
        {
            if (rule is not GeneticTraitPriorityRule { geneticTrait: not null } current)
            {
                continue;
            }

            var claim = claims[current.geneticTrait.defName];
            var same = current.above ? claim.Above : claim.Below;
            bool full = IsFull(claim);
            var holder = same is int claimed && IsInsideHolder(current, byIndex[claimed]) ? claimed : (int?)null;

            if (full || holder.HasValue)
            {
                var closers = full ? GetClosers(claim) : [holder!.Value];
                MarkRedundant(addProblem, index, closers, GetClosers(claim));
                continue;
            }

            if (current.above)
            {
                claim.Above = index;
            }
            else
            {
                claim.Below = index;
            }

            if (IsFull(claim))
            {
                MarkExhausts(addProblem, index, GetClosers(claim));
            }
        }
    }
}
