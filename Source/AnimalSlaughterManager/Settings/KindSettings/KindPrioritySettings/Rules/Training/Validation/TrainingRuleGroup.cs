using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>Training axis in three blocks of animals — not trained, trained partially, trained fully — and the
/// per-skill «learned / not learned» claims that cut across them. «Learned X» needs an animal with a training, so
/// it takes the partial and the full block; an animal not trained at all has not learned X either, so «not learned
/// X» takes all three; the two claims of one skill match every animal between them. Skill combinations are not
/// enumerated — a rule by one skill depends only on its own def.</summary>
public sealed class TrainingRuleGroup : RuleGroup<TrainingRuleGroup>
{
    public enum Status
    {
        None,
        Partial,
        Full,
    }

    private static readonly Status[] AllStatuses = [Status.None, Status.Partial, Status.Full];

    // Nothing to take: the closure keeps its books by the claims of the rules it walks.
    protected override void AcceptData(BasePriorityRule rule)
    {
    }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        var has = new Dictionary<string, int>();        // defName → index of the rule that closed «learned»
        var notHas = new Dictionary<string, int>();    // … «not learned»
        // status → the rules that take its block: the one that closed it and every later one that matches it — the
        // redundancy message picks the needed ones out of all of them.
        var statuses = new Dictionary<Status, List<int>>();

        // With `active` set, only the claims of the rules in it count.
        bool IsStatusCovered(Status status, ICollection<int>? active) =>
            statuses.TryGetValue(status, out var takers) && takers.Any(i => HasActiveClaim(i, active));

        bool IsNoneCovered(ICollection<int>? active = null) =>
            IsStatusCovered(Status.None, active)
            || notHas.Values.Any(i => HasActiveClaim(i, active)); // an animal not trained at all has learned no skill

        // «Learned» and «not learned» of one skill match every animal between them.
        bool IsPairCovered(ICollection<int>? active = null) =>
            has.Keys.Any(d => HasActiveClaim(has[d], active) && notHas.TryGetValue(d, out var i) && HasActiveClaim(i, active));

        bool IsCovered(Status status, ICollection<int>? active = null) => status switch
        {
            Status.None => IsNoneCovered(active),
            _ => IsStatusCovered(status, active) || IsPairCovered(active),
        };

        IEnumerable<int> GetAllClaimers() => has.Values.Concat(notHas.Values).Concat(statuses.Values.SelectMany(takers => takers));

        // The rules that have closed a state by now — the sets a message tells of: by their flag, or as the first taker
        // of a block. A later rule that matches a closed block took nothing of it.
        IEnumerable<int> GetClosers() => has.Values.Concat(notHas.Values).Concat(statuses.Values.Select(takers => takers[0]));

        // All the blocks the rule matches are closed: it is redundant. Otherwise it closes its own — and is the one
        // to close the last when no block is left.
        void Take(int index, Status[] blocks, Action close)
        {
            if (blocks.All(s => IsCovered(s)))
            {
                MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => blocks.All(s => IsCovered(s, active))), GetClosers());
                return;
            }

            close();

            if (AllStatuses.All(s => IsCovered(s)))
            {
                MarkExhausts(addProblem, index, GetClosers());
            }
        }

        foreach (var (index, rule) in GetOrderedRules())
        {
            switch (rule)
            {
                case TrainingPriorityRule { trainable: not null } specific:
                    {
                        var def = specific.trainable.defName;
                        var flags = specific.has ? has : notHas;

                        if (flags.TryGetValue(def, out var flagCloser))
                        {
                            MarkRedundant(addProblem, index, [flagCloser], GetClosers());
                            break;
                        }

                        Take(index, specific.has ? [Status.Partial, Status.Full] : AllStatuses, () => flags[def] = index);
                        break;
                    }

                case TrainingGeneralPriorityRule general:
                    {
                        var blocks = GetStatuses(general.type).ToArray();
                        Take(index, blocks, () =>
                        {
                            foreach (var status in blocks)
                            {
                                if (!statuses.TryGetValue(status, out var takers))
                                {
                                    takers = [];
                                    statuses[status] = takers;
                                }

                                takers.Add(index);
                            }
                        });
                        break;
                    }
            }
        }
    }

    private static IEnumerable<Status> GetStatuses(TrainingGeneralType type)
    {
        switch (type)
        {
            case TrainingGeneralType.None:
                return [Status.None];
            case TrainingGeneralType.Partial:
                return [Status.Partial];
            case TrainingGeneralType.PartialOrFull:
                return [Status.Partial, Status.Full];
            case TrainingGeneralType.Full:
                return [Status.Full];
            default:
                return [];
        }
    }
}
