namespace ASM;

/// <summary>A row of the kind's general priority list in a preset: the bucket and the rule's preset model.</summary>
public class GeneralPriorityEntryPreset
{
    public RuleBucket Bucket { get; set; }

    public BasePriorityRulePreset Rule { get; set; } = null!;
}
