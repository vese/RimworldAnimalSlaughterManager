using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The injury axis: the rules by one injury and the two rules by any injury — by the wounds that still heal and
/// by the lasting ones, a scar or a body part that is gone. The rules name this group by the kind of their
/// hediff. The closure itself — per-injury «has it / has it not» flags and the two states of the animal — is the
/// hediff set's.
/// </summary>
public sealed class InjuryRuleGroup : HediffSetRuleGroup<InjuryRuleGroup>
{
    // An injury is in one of two states: a wound that still heals, or a lasting one.
    private const int Healing = 0;
    private const int Lasting = 1;

    protected override int PartCount => 2;

    protected override (string Hediff, bool Has)? FlagOf(BasePriorityRule rule) =>
        rule is HediffPriorityRule { hediff: not null } specific ? (specific.hediff.defName, specific.has) : null;

    protected override (int Part, bool In)? AnyOf(BasePriorityRule rule) =>
        rule is HediffAnyPriorityRule any ? (Part: any.kind == HediffAnyKind.LastingInjury ? Lasting : Healing, In: any.has) : null;

    // What the defs say about a hediff's class does not change within a game: read once per hediff in a pass. The
    // group lives one pass, so the table is its own — a static one would be shared by every pass and, in the
    // harness, by every check.
    private readonly Dictionary<string, bool> missingPart = [];

    // Any injury can be lasting for good — a scar — or heal; a body part that is gone is lasting alone, the same
    // the rules by any injury count by (HediffAnyPriorityRule.IsLasting).
    protected override bool CanLieIn(string hediff, int part)
    {
        if (part == Lasting)
        {
            return true;
        }

        if (!missingPart.TryGetValue(hediff, out var isMissing))
        {
            var hediffClass = DefDatabase<HediffDef>.GetNamedSilentFail(hediff)?.hediffClass;
            isMissing = hediffClass != null && typeof(Hediff_MissingPart).IsAssignableFrom(hediffClass);
            missingPart[hediff] = isMissing;
        }

        return !isMissing;
    }
}
