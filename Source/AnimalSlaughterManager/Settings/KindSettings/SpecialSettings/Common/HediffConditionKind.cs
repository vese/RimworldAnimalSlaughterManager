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
