using System.Collections.Generic;

namespace ASM;

/// <summary>The preset model of the kind's priority settings: the sex×age rule buckets (top = keep, bottom = cull) —
/// the four of a kind with sexes and the two of a kind without; a kind's preset carries its own alone filled.</summary>
public class PrioritySettingsPreset
{
    public List<BasePriorityRulePreset> PriorityRulesAdultMale { get; set; } = [];
    public List<BasePriorityRulePreset> PriorityRulesYoungMale { get; set; } = [];
    public List<BasePriorityRulePreset> PriorityRulesAdultFemale { get; set; } = [];
    public List<BasePriorityRulePreset> PriorityRulesYoungFemale { get; set; } = [];
    public List<BasePriorityRulePreset> PriorityRulesAdultSexless { get; set; } = [];
    public List<BasePriorityRulePreset> PriorityRulesYoungSexless { get; set; } = [];

    public List<BasePriorityRulePreset> GetBucket(RuleBucket bucket) => bucket switch
    {
        RuleBucket.AdultMale => PriorityRulesAdultMale,
        RuleBucket.YoungMale => PriorityRulesYoungMale,
        RuleBucket.AdultFemale => PriorityRulesAdultFemale,
        RuleBucket.YoungFemale => PriorityRulesYoungFemale,
        RuleBucket.AdultSexless => PriorityRulesAdultSexless,
        _ => PriorityRulesYoungSexless
    };

    public List<BasePriorityRulePreset> GetBucket((bool Male, bool Adult) bucket) => GetBucket(RuleBuckets.Of(bucket.Male, bucket.Adult));

    public void SetBucket(RuleBucket bucket, List<BasePriorityRulePreset> presets)
    {
        switch (bucket)
        {
            case RuleBucket.AdultMale:
                PriorityRulesAdultMale = presets;
                break;
            case RuleBucket.YoungMale:
                PriorityRulesYoungMale = presets;
                break;
            case RuleBucket.AdultFemale:
                PriorityRulesAdultFemale = presets;
                break;
            case RuleBucket.YoungFemale:
                PriorityRulesYoungFemale = presets;
                break;
            case RuleBucket.AdultSexless:
                PriorityRulesAdultSexless = presets;
                break;
            default:
                PriorityRulesYoungSexless = presets;
                break;
        }
    }

    public void SetBucket((bool Male, bool Adult) bucket, List<BasePriorityRulePreset> presets) => SetBucket(RuleBuckets.Of(bucket.Male, bucket.Adult), presets);
}
