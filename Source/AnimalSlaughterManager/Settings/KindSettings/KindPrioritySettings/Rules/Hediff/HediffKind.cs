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
