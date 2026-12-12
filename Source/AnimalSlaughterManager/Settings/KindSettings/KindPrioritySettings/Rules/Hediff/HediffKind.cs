using System;
using Verse;

namespace ASM;

/// <summary>The kinds of hediffs — the groups the add menu offers hediffs by.</summary>
public enum HediffKind
{
    Disease,
    Injury,
    Implant,
    Effect
}

/// <summary>
/// The kinds of the rule by any hediff of a kind. An injury is two rules of its own: one counts the wounds that
/// still heal, the other the lasting injuries — a scar or a body part that is gone.
/// </summary>
public enum HediffAnyKind
{
    Injury,
    LastingInjury,
    Implant
}

public static class HediffKindExtensions
{
    /// <summary>
    /// The kind of a hediff by its definition's own marks: what makes a sick thought is a disease; an injury — or a
    /// body part that is gone — is an injury; what counts as an added part or an implant is one; everything else is
    /// an effect — a state, a drug, a psychic thing.
    /// </summary>
    public static HediffKind GetKind(this HediffDef hediff)
    {
        if (hediff.makesSickThought)
        {
            return HediffKind.Disease;
        }

        var hediffClass = hediff.hediffClass;

        if (hediffClass != null && (typeof(Hediff_Injury).IsAssignableFrom(hediffClass) || typeof(Hediff_MissingPart).IsAssignableFrom(hediffClass)))
        {
            return HediffKind.Injury;
        }

        return hediff.countsAsAddedPartOrImplant ? HediffKind.Implant : HediffKind.Effect;
    }
}
