namespace ASM;

/// <summary>
/// Preset breadth: all animals &gt; single kind &gt; a single rule list. The two list scopes are disjoint flavors that
/// never apply to each other. The value order mirrors the breadth, so scope comparisons gate what a context may apply
/// or delete.
/// </summary>
public enum PresetScope
{
    All,
    Kind,
    PriorityList,
    SpecialList
}
