using Verse;

namespace ASM;

/// <summary>
/// One line of the list behind the alert on rule problems (Alert_PriorityRuleProblems): a kind with problems in its
/// priority rule lists on one map — the map, the map's settings (the window of the kind's settings takes them), the
/// kind and the number of its problems.
/// </summary>
public struct MapKindProblems
{
    public Map Map;
    public SlaughterSettings Settings;
    public ThingDef Kind;
    public int Count;
}
