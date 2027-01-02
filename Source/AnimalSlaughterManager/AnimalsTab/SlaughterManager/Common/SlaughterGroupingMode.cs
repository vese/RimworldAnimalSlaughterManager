namespace ASM;

/// <summary>
/// How the slaughter manager window groups animal kinds (<c>Specs/slaughter-manager-window.md</c>, spec 10):
/// flat list (default), by mod, by type category, or by gatherable body resource.
/// </summary>
public enum SlaughterGroupingMode
{
    /// <summary>No grouping: all kinds in one list, ordered as before.</summary>
    None = 0,

    /// <summary>Grouped by the kind's mod in load order (<c>LoadedModManager.RunningModsListForReading</c>).</summary>
    ByMod = 1,

    /// <summary>Grouped by kind category in priority order (dragons, insects, birds, gatherable, trainable, other).</summary>
    ByType = 2,

    /// <summary>Grouped by gatherable body resource in priority order (milk, wool, eggs, other body resources, other).</summary>
    ByResource = 3,
}
