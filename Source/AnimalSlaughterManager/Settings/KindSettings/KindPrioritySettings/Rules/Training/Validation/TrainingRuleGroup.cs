using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>Training axis in three blocks of animals — not trained, trained partially, trained fully — and the
/// per-skill «learned / not learned» claims that cut across them. «Learned X» needs an animal with a training, so
/// it takes the partial and the full block; an animal not trained at all has not learned X either, so «not learned
/// X» takes all three; the two claims of one skill match every animal between them. Skill combinations are not
/// enumerated — a rule by one skill depends only on its own def. Without a kind the set of skills is open and the
/// closure keeps to these blocks; with one (<see cref="Kind"/>) it enumerates the kind's animals instead — every set
/// of the skills the game lets the kind be trained in, as learned.</summary>
public sealed class TrainingRuleGroup : RuleGroup<TrainingRuleGroup>, IKindRuleGroup
{
    public enum Status
    {
        None,
        Partial,
        Full,
    }

    private static readonly Status[] AllStatuses = [Status.None, Status.Partial, Status.Full];

    // More skills than a game gives a kind: the closure keeps to the blocks of the kindless model rather than walk
    // through every set of them (Specs/validation-rules.md, «Умения вида»).
    private const int MaxKindSkills = 20;

    public ThingDef? Kind { get; set; }

    // Nothing to take: the closure keeps its books by the claims of the rules it walks.
    protected override void AcceptData(BasePriorityRule rule)
    {
    }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        var kind = Kind;

        if (kind == null)
        {
            ValidateKindlessClosure(addProblem);
            return;
        }

        // The skills the game lets the kind be trained in, in the game's list order: an animal of the kind has learned
        // some of them — the answer is about the kind, as the notice of a row is.
        var skills = TrainableUtility.TrainableDefsInListOrder
            .Where(trainable => TrainingApplicabilityHelper.IsApplicableToKind(trainable, kind))
            .ToArray();

        if (skills.Length > MaxKindSkills)
        {
            ValidateKindlessClosure(addProblem);
            return;
        }

        ValidateKindClosure(addProblem, skills);
    }

    // An animal of the kind is the set of the skills it has learned; the rule matching it takes it, the first in the
    // list to match it. A rule every animal of which is taken already is redundant; one after which no animal is
    // left exhausts the group. The rules are asked what they match by <see cref="IsMatchedBy"/> — the condition of
    // their own Matches, over the animal's training alone.
    private void ValidateKindClosure(Action<int, string> addProblem, TrainableDef[] skills)
    {
        int full = (1 << skills.Length) - 1;

        // The rule that took the animal, by state; -1 while the animal is not taken.
        var takerOf = new int[full + 1];
        Array.Fill(takerOf, -1);

        // The rules walked so far, in list order: the candidates the message of a redundant rule names.
        var above = new List<(int index, BasePriorityRule rule)>();

        // The rules that have taken an animal first, in list order — the rules that have closed a state by now.
        var closers = new List<int>();

        foreach (var (index, rule) in GetOrderedRules())
        {
            var mine = Enumerable.Range(0, full + 1).Where(state => IsMatchedBy(rule, state, skills, full)).ToArray();

            // The rule takes no animal of the kind: «learned X» of a skill the game does not let the kind be trained
            // in, or «trained partially» of a kind with one skill. There is no notice to give but the rule's own; the
            // closure has nothing to name.
            if (mine.Length == 0)
            {
                above.Add((index, rule));
                continue;
            }

            if (mine.All(state => takerOf[state] >= 0))
            {
                // The candidates are every rule above that matches an animal of the redundant one's, not the first taker
                // of each alone: a rule above the first taker may cover the animal as well, and be the one rule enough.
                var claimers = above.Where(entry => mine.Any(state => IsMatchedBy(entry.rule, state, skills, full))).Select(entry => entry.index);
                MarkRedundant(addProblem, index, GetNeededClaimers(claimers, active => mine.All(state => above.Any(entry => active.Contains(entry.index) && IsMatchedBy(entry.rule, state, skills, full)))), closers);
                above.Add((index, rule));
                continue;
            }

            foreach (var state in mine)
            {
                if (takerOf[state] < 0)
                {
                    takerOf[state] = index;
                }
            }

            closers.Add(index);

            if (takerOf.All(taker => taker >= 0))
            {
                MarkExhausts(addProblem, index, closers);
            }

            above.Add((index, rule));
        }
    }

    // Whether the rule matches an animal of the kind that has learned exactly the skills set in the state — a bit per
    // skill of <paramref name="skills"/>; <paramref name="full"/> is the state of every skill learned.
    private static bool IsMatchedBy(BasePriorityRule rule, int state, TrainableDef[] skills, int full)
    {
        switch (rule)
        {
            case TrainingPriorityRule specific:
            {
                var bit = Array.IndexOf(skills, specific.trainable); // -1: the game does not let the kind be trained in the skill

                return specific.has ? bit >= 0 && (state & (1 << bit)) != 0 : bit < 0 || (state & (1 << bit)) == 0;
            }

            case TrainingGeneralPriorityRule general:
                return general.type switch
                {
                    TrainingGeneralType.None => state == 0,
                    TrainingGeneralType.Partial => state != 0 && state != full,
                    TrainingGeneralType.PartialOrFull => state != 0,
                    TrainingGeneralType.Full => state == full,
                    _ => false,
                };

            default:
                return false;
        }
    }

    // The closure without a kind: the set of skills is open, so the animals are the three blocks and the rules'
    // claims close them.
    private void ValidateKindlessClosure(Action<int, string> addProblem)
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
