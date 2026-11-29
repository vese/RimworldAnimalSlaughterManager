namespace ASM;

/// <summary>How pregnant/egg-carrying females are treated by the slaughter limits.</summary>
public enum PregnantSlaughterMode
{
    /// <summary>Never slaughtered, and not counted toward the limits.</summary>
    Never,
    /// <summary>Counted toward the limits, but a pregnant female selected for slaughter is
    /// deferred (kept alive) until she gives birth, and does not take a kept slot.</summary>
    Defer,
    /// <summary>Slaughtered normally and counted toward the limits.</summary>
    Always
}
