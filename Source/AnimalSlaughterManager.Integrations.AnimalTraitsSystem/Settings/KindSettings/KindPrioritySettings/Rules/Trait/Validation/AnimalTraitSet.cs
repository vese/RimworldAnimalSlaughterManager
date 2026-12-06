using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>Trait axis: per-trait «carries it / doesn't carry it» flags plus the aggregate
/// «any trait / positive / negative / foreign trait» axes. Trait combinations are not
/// enumerated — a specific-trait rule only depends on its own def.</summary>
public sealed class AnimalTraitSet : RuleGroup<AnimalTraitSet>
{
    private enum StateVariant
    {
        Plain,
        ForeignPositive,
        ForeignNegative,
    }

    private static readonly StateVariant[] AllVariants = [StateVariant.Plain, StateVariant.ForeignPositive, StateVariant.ForeignNegative];

    private readonly Dictionary<string, bool> traits = new(); // defName → isBad (polarity)

    protected override void AcceptData(BasePriorityRule rule)
    {
        // The general rules look at ATS's traits only: a rule about any other def is no state of this group.
        if (rule is TraitPriorityRule { trait: not null } t && AtsApi.IsAnimalTraitDef(t.trait))
        {
            traits[t.trait.defName] = t.trait.isBad;
        }
    }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        var has = new Dictionary<string, int>();     // defName → index of the rule that closed «carries it»
        var notHas = new Dictionary<string, int>(); // … «doesn't carry it»
        int? anyTrait = null;                       // «carries at least one trait (incl. foreign)»
        int? noTrait = null;                        // «carries none of the mentioned traits»
        int? positive = null;                       // «carries a positive (or positive foreign) trait»
        int? noPositive = null;
        int? negative = null;
        int? noNegative = null;

        // With `active` set, only the claims of the rules in it count.
        bool IsCovered(StateVariant variant, bool pos, bool neg, bool sEmpty, ICollection<int>? active) =>
            (HasActiveClaim(anyTrait, active) && (!sEmpty || variant != StateVariant.Plain)) ||
            (HasActiveClaim(noTrait, active) && sEmpty && variant == StateVariant.Plain) ||
            (HasActiveClaim(positive, active) && pos) || (HasActiveClaim(noPositive, active) && !pos) ||
            (HasActiveClaim(negative, active) && neg) || (HasActiveClaim(noNegative, active) && !neg);

        // The flags whose closing rule is in `active` — all of them when it is null.
        HashSet<string> GetActiveKeys(Dictionary<string, int> flags, ICollection<int>? active) =>
            active is null ? [.. flags.Keys] : [.. flags.Where(entry => active.Contains(entry.Value)).Select(entry => entry.Key)];

