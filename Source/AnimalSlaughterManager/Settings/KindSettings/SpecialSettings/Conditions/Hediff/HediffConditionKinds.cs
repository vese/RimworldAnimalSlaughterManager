using System;
using Verse;

namespace ASM;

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
