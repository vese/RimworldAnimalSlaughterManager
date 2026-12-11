using Verse;

namespace ASM;

/// <summary>
/// The groups the hediff conditions of the special lists go by. A disease is not among them: it has conditions
/// of its own.
/// </summary>
public enum HediffGroup
{
    Injury,
    Implant,
    Effect
}

public static class HediffGroupExtensions
{
    /// <summary>
    /// The group of a hediff that is not a disease, by its definition's own marks: an injury — or a body part
    /// that is gone — is an injury; what counts as an added part or an implant is an implant; everything else
    /// is an effect — a state, a drug, a psychic thing.
    /// </summary>
    public static HediffGroup GetGroup(this HediffDef hediff)
    {
        var hediffClass = hediff.hediffClass;

        if (hediffClass != null && (typeof(Hediff_Injury).IsAssignableFrom(hediffClass) || typeof(Hediff_MissingPart).IsAssignableFrom(hediffClass)))
        {
            return HediffGroup.Injury;
        }

        return hediff.countsAsAddedPartOrImplant ? HediffGroup.Implant : HediffGroup.Effect;
    }
}
