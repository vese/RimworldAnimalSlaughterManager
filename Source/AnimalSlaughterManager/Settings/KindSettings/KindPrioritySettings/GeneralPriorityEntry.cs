using Verse;

namespace ASM;

/// <summary>
/// A row of the kind's general priority list: the rule itself — the very object of its bucket's list, not a copy —
/// and the bucket whose list it stands in. The same rule in two buckets is two rows.
/// </summary>
public class GeneralPriorityEntry : IExposable
{
    public RuleBucket bucket;
    public BasePriorityRule rule = null!;

    public void ExposeData()
    {
        Scribe_Values.Look(ref bucket, "bucket");
        Scribe_Deep.Look(ref rule, "rule");
    }
}
