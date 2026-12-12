using System.Collections.Generic;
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

    // True from reading a save written before a kind without sexes had directions of its own until they are brought to
    // the kind (FitBuckets): such a save has no node of either of its two directions.
    private bool loadedBeforeOwnBuckets;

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
        // The two of a kind without a sex are written even at the default: a save without their nodes is one written
        // before such a kind had directions of its own (FitBuckets).
        Scribe_Values.Look(ref sexlessPref, SexlessPrefKey, SlaughterPreference.OldestFirst, forceSave: true);
        Scribe_Values.Look(ref sexlessYoungPref, SexlessYoungPrefKey, SlaughterPreference.OldestFirst, forceSave: true);

        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            // Neither node: a save of main. One of the two may be missing from a save of the build between main and this
            // one, which wrote a direction only when it was not the default — such a save is left alone.
            loadedBeforeOwnBuckets = Scribe.loader.curXmlParent?[SexlessPrefKey] is null && Scribe.loader.curXmlParent?[SexlessYoungPrefKey] is null;
        }
    }

    /// <summary>
    /// Brings the directions to the kind's buckets once the save is read. A save written before a kind without sexes
    /// had directions of its own kept the kind on the females' directions: for such a kind they become its own, and the
    /// females' return to the default — a bucket that is not the kind's keeps it. The map's directions — no kind given
    /// — are copied, the females' staying what they are for the kinds with sexes that follow them. A direction that
    /// changed place is named in the log.
    /// </summary>
    public void FitBuckets(ThingDef? kind)
    {
        if (!loadedBeforeOwnBuckets || (kind != null && !KindSex.IsSexless(kind)))
        {
            return;
        }

        var moved = new List<string>();

        foreach (var (own, females) in RuleBuckets.SexlessWithFemales)
        {
            if (Direction(females) != SlaughterPreference.OldestFirst)
            {
                moved.Add((RuleBuckets.Adult(own) ? ASMKeys.Adults : ASMKeys.Young).Translate());
            }

            Direction(own) = Direction(females);

            if (kind != null)
            {
                Direction(females) = SlaughterPreference.OldestFirst;
            }
        }

        if (moved.Count > 0)
        {
            var groups = string.Join(" and ", moved);
            Log.Message(kind == null
                ? $"[ASM] The map's age direction of the {groups} without a sex taken from the females' — the save was written before the kinds without sexes had directions of their own."
                : $"[ASM] {kind.LabelCap}: the age direction of the {groups} taken from the females' — the save was written before a kind without sexes had directions of its own.");
        }

        loadedBeforeOwnBuckets = false;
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
