using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The injury axis: the rules by one injury and the rules by any injury — by the wounds that still heal, by the
/// lasting ones, a scar or a body part that is gone, and by a body part that is gone alone. The rules name this
/// group by the kind of their hediff. The closure itself — per-injury «has it / has it not» flags and the three
/// states of the animal — is the hediff set's. A body part that is gone is a lasting injury: every animal in the
/// third state is in the second.
/// </summary>
public sealed class InjuryRuleGroup : HediffSetRuleGroup<InjuryRuleGroup>
{
    // An injury is in one of three states: a wound that still heals, a lasting one — a scar —, or a body part that is gone.
    private const int Healing = 0;
    private const int Lasting = 1;
    private const int Missing = 2;

    protected override int PartCount => 3;

    protected override (string Hediff, bool Has)? FlagOf(BasePriorityRule rule) =>
        rule is HediffPriorityRule { hediff: not null } specific ? (specific.hediff.defName, specific.has) : null;

    protected override (int Part, bool In)? AnyOf(BasePriorityRule rule) =>
        rule is HediffAnyPriorityRule any
            ? (Part: any.kind switch { HediffAnyKind.LastingInjury => Lasting, HediffAnyKind.MissingPart => Missing, _ => Healing }, In: any.has)
            : null;

    // A body part that is gone is a lasting injury: an animal without a part is maimed, and one that is not maimed has every part.
    protected override bool IsPartWithin(int part, int other) => part == Missing && other == Lasting;

    // What the defs say about a hediff's class does not change within a game: read once per hediff in a pass. The
    // group lives one pass, so the table is its own — a static one would be shared by every pass and, in the
    // harness, by every check.
    private readonly Dictionary<string, bool> missingPart = [];

    // Any injury can be lasting for good — a scar — or heal; a body part that is gone is its own state alone, the
    // same the rules by any injury count by (HediffAnyPriorityRule.IsLasting and its rule by a body part that is gone).
    protected override bool CanLieIn(string hediff, int part)
    {
        if (!missingPart.TryGetValue(hediff, out var isMissing))
        {
            var hediffClass = DefDatabase<HediffDef>.GetNamedSilentFail(hediff)?.hediffClass;
            isMissing = hediffClass != null && typeof(Hediff_MissingPart).IsAssignableFrom(hediffClass);
            missingPart[hediff] = isMissing;
        }

        return isMissing ? part == Missing : part != Missing;
    }
}
