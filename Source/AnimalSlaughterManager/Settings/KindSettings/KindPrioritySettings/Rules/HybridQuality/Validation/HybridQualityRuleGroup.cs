using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>
/// The hybrid quality axis (Specs/validation-rules.md, «Спека 12»): one line of the game's grades; a rule claims the
/// half-line of its direction from its own level — «below X» everything under X, «not below X» X and everything over it.
/// The two half-lines of one level meet without a gap, so «below A» and «not below B» together take every animal when
/// A is not below B: a value of exactly A is taken by «not below B». The group closes nothing of another group's rules.
/// </summary>
public sealed class HybridQualityRuleGroup : RuleGroup<HybridQualityRuleGroup>
{
    // The index of the rule that has claimed «below» by now and of the one that has claimed «not below»; null while unclaimed.
    private int? below;
    private int? above;

    protected override void AcceptData(BasePriorityRule rule)
    {
    }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        var rules = Rules[typeof(HybridQualityPriorityRule)];
        var byIndex = rules.ToDictionary(entry => entry.index, entry => (HybridQualityPriorityRule)entry.rule);
        below = null;
        above = null;

        // Both half-lines are claimed and leave no grade between them: below A closes everything under A, not below B
        // everything from B — together everything when A is not below B.
        bool IsFull() => below is int low && above is int high && byIndex[low].quality >= byIndex[high].quality;

        // The half-line the holder rule claimed holds the whole half-line of the current rule: one direction, and a level
        // that is not narrower — «below» not lower, «not below» not higher.
        static bool IsInsideHolder(HybridQualityPriorityRule current, HybridQualityPriorityRule holder) =>
            current.above == holder.above &&
            (current.above ? holder.quality <= current.quality : holder.quality >= current.quality);

        // The rules that have claimed a half-line by now — the sets a message tells of.
        IEnumerable<int> GetClosers() => new[] { below, above }.Where(claimer => claimer.HasValue).Select(claimer => claimer!.Value);

        foreach (var (index, rule) in GetOrderedRules())
        {
            if (rule is not HybridQualityPriorityRule current)
            {
                continue;
            }

            var same = current.above ? above : below;
            var holder = same is int claimed && IsInsideHolder(current, byIndex[claimed]) ? claimed : (int?)null;
            bool full = IsFull();

            if (full || holder.HasValue)
            {
                MarkRedundant(addProblem, index, full ? GetClosers() : [holder!.Value], GetClosers());
                continue;
            }

            if (current.above)
            {
                above = index;
            }
            else
            {
                below = index;
            }

            if (IsFull())
            {
                MarkExhausts(addProblem, index, GetClosers());
            }
        }
    }
}
