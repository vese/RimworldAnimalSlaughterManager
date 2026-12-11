using System.Collections.Generic;
using System.Diagnostics;
using Verse;

namespace ASM;

/// <summary>
/// The applicability marks of the rule lists: whether ATS gives a trait to animals of the kind, and whether a general
/// rule names at least one such trait. The lists ask on every redraw of a row, and an answer walks ATS's settings, so
/// the answers are kept for a second and asked again after it — a change in ATS's settings shows within a second.
/// </summary>
public static class TraitApplicabilityMarks
{
    private const double LifetimeSeconds = 1.0;

    private static readonly Dictionary<(HediffDef Trait, ThingDef Kind), bool> traitAnswers = new();
    private static readonly Dictionary<(object Owner, TraitType Type, TraitInheritability Inheritability, ThingDef Kind), bool> ruleAnswers = new();
    private static double clearedAt;

    /// <summary>Whether ATS gives the trait to animals of the kind; true when either is missing.</summary>
    public static bool AppliesToKind(HediffDef? trait, ThingDef? kind)
    {
        if (trait == null || kind == null)
        {
            return true;
        }

        Expire();

        if (!traitAnswers.TryGetValue((trait, kind), out bool applicable))
        {
            applicable = AtsApi.IsTraitApplicableToKind(trait, kind);
            traitAnswers[(trait, kind)] = applicable;
        }

        return applicable;
    }

    /// <summary>Whether the rule names at least one trait ATS gives to animals of the kind; true without a kind.</summary>
    public static bool NamesApplicableTrait(TraitGeneralPriorityRule rule, ThingDef? kind) =>
        NamesApplicableTrait(rule, rule.type, rule.inheritability, kind);

    /// <summary>Whether the condition of the special lists names at least one trait ATS gives to animals of the kind; true without a kind.</summary>
    public static bool NamesApplicableTrait(TraitGeneralCondition condition, ThingDef? kind) =>
        NamesApplicableTrait(condition, condition.type, condition.inheritability, kind);

    private static bool NamesApplicableTrait(object owner, TraitType type, TraitInheritability inheritability, ThingDef? kind)
    {
        if (kind == null)
        {
            return true;
        }

        Expire();

        // The variant is a part of the key: a click on the row changes it on the same rule, and the answer follows at once.
        if (!ruleAnswers.TryGetValue((owner, type, inheritability, kind), out bool names))
        {
            names = TraitGeneral.NamesApplicableTrait(type, inheritability, kind);
            ruleAnswers[(owner, type, inheritability, kind)] = names;
        }

        return names;
    }

    // The clock is read on every ask, so an answer lives at most a second: the rows still on screen ask again then,
    // and the answers of the rest leave with the clearing.
    private static void Expire()
    {
        double now = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

        if (now - clearedAt >= LifetimeSeconds)
        {
            traitAnswers.Clear();
            ruleAnswers.Clear();
            clearedAt = now;
        }
    }
}
