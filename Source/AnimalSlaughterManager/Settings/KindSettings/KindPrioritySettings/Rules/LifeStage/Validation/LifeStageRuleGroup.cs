using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>The life-stage axis: an animal of the kind is in exactly one stage, so «stage» and «not stage»
/// of one def match every animal between them and a rule whose every animal the rules above took is
/// redundant. The stages the rules of one list name are of one age group — the bucket's list keeps the
/// stages of its group alone (the rule's IsSuitableFor) — and an animal of the list is in a stage of the
/// same group, so the closure walks the kind's stages of the group the rules name; without a kind the set
/// of stages is open: the ones the rules name and one open stage — an animal in a stage none of them
/// names.</summary>
public sealed class LifeStageRuleGroup : RuleGroup<LifeStageRuleGroup>, IKindRuleGroup
{
    public ThingDef? Kind { get; set; }

    // Nothing to take: the closure keeps its books by the claims of the rules it walks.
    protected override void AcceptData(BasePriorityRule rule)
    {
    }

    public override void ValidateClosure(Action<int, string> addProblem)
    {
        var stages = GetUniverse();

        // The rules that claimed each stage — every claim, not the first alone (AGENTS.md, «Грабли»): the
        // redundancy message picks the needed ones out of all of them.
        var claimedBy = new Dictionary<LifeStageDef, List<int>>();

        foreach (var (index, rule) in GetOrderedRules())
        {
            if (rule is not LifeStagePriorityRule { stage: not null } specific)
            {
                continue;
            }

            // The animals the rule takes, as the stages of the universe they are: its own stage for «has»;
            // every stage but its own for «not». A stage the universe has none of — a stage the kind's
            // animals are never in — takes no animal: no mark to give but the rule's own, the closure has
            // nothing to name.
            var mine = specific.has
                ? stages.Contains(specific.stage) ? [specific.stage] : []
                : stages.Where(stage => stage != specific.stage).ToArray();

            if (mine.Length == 0)
            {
                continue;
            }

            if (mine.All(claimedBy.ContainsKey))
            {
                var claimers = mine.SelectMany(stage => claimedBy[stage]).Distinct();
                var taken = GetClaimed();

                MarkRedundant(addProblem, index, GetNeededClaimers(claimers, active => mine.All(stage => claimedBy.TryGetValue(stage, out var takers) && takers.Any(active.Contains))), taken);
                continue;
            }

            foreach (var stage in mine)
            {
                if (!claimedBy.TryGetValue(stage, out var takers))
                {
                    takers = [];
                    claimedBy[stage] = takers;
                }

                takers.Add(index);
            }

            if (stages.All(claimedBy.ContainsKey))
            {
                MarkExhausts(addProblem, index, GetClaimed());
            }
        }

        return;

        IEnumerable<int> GetClaimed() => claimedBy.SelectMany(pair => pair.Value).Distinct();
    }

    // The stages an animal of the list is ever in. With a kind: the kind's stages of the age group the
    // rules name — one flag among them, as the list keeps; of both groups among the rules, or none of the
    // group in the kind's list — every stage of the kind. Without a kind, or a kind without a list of
    // stages: the stages the rules name and one open stage, an instance of its own no def equals.
    private List<LifeStageDef> GetUniverse()
    {
        var ages = Kind?.race?.lifeStageAges;
        var rules = GetOrderedRules().Select(entry => entry.rule).OfType<LifeStagePriorityRule>().Where(rule => rule.stage != null).ToArray();

        if (ages != null)
        {
            var defs = ages.Where(age => age.def != null).Select(age => age.def!).Distinct();
            var adult = rules.Length > 0 && rules.Select(rule => rule.stage!.reproductive).Distinct().Count() == 1 ? rules[0].stage!.reproductive : (bool?)null;
            var stages = (adult.HasValue ? defs.Where(def => def.reproductive == adult.GetValueOrDefault()) : defs).ToList();

            if (stages.Count > 0)
            {
                return stages;
            }
        }

        var named = rules.Select(rule => rule.stage!).Distinct().ToList();
        named.Add(new LifeStageDef());

        return named;
    }
}
