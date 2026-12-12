using System.Linq;
using Verse;

namespace ASM;

/// <summary>Age-direction preferences for the sex×age buckets — the four of a kind with sexes and the two of a kind
/// without; descendants provide the save keys.</summary>
public abstract class BasePreferenceSettings : IPresettable<PreferenceSettingsPreset>
{
    public BasePreferenceSettings() { }

    public BasePreferenceSettings(BasePreferenceSettings source)
    {
        malePref = source.malePref;
        femalePref = source.femalePref;
        maleYoungPref = source.maleYoungPref;
        femaleYoungPref = source.femaleYoungPref;
        sexlessPref = source.sexlessPref;
        sexlessYoungPref = source.sexlessYoungPref;
    }

    public SlaughterPreference malePref = SlaughterPreference.OldestFirst;
    public SlaughterPreference maleYoungPref = SlaughterPreference.OldestFirst;
    public SlaughterPreference femalePref = SlaughterPreference.OldestFirst;
    public SlaughterPreference femaleYoungPref = SlaughterPreference.OldestFirst;
    // The two buckets of a kind without sexes; a kind with sexes leaves them at the default.
    public SlaughterPreference sexlessPref = SlaughterPreference.OldestFirst;
    public SlaughterPreference sexlessYoungPref = SlaughterPreference.OldestFirst;

    protected abstract string MalePrefKey { get; }
    protected abstract string FemalePrefKey { get; }
    protected abstract string MaleYoungPrefKey { get; }
    protected abstract string FemaleYoungPrefKey { get; }
    protected abstract string SexlessPrefKey { get; }
    protected abstract string SexlessYoungPrefKey { get; }

    public bool Customized =>
        malePref is SlaughterPreference.YoungestFirst ||
        femalePref is SlaughterPreference.YoungestFirst ||
        maleYoungPref is SlaughterPreference.YoungestFirst ||
        femaleYoungPref is SlaughterPreference.YoungestFirst ||
        sexlessPref is SlaughterPreference.YoungestFirst ||
        sexlessYoungPref is SlaughterPreference.YoungestFirst;

    public void Reset()
    {
        malePref = femalePref = maleYoungPref = femaleYoungPref = sexlessPref = sexlessYoungPref = SlaughterPreference.OldestFirst;
    }

    public void Reset(BasePreferenceSettings source)
    {
        malePref = source.malePref;
        femalePref = source.femalePref;
        maleYoungPref = source.maleYoungPref;
        femaleYoungPref = source.femaleYoungPref;
        sexlessPref = source.sexlessPref;
        sexlessYoungPref = source.sexlessYoungPref;
    }

    public bool Matches(BasePreferenceSettings other) => Matches(other, null);

    /// <summary>Whether every bucket of the kind has the same direction here as in the other — what makes a follower of it.</summary>
    public bool Matches(BasePreferenceSettings other, ThingDef? kind) =>
        KindPrioritySettings.GetBuckets(kind).All(bucket => Get(bucket) == other.Get(bucket));

    public SlaughterPreference Get(RuleBucket bucket) => Direction(bucket);

    public SlaughterPreference Get(bool male, bool adult) => Get(RuleBuckets.Of(male, adult));

    public void Set(RuleBucket bucket, SlaughterPreference p)
    {
        if (Get(bucket) == p)
        {
            return;
        }

        Direction(bucket) = p;

        SettingsChangeTracker.Raise();
    }

    public void Set(bool male, bool adult, SlaughterPreference p) => Set(RuleBuckets.Of(male, adult), p);

    public void ExposeData()
    {
        Scribe_Values.Look(ref malePref, MalePrefKey, SlaughterPreference.OldestFirst);
        Scribe_Values.Look(ref femalePref, FemalePrefKey, SlaughterPreference.OldestFirst);
        Scribe_Values.Look(ref maleYoungPref, MaleYoungPrefKey, SlaughterPreference.OldestFirst);
        Scribe_Values.Look(ref femaleYoungPref, FemaleYoungPrefKey, SlaughterPreference.OldestFirst);
        Scribe_Values.Look(ref sexlessPref, SexlessPrefKey, SlaughterPreference.OldestFirst);
        Scribe_Values.Look(ref sexlessYoungPref, SexlessYoungPrefKey, SlaughterPreference.OldestFirst);
    }

    public PreferenceSettingsPreset ToPreset() => ToPreset(null);

    /// <summary>The kind's buckets in the preset; with no kind given — every bucket.</summary>
    public PreferenceSettingsPreset ToPreset(ThingDef? kind)
    {
        var preset = new PreferenceSettingsPreset();

        foreach (var bucket in KindPrioritySettings.GetBuckets(kind))
        {
            preset.SetBucket(bucket, Get(bucket));
        }

        return preset;
    }

    public void FromPreset(PreferenceSettingsPreset preset) => FromPreset(preset, null);

    /// <summary>The kind's buckets from the preset; its other buckets are left alone.</summary>
    public void FromPreset(PreferenceSettingsPreset preset, ThingDef? kind)
    {
        foreach (var bucket in KindPrioritySettings.GetBuckets(kind))
        {
            Direction(bucket) = preset.GetBucket(bucket);
        }
    }

    // The direction of one bucket.
    private ref SlaughterPreference Direction(RuleBucket bucket)
    {
        switch (bucket)
        {
            case RuleBucket.AdultMale:
                return ref malePref;
            case RuleBucket.YoungMale:
                return ref maleYoungPref;
            case RuleBucket.AdultFemale:
                return ref femalePref;
            case RuleBucket.YoungFemale:
                return ref femaleYoungPref;
            case RuleBucket.AdultSexless:
                return ref sexlessPref;
            default:
                return ref sexlessYoungPref;
        }
    }
}
