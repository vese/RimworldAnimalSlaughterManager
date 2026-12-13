namespace ASM;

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
