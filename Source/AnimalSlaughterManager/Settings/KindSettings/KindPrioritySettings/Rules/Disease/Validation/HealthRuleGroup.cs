using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>Health axis: per-disease «sick with it / not sick with it» flags plus the aggregate
/// «healthy» and «sick with any of them» axes. Disease combinations are not enumerated — a
/// specific-disease rule only depends on its own def, so coverage factorizes per axis.</summary>
public sealed class HealthRuleGroup : RuleGroup<HealthRuleGroup>
{
    private readonly HashSet<string> diseases = new();

    protected override void AcceptData(BasePriorityRule rule)
    {
        if (rule is DiseasePriorityRule { disease: not null } d)
        {
            diseases.Add(d.disease.defName);
        }
    }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        var has = new Dictionary<string, int>();     // defName → index of the rule that closed «sick with it»
        var notHas = new Dictionary<string, int>(); // … «not sick with it»
        int? healthyClaimer = null;                  // «sick with none of the mentioned diseases»
        int? anyClaimer = null;                      // «sick with at least one of them»

        // With `active` set, only the claims of the rules in it count.
        bool IsHealthyCovered(ICollection<int>? active = null) =>
            HasActiveClaim(healthyClaimer, active) || notHas.Values.Any(i => HasActiveClaim(i, active));

        bool IsSickCovered(ICollection<int>? active = null) => HasActiveClaim(anyClaimer, active)
            || has.Keys.Any(d => HasActiveClaim(has[d], active) && notHas.TryGetValue(d, out var i) && HasActiveClaim(i, active))
            || diseases.All(d => has.TryGetValue(d, out var i) && HasActiveClaim(i, active));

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

                            if (diseases.Count == 1 && healthyClaimer is int healthyIndex)
                            {
                                // The only mentioned disease: «healthy» closes the same single state.
                                MarkRedundant(addProblem, index, [healthyIndex]);
                                continue;
                            }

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
