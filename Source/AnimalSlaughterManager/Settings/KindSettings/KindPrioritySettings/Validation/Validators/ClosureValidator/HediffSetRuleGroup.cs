using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>
/// The axis of one kind of hediffs: per-hediff «has it / has it not» flags plus the states of an animal the
/// rules by any of the kind count — the parts of the kind. A disease, an implant, an infection and an
/// addiction are one part each; an injury is three — a wound that still heals, a lasting one (a scar or a body
/// part that is gone) and a body part that is gone, which the lasting one covers.
/// The combinations of hediffs are not enumerated: whether an animal is left to a rule is read off the claims
/// made so far. An animal may carry a hediff of the kind that no rule names, so one hediff's two claims
/// alone take every animal, and «has none» above does not take «has it not» below. The concrete group tells
/// a rule by one hediff of the kind from the rule by any of them.
/// </summary>
public abstract class HediffSetRuleGroup<TSelf> : RuleGroup<TSelf> where TSelf : HediffSetRuleGroup<TSelf>, new()
{
    // Nothing to take: the closure keeps its books by the flags of the rules it walks.
    protected sealed override void AcceptData(BasePriorityRule rule)
    {
    }

    /// <summary>How many states of an animal the rules by any hediff of the kind count — see the class.</summary>
    protected abstract int PartCount { get; }

    /// <summary>The hediff and the polarity of a rule by one hediff of the kind; null when the rule is by none or names none.</summary>
    protected abstract (string Hediff, bool Has)? FlagOf(BasePriorityRule rule);

    /// <summary>The state the rule by any hediff of the kind counts, by its number, and whether the rule takes the animal in it; null when the rule is by none.</summary>
    protected abstract (int Part, bool In)? AnyOf(BasePriorityRule rule);

    /// <summary>
    /// Whether an animal carrying the hediff can be in the part. True for every part unless the group says
    /// otherwise: a body part that is gone is a lasting injury alone.
    /// </summary>
    protected virtual bool CanLieIn(string hediff, int part) => true;

    /// <summary>
    /// Whether every animal in one part is in another too — the part lies within the other. False for every pair
    /// unless the group says otherwise: a body part that is gone is a lasting injury.
    /// </summary>
    protected virtual bool IsPartWithin(int part, int other) => false;

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        var has = new Dictionary<string, int>();     // defName → index of the rule that claimed «has it»
        var notHas = new Dictionary<string, int>(); // … «has it not»
        var inClaim = new int?[PartCount];           // … «is in the part»
        var outClaim = new int?[PartCount];          // … «is out of the part»

        IEnumerable<int> Parts() => Enumerable.Range(0, PartCount);

        // The claims by any of a part, as rule indices: every claim of them has a rule behind it once it is made.
        IEnumerable<int> PartClaims(int?[] claims) => claims.Where(claimer => claimer.HasValue).Select(claimer => claimer.GetValueOrDefault());

        // Every claim here is a rule that has closed a state — a claimed state is never claimed again —, so the claimers are the closers.
        IEnumerable<int> GetAllClaimers() =>
            has.Values
                .Concat(notHas.Values)
                .Concat(PartClaims(inClaim))
                .Concat(PartClaims(outClaim));

        // Whether an animal is left that no claim in `active` takes — and that meets what the rule under test asks of it:
        // the hediff it names, carried or lacked, or the part it counts, entered or left out. An animal a claim by one
        // hediff does not take carries the hediff or lacks it; an animal a claim by any of a part does not take is out
        // of it, one a claim by none of it does not take is in it. The hediffs no rule names make every such animal
        // real — a wound and a scar of another injury, or no injury at all — unless the claims contradict one another
        // or leave a carried hediff no part to lie in.
        bool IsAnimalLeft(ICollection<int>? active, (string Hediff, bool Has)? byHediff = null, (int Part, bool In)? byPart = null)
        {
            bool Active(int? claim) => HasActiveClaim(claim, active);

            bool Carries(string hediff) => byHediff == (hediff, true) || (notHas.TryGetValue(hediff, out var notClaim) && Active(notClaim));
            bool Lacks(string hediff) => byHediff == (hediff, false) || (has.TryGetValue(hediff, out var hasClaim) && Active(hasClaim));
            // An animal out of a part is out of the parts lying within it; one in a part is in those it lies within.
            bool IsOut(int part) => byPart == (part, false) || Active(inClaim[part]) || Parts().Any(other => IsPartWithin(part, other) && IsOut(other));
            bool IsIn(int part) => byPart == (part, true) || Active(outClaim[part]) || Parts().Any(other => IsPartWithin(other, part) && IsIn(other));

            // One hediff carried and lacked alike; one part entered and left out alike.
            if (has.Keys.Concat(notHas.Keys).Any(d => Carries(d) && Lacks(d)) || Parts().Any(part => IsIn(part) && IsOut(part)))
            {
                return false;
            }

            // Every hediff an animal left here carries — the one the rule names, or one a «has it not» claim above
            // leaves to it — lies in some part: one it can lie in must be open to it.
            bool HasPartToLieIn(string hediff) => Parts().Where(part => CanLieIn(hediff, part)).Any(part => !IsOut(part));

            string[] own = byHediff is { Has: true } named ? [named.Hediff] : [];
            var leftByClaims = notHas.Where(pair => Active(pair.Value)).Select(pair => pair.Key);

            return own.Concat(leftByClaims).All(HasPartToLieIn);
        }

        foreach (var (index, rule) in GetOrderedRules())
        {
            (string Hediff, bool Has)? byHediff = null;
            (int Part, bool In)? byPart = null;

            if (FlagOf(rule) is { } flag)
            {
                byHediff = (flag.Hediff, flag.Has);
            }
            else if (AnyOf(rule) is { } any)
            {
                byPart = (any.Part, any.In);
            }
            else
            {
                continue;
            }

            // Redundant: no animal is left for the rule — the claims above take everyone it would.
            if (!IsAnimalLeft(null, byHediff, byPart))
            {
                MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => !IsAnimalLeft(active, byHediff, byPart)), GetAllClaimers());
                continue;
            }

            if (byHediff is { } byOne)
            {
                (byOne.Has ? has : notHas)[byOne.Hediff] = index;
            }
            else if (byPart is { } byAny)
            {
                (byAny.In ? inClaim : outClaim)[byAny.Part] = index;
            }

            // Exhausting: with the rule's claim no animal is left to the rules below. The claims are one rule's each —
            // a claimed state is never claimed again —, so the claimers are the sets the message tells of.
            if (!IsAnimalLeft(null))
            {
                MarkExhausts(addProblem, index, GetAllClaimers());
            }
        }
    }
}
