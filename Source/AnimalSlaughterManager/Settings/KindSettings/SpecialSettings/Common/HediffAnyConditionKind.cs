namespace ASM;

/// <summary>
/// The kinds of the condition by any hediff of a kind. An injury is two conditions of its own: one counts the
/// wounds that still heal, the other the lasting injuries — a scar or a body part that is gone. Beyond the injury
/// and the implant there are the categories by the hediff's definition: an infection, a body part that is gone,
/// an addiction.
/// </summary>
public enum HediffAnyConditionKind
{
    Injury,
    LastingInjury,
    Implant,
    Infection,
    MissingPart,
    Addiction
}
