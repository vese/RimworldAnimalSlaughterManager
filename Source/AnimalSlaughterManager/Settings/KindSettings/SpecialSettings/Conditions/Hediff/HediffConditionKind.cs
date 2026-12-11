using System;
using Verse;

namespace ASM;

/// <summary>
/// The kinds of hediffs the hediff conditions of the special lists go by — the same kinds the rules of the
/// priority lists name, each family reading them by its own code. A disease is among them for the kind alone: it
/// has conditions of its own and no submenu here.
/// </summary>
public enum HediffConditionKind
{
    Disease,
    Injury,
    Implant,
    Effect
}

/// <summary>
/// The kinds of the condition by any hediff of a kind. An injury is two conditions of its own: one counts the
/// wounds that still heal, the other the lasting injuries — a scar or a body part that is gone.
/// </summary>
public enum HediffAnyConditionKind
{
    Injury,
    LastingInjury,
    Implant
}

public static class HediffConditionKinds
{
    /// <summary>
    /// The kind of a hediff by its definition's own marks: what makes a sick thought is a disease — whatever its
    /// class and flags say; an injury — or a body part that is gone — is an injury; what counts as an added part
    /// or an implant is one; everything else is an effect — a state, a drug, a psychic thing.
    /// </summary>
    public static HediffConditionKind GetKind(HediffDef hediff)
    {
        if (hediff.makesSickThought)
        {
            return HediffConditionKind.Disease;
        }

        var hediffClass = hediff.hediffClass;

        if (hediffClass != null && (typeof(Hediff_Injury).IsAssignableFrom(hediffClass) || typeof(Hediff_MissingPart).IsAssignableFrom(hediffClass)))
        {
            return HediffConditionKind.Injury;
        }

        return hediff.countsAsAddedPartOrImplant ? HediffConditionKind.Implant : HediffConditionKind.Effect;
    }
}
