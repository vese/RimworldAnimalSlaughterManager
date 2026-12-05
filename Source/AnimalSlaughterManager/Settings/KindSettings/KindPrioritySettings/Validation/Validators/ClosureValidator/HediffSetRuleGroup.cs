using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>
/// The axis of one kind of hediffs: per-hediff «has it / has it not» flags plus the two aggregate axes — «has none
/// of them» and «has any of them». The combinations of hediffs are not enumerated: a rule by one hediff depends only
/// on it, so the coverage factorizes per axis. The concrete group tells a rule by one hediff of the kind from the
/// rule by any of them.
/// </summary>
public abstract class HediffSetRuleGroup<TSelf> : RuleGroup<TSelf> where TSelf : HediffSetRuleGroup<TSelf>, new()
{
    private readonly HashSet<string> hediffs = new();

    protected sealed override void AcceptData(BasePriorityRule rule)
    {
        if (FlagOf(rule) is { } flag)
        {
            hediffs.Add(flag.Hediff);
        }
    }

    /// <summary>The hediff and the polarity of a rule by one hediff of the kind; null when the rule is by none or names none.</summary>
    protected abstract (string Hediff, bool Has)? FlagOf(BasePriorityRule rule);

    /// <summary>The polarity of the rule by any hediff of the kind; null when the rule is none.</summary>
    protected abstract bool? AnyOf(BasePriorityRule rule);

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        var has = new Dictionary<string, int>();     // defName → index of the rule that closed «has it»
        var notHas = new Dictionary<string, int>(); // … «has it not»
        int? noneClaimer = null;                     // «has none of the mentioned hediffs»
        int? anyClaimer = null;                      // «has at least one of them»

        // With `active` set, only the claims of the rules in it count.
        bool IsNoneCovered(ICollection<int>? active = null) =>
            HasActiveClaim(noneClaimer, active) || notHas.Values.Any(i => HasActiveClaim(i, active));

        bool IsAnyCovered(ICollection<int>? active = null) => HasActiveClaim(anyClaimer, active)
            || has.Keys.Any(d => HasActiveClaim(has[d], active) && notHas.TryGetValue(d, out var i) && HasActiveClaim(i, active))
            || hediffs.All(d => has.TryGetValue(d, out var i) && HasActiveClaim(i, active));

        bool IsSpaceCovered(ICollection<int>? active = null) => IsNoneCovered(active) && IsAnyCovered(active);

        IEnumerable<int> GetAllClaimers() =>
            has.Values
                .Concat(notHas.Values)
                .Concat(noneClaimer.HasValue ? new[] { noneClaimer.Value } : [])
                .Concat(anyClaimer.HasValue ? new[] { anyClaimer.Value } : []);

        foreach (var (index, rule) in GetOrderedRules())
        {
            if (FlagOf(rule) is { } flag)
            {
                var hediff = flag.Hediff;

                if (flag.Has)
                {
                    if (has.TryGetValue(hediff, out var flagCloser))
                    {
                        MarkRedundant(addProblem, index, [flagCloser]);
                        continue;
                    }

                    if (anyClaimer is int anyIndex)
                    {
                        MarkRedundant(addProblem, index, [anyIndex]);
                        continue;
                    }

                    if (IsSpaceCovered())
                    {
                        MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => IsSpaceCovered(active)));
                        continue;
                    }

                    has[hediff] = index;
                }
                else
                {
                    if (notHas.TryGetValue(hediff, out var flagCloser))
                    {
                        MarkRedundant(addProblem, index, [flagCloser]);
                        continue;
                    }

                    if (IsSpaceCovered())
                    {
                        MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => IsSpaceCovered(active)));
                        continue;
                    }

                    if (hediffs.Count == 1 && noneClaimer is int noneIndex)
                    {
                        // The only mentioned hediff: «has none» closes the same single state.
                        MarkRedundant(addProblem, index, [noneIndex]);
                        continue;
                    }

                    notHas[hediff] = index;
                }

                if (IsSpaceCovered())
                {
                    MarkExhausts(addProblem, index);
                }
            }
            else if (AnyOf(rule) is { } any)
            {
                if (any)
                {
                    if (anyClaimer is int claimer)
                    {
                        MarkRedundant(addProblem, index, [claimer]);
                        continue;
                    }

                    if (IsAnyCovered())
                    {
                        MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => IsAnyCovered(active)));
                        continue;
                    }

                    anyClaimer = index;
                }
                else
                {
                    if (noneClaimer is int claimer)
                    {
                        MarkRedundant(addProblem, index, [claimer]);
                        continue;
                    }

                    if (IsNoneCovered())
                    {
                        MarkRedundant(addProblem, index, GetNeededClaimers(notHas.Values, active => IsNoneCovered(active)));
                        continue;
                    }

                    noneClaimer = index;
                }

                if (IsSpaceCovered())
                {
                    MarkExhausts(addProblem, index);
                }
            }
        }
    }
}
