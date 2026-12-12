using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The per-kind slice of a preset: the preference and priority models and both special-rules lists. Built and read by
/// KindSettings.ToPreset/FromPreset.
/// </summary>
public class KindPreset : BasePreset
{
    /// <summary>The kind's defName.</summary>
    public string AnimalDefName { get; set; } = null!;

    /// <summary>
    /// True of a slice read from a version-1 file, every one of which was written before a kind without sexes had
    /// buckets of its own: what it has for such a kind is in the females' lists and directions, as it was when it was
    /// written. Set by the version-1 converters.
    /// </summary>
    public bool WrittenBeforeSexlessBuckets { get; set; }

    public PreferenceSettingsPreset Preferences { get; set; } = new();
    public PrioritySettingsPreset Priorities { get; set; } = new();

    public List<BaseSpecialRulePreset> ProtectRules { get; set; } = [];

    public List<BaseSpecialRulePreset> ForceCullRules { get; set; } = [];

    /// <summary>
    /// The slice as the kind takes it. A file written before a kind without sexes had buckets of its own has for the
    /// kind what it kept in the females' lists and directions: those stand for its own. Every other slice, and every
    /// kind with sexes, is returned as it is.
    /// </summary>
    public KindPreset ForKind(ThingDef kind)
    {
        if (!WrittenBeforeSexlessBuckets || !KindSex.IsSexless(kind))
        {
            return this;
        }

        var preferences = new PreferenceSettingsPreset();
        var priorities = new PrioritySettingsPreset();

        foreach (var (own, females) in RuleBuckets.SexlessWithFemales)
        {
            preferences.SetBucket(own, Preferences.GetBucket(females));
            priorities.SetBucket(own, Priorities.GetBucket(females));
        }

        return new KindPreset
        {
            AnimalDefName = AnimalDefName,
            Preferences = preferences,
            Priorities = priorities,
            ProtectRules = ProtectRules,
            ForceCullRules = ForceCullRules
        };
    }
}
