using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>Trait axis: per-trait «carries it / doesn't carry it» flags plus the aggregate «carries a trait of
/// a class» axes. The class is the trait's polarity × inheritability, four in all; the filters of a general rule
/// (any / positive / negative × any / inheritable / non-inheritable) name a set of classes. Trait combinations
/// are not enumerated — a specific-trait rule only depends on its own def.</summary>
public sealed class AnimalTraitSet : RuleGroup<AnimalTraitSet>
{
    // A trait's class is two bits: bit 0 — negative, bit 1 — non-inheritable.
    private const int AnyClass = 0b1111;

    // The classes of the traits no rule names: ATS may define a trait of every class, whatever it defines now.
    private static readonly int[] UnnamedClasses = [.. Enumerable.Range(0, AnyClass + 1)];

    private readonly Dictionary<string, int> traits = new(); // defName → class (polarity × inheritability)

    protected override void AcceptData(BasePriorityRule rule)
    {
        // The general rules look at ATS's traits only: a rule about any other def is no state of this group.
        if (rule is TraitPriorityRule { trait: not null } t && AtsApi.IsAnimalTraitDef(t.trait))
        {
            traits[t.trait.defName] = (t.trait.isBad ? 1 : 0) | (AtsApi.IsInheritable(t.trait) ? 0 : 2);
        }
    }

    // The classes a general rule looks at: «any» on a filter takes in both values of it.
    private static int GetClasses(TraitType type, TraitInheritability inheritability)
    {
        int polarity = type == TraitType.Both ? AnyClass : type == TraitType.Negative ? 0b1010 : 0b0101;
        int inheritance = inheritability == TraitInheritability.Both ? AnyClass : inheritability == TraitInheritability.NonInheritable ? 0b1100 : 0b0011;

        return polarity & inheritance;
    }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        var has = new Dictionary<string, int>();     // defName → index of the rule that closed «carries it»
        var notHas = new Dictionary<string, int>();  // … «doesn't carry it»
        var axes = new Dictionary<(int classes, bool has), int>(); // … «carries / carries no trait of the classes»

        // With `active` set, only the claims of the rules in it count.
        bool IsCovered(int carried, ICollection<int>? active) =>
            axes.Any(axis => HasActiveClaim(axis.Value, active) && ((carried & axis.Key.classes) != 0) == axis.Key.has);

        // The flags whose closing rule is in `active` — all of them when it is null.
        HashSet<string> GetActiveKeys(Dictionary<string, int> flags, ICollection<int>? active) =>
            active is null ? [.. flags.Keys] : [.. flags.Where(entry => active.Contains(entry.Value)).Select(entry => entry.Key)];

        // An uncovered state exists in the box «carries every trait of `forced` and none of `banned`. The named
        // traits it carries are any set with all of `forced` and none of `banned` inside, and the unnamed ones are
        // any of the four classes: 16 × 16 class sets, not 2^n trait sets. `carried` is the set of their classes.
        bool HasUncoveredState(string? required, string? forbidden, Func<int, bool>? inMatch, ICollection<int>? active = null)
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

            int must = 0, may = 0;

            foreach (var (def, traitClass) in traits)
            {
                if (forced.Contains(def))
                {
                    must |= 1 << traitClass;
                }
                else if (!banned.Contains(def))
                {
                    may |= 1 << traitClass;
                }
            }

            // `extra`: the classes of the optional traits it carries on top of `must`.
            for (int extra = may; ; extra = (extra - 1) & may)
            {
                foreach (var unnamed in UnnamedClasses)
                {
                    int carried = must | extra | unnamed;

                    if ((inMatch == null || inMatch(carried)) && !IsCovered(carried, active))
                    {
                        return true;
                    }
                }

                if (extra == 0)
                {
                    break;
                }
            }

            return false;
        }

        // Every claim is one rule's — a claimed state is never claimed again —, so the claimers are the sets a message tells of.
        IEnumerable<int> GetAllClaimers() => has.Values.Concat(notHas.Values).Concat(axes.Values);

        foreach (var (index, rule) in GetOrderedRules())
        {
            switch (rule)
            {
                case TraitGeneralPriorityRule general:
                    {
                        var axis = (classes: GetClasses(general.type, general.inheritability), general.has);

                        if (axes.TryGetValue(axis, out var axisCloser))
                        {
                            MarkRedundant(addProblem, index, [axisCloser], GetAllClaimers());
                            continue;
                        }

                        bool InMatch(int carried) => ((carried & axis.classes) != 0) == general.has;

                        if (!HasUncoveredState(null, null, InMatch))
                        {
                            MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => !HasUncoveredState(null, null, InMatch, active)), GetAllClaimers());
                            continue;
                        }

                        axes[axis] = index;

                        if (!HasUncoveredState(null, null, null))
                        {
                            MarkExhausts(addProblem, index, GetAllClaimers());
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
                            MarkRedundant(addProblem, index, [flagCloser], GetAllClaimers());
                            continue;
                        }

                        var required = specific.has ? def : null;
                        var forbidden = specific.has ? null : def;

                        if (!HasUncoveredState(required, forbidden, null))
                        {
                            MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => !HasUncoveredState(required, forbidden, null, active)), GetAllClaimers());
                            continue;
                        }

                        flags[def] = index;

                        if (!HasUncoveredState(null, null, null))
                        {
                            MarkExhausts(addProblem, index, GetAllClaimers());
                        }

                        break;
                    }
            }
        }
    }
}