        // An uncovered state exists in the box notHas.Keys ⊆ S ⊆ traits\has.Keys. Classes
        // (polarity profile × foreign variant × emptiness) are bounded by 15, not by 2^n.
        bool HasUncoveredState(string? required, string? forbidden, Func<StateVariant, bool, bool, bool, bool>? inMatch,
            ICollection<int>? active = null)
        {
            var forced = GetActiveKeys(notHas, active);

            if (required != null)
            {
                forced.Add(required);
            }

            var banned = GetActiveKeys(has, active);

            if (forbidden != null)
            {
                banned.Add(forbidden);
            }

            if (forced.Overlaps(banned))
            {
                return false;
            }

            var optional = traits.Keys.Where(d => !forced.Contains(d) && !banned.Contains(d)).ToList();
            bool posForced = forced.Any(d => !traits[d]);
            bool negForced = forced.Any(d => traits[d]);
            bool posOptional = optional.Any(d => !traits[d]);
            bool negOptional = optional.Any(d => traits[d]);
            bool nonEmptyPossible = forced.Count > 0 || optional.Count > 0;

            foreach (var variant in AllVariants)
            {
                foreach (var sEmpty in new[] { true, false })
                {
                    if (sEmpty && forced.Count > 0)
                    {
                        continue;
                    }

                    if (!sEmpty && !nonEmptyPossible)
                    {
                        continue;
                    }

                    bool posT = posForced || (!sEmpty && posOptional);
                    bool posF = !posForced;
                    bool negT = negForced || (!sEmpty && negOptional);
                    bool negF = !negForced;

                    if (variant == StateVariant.Plain)
                    {
                        foreach (var pos in new[] { true, false })
                        {
                            foreach (var neg in new[] { true, false })
                            {
                                if ((pos && !posT) || (!pos && !posF) || (neg && !negT) || (!neg && !negF))
                                {
                                    continue;
                                }

                                if (inMatch == null || inMatch(variant, pos, neg, sEmpty))
                                {
                                    if (!IsCovered(variant, pos, neg, sEmpty, active))
                                    {
                                        return true;
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        bool pos = variant == StateVariant.ForeignPositive;
                        bool neg = variant == StateVariant.ForeignNegative;

                        if (inMatch == null || inMatch(variant, pos, neg, sEmpty))
                        {
                            if (!IsCovered(variant, pos, neg, sEmpty, active))
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        IEnumerable<int> GetAllClaimers()
        {
            var claimers = has.Values.Concat(notHas.Values).ToList();

            foreach (var claimer in new[] { anyTrait, noTrait, positive, noPositive, negative, noNegative })
            {
                if (claimer is int value)
                {
                    claimers.Add(value);
                }
            }

            return claimers;
        }

        foreach (var (index, rule) in GetOrderedRules())
        {
            switch (rule)
            {
                case TraitGeneralPriorityRule general:
                    {
                        // The states here know a trait's polarity only: a rule filtered by inheritability is left to
                        // the pairwise coverage, which asks the rule itself.
                        if (general.inheritability != TraitInheritability.Both)
                        {
                            break;
                        }

                        int? GetAxisClaimer() => (general.type, general.has) switch
                        {
                            (TraitType.Both, true) => anyTrait,
                            (TraitType.Both, false) => noTrait,
                            (TraitType.Positive, true) => positive,
                            (TraitType.Positive, false) => noPositive,
                            (TraitType.Negative, true) => negative,
                            (TraitType.Negative, false) => noNegative,
                            _ => null,
                        };

                        if (GetAxisClaimer() is int claimer)
                        {
                            MarkRedundant(addProblem, index, [claimer]);
                            continue;
                        }

                        Func<StateVariant, bool, bool, bool, bool> inMatch = (general.type, general.has) switch
                        {
                            (TraitType.Both, true) => (variant, _, _, sEmpty) => !sEmpty || variant != StateVariant.Plain,
                            (TraitType.Both, false) => (variant, _, _, sEmpty) => sEmpty && variant == StateVariant.Plain,
                            (TraitType.Positive, true) => (_, pos, _, _) => pos,
                            (TraitType.Positive, false) => (_, pos, _, _) => !pos,
                            (TraitType.Negative, true) => (_, _, neg, _) => neg,
                            (TraitType.Negative, false) => (_, _, neg, _) => !neg,
                            _ => (_, _, _, _) => false,
                        };

                        if (!HasUncoveredState(null, null, inMatch))
                        {
                            MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => !HasUncoveredState(null, null, inMatch, active)));
                            continue;
                        }

                        switch ((general.type, general.has))
                        {
                            case (TraitType.Both, true): anyTrait = index; break;
                            case (TraitType.Both, false): noTrait = index; break;
                            case (TraitType.Positive, true): positive = index; break;
                            case (TraitType.Positive, false): noPositive = index; break;
                            case (TraitType.Negative, true): negative = index; break;
                            case (TraitType.Negative, false): noNegative = index; break;
                        }

                        if (!HasUncoveredState(null, null, null))
                        {
                            MarkExhausts(addProblem, index);
                        }

                        break;
                    }

                case TraitPriorityRule { trait: not null } specific:
                    {
                        // Not one of ATS's traits: no general rule sees it (see AcceptData).
                        if (!AtsApi.IsAnimalTraitDef(specific.trait))
                        {
                            break;
                        }

                        var def = specific.trait.defName;
                        var flags = specific.has ? has : notHas;

                        if (flags.TryGetValue(def, out var flagCloser))
                        {
                            MarkRedundant(addProblem, index, [flagCloser]);
                            continue;
                        }

                        var required = specific.has ? def : null;
                        var forbidden = specific.has ? null : def;

                        if (!HasUncoveredState(required, forbidden, null))
                        {
                            MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => !HasUncoveredState(required, forbidden, null, active)));
                            continue;
                        }

                        flags[def] = index;

                        if (!HasUncoveredState(null, null, null))
                        {
                            MarkExhausts(addProblem, index);
                        }

                        break;
                    }
            }
        }
    }
}
