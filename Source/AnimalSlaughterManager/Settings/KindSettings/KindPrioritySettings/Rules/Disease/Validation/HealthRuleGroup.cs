using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>Health axis: per-disease «sick with it / not sick with it» flags plus the aggregate
/// «healthy» and «sick with any of them» axes. Disease combinations are not enumerated — a
/// specific-disease rule only depends on its own def, so coverage factorizes per axis. An animal may be sick
/// with a disease that no rule names: «sick with any» is closed by a claim of its own or by one disease's two
/// claims.</summary>
public sealed class HealthRuleGroup : RuleGroup<HealthRuleGroup>
{
    // Nothing to take: the closure keeps its books by the flags of the rules it walks.
    protected override void AcceptData(BasePriorityRule rule)
    {
    }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        var has = new Dictionary<string, int>();     // defName → index of the rule that closed «sick with it»
        var notHas = new Dictionary<string, int>(); // … «not sick with it»
        int? healthyClaimer = null;                  // «sick with none»
        int? anyClaimer = null;                      // «sick with at least one»

        // With `active` set, only the claims of the rules in it count.
        bool IsHealthyCovered(ICollection<int>? active = null) =>
            HasActiveClaim(healthyClaimer, active) || notHas.Values.Any(i => HasActiveClaim(i, active));

        // Every animal either carries a disease or does not: its two claims close «sick with any» as a pair does.
        // The disease that makes an animal sick may be one no rule names: closed «has» claims of all the named
        // diseases do not close it.
        bool IsSickCovered(ICollection<int>? active = null) => HasActiveClaim(anyClaimer, active)
            || has.Keys.Any(d => HasActiveClaim(has[d], active) && notHas.TryGetValue(d, out var i) && HasActiveClaim(i, active));

        bool IsSpaceCovered(ICollection<int>? active = null) => IsHealthyCovered(active) && IsSickCovered(active);

        IEnumerable<int> GetAllClaimers() =>
            has.Values
                .Concat(notHas.Values)
                .Concat(healthyClaimer.HasValue ? new[] { healthyClaimer.Value } : [])
                .Concat(anyClaimer.HasValue ? new[] { anyClaimer.Value } : []);

        foreach (var (index, rule) in GetOrderedRules())
        {
            switch (rule)
            {
                case DiseasePriorityRule { disease: not null } specific:
                    {
                        var def = specific.disease.defName;

                        if (specific.has)
                        {
                            if (has.TryGetValue(def, out var flagCloser))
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

                            has[def] = index;
                        }
                        else
                        {
                            if (notHas.TryGetValue(def, out var flagCloser))
                            {
                                MarkRedundant(addProblem, index, [flagCloser]);
                                continue;
                            }

                            // «Healthy» above leaves this rule its animal: one sick with a disease no rule names.

                            if (IsSpaceCovered())
                            {
                                MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => IsSpaceCovered(active)));
                                continue;
                            }

                            notHas[def] = index;
                        }

                        if (IsSpaceCovered())
                        {
                            MarkExhausts(addProblem, index);
                        }

                        break;
                    }

                case DiseaseAnyPriorityRule any:
                    {
                        if (any.has)
                        {
                            if (anyClaimer is int claimer)
                            {
                                MarkRedundant(addProblem, index, [claimer]);
                                continue;
                            }

                            if (IsSickCovered())
                            {
                                MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => IsSickCovered(active)));
                                continue;
                            }

                            anyClaimer = index;
                        }
                        else
                        {
                            if (healthyClaimer is int claimer)
                            {
                                MarkRedundant(addProblem, index, [claimer]);
                                continue;
                            }

                            if (IsHealthyCovered())
                            {
                                MarkRedundant(addProblem, index, GetNeededClaimers(notHas.Values, active => IsHealthyCovered(active)));
                                continue;
                            }

                            healthyClaimer = index;
                        }

                        if (IsSpaceCovered())
                        {
                            MarkExhausts(addProblem, index);
                        }

                        break;
                    }
            }
        }
    }
}
