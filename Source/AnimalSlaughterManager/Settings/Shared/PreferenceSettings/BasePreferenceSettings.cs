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
    private bool loadedBeforeSexlessBuckets;

    /// <summary>
    /// The map these settings belong to, when they are a map's: handed down by the kind's settings
    /// (KindSettings.HandDownMap) or given by the root settings for the map's own; a direction that changed place after
    /// a save is read is named in the log with it (LogHelper).
    /// </summary>
    public Map? map;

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

    /// <summary>
    /// Back to the vanilla default — every bucket "oldest first" — and reports the change when a bucket was of its own:
    /// a confirmed reset marks the slaughter lists stale itself, not at the game's next Notify_* (Specs/kind-settings.md,
    /// spec 5).
    /// </summary>
    public void Reset()
    {
        if (!Customized)
        {
            return;
        }

        malePref = femalePref = maleYoungPref = femaleYoungPref = sexlessPref = sexlessYoungPref = SlaughterPreference.OldestFirst;
        SettingsChangeTracker.Raise();
    }

    /// <summary>
    /// The directions of the source — the globals' — and reports the change when a direction was different (as Reset()).
    /// </summary>
    public void Reset(BasePreferenceSettings source)
    {
        if (malePref == source.malePref && femalePref == source.femalePref && maleYoungPref == source.maleYoungPref
            && femaleYoungPref == source.femaleYoungPref && sexlessPref == source.sexlessPref && sexlessYoungPref == source.sexlessYoungPref)
        {
            return;
        }

        malePref = source.malePref;
        femalePref = source.femalePref;
        maleYoungPref = source.maleYoungPref;
        femaleYoungPref = source.femaleYoungPref;
        sexlessPref = source.sexlessPref;
        sexlessYoungPref = source.sexlessYoungPref;
        SettingsChangeTracker.Raise();
    }

    public bool Matches(BasePreferenceSettings other) => Matches(other, null);

    /// <summary>Whether every bucket of the kind has the same direction here as in the other — what makes a follower of it.</summary>
    public bool Matches(BasePreferenceSettings other, ThingDef? kind) =>
        KindPrioritySettings.GetBuckets(kind).All(bucket => Get(bucket) == other.Get(bucket));

    /// <summary>The direction of one bucket.</summary>
    public SlaughterPreference Get(RuleBucket bucket)
    {
        switch (bucket)
        {
            case RuleBucket.AdultMale:
                return malePref;
            case RuleBucket.YoungMale:
                return maleYoungPref;
            case RuleBucket.AdultFemale:
                return femalePref;
            case RuleBucket.YoungFemale:
                return femaleYoungPref;
            case RuleBucket.AdultSexless:
                return sexlessPref;
            default:
                return sexlessYoungPref;
        }
    }

    public void Set(RuleBucket bucket, SlaughterPreference p)
    {
        if (Get(bucket) == p)
        {
            return;
        }

        SetDirection(bucket, p);

        SettingsChangeTracker.Raise();
    }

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
            loadedBeforeSexlessBuckets = Scribe.loader.curXmlParent?[SexlessPrefKey] is null && Scribe.loader.curXmlParent?[SexlessYoungPrefKey] is null;
        }
    }

    /// <summary>
    /// Brings the directions to the kind's buckets once the save is read. A save written before a kind without sexes
    /// had directions of its own kept the kind on the females' directions: for such a kind they become its own, and the
    /// females' return to the default — a bucket that is not the kind's keeps it. The map's directions — no kind given
    /// — are copied, the females' staying what they are for the kinds with sexes that follow them. A direction that
    /// changed place is named in the log, the map these settings belong to first (LogHelper).
    /// </summary>
    public void FitBuckets(ThingDef? kind)
    {
        if (!loadedBeforeSexlessBuckets || (kind != null && !KindSexHelper.IsSexless(kind)))
        {
            return;
        }

        var moved = new List<string>();

        foreach (var (own, females) in RuleBuckets.SexlessWithFemales)
        {
            if (Get(females) != SlaughterPreference.OldestFirst)
            {
                moved.Add((RuleBuckets.IsAdult(own) ? ASMKeys.Adults : ASMKeys.Young).Translate());
            }

            SetDirection(own, Get(females));

            if (kind != null)
            {
                SetDirection(females, SlaughterPreference.OldestFirst);
            }
        }

        if (moved.Count > 0)
        {
            var groups = string.Join(" and ", moved);
            LogHelper.Message(map, kind == null
                ? $"The map's age direction of the {groups} without a sex taken from the females' — the save was written before the kinds without sexes had directions of their own."
                : $"{kind.LabelCap}: the age direction of the {groups} taken from the females' — the save was written before a kind without sexes had directions of its own.");
        }

        loadedBeforeSexlessBuckets = false;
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
            SetDirection(bucket, preset.GetBucket(bucket));
        }
    }

    /// <summary>
    /// Writes the direction of one bucket and announces nothing: Set announces the change itself, and a preset is
    /// announced once for all its buckets by the one that applies it.
    /// </summary>
    private void SetDirection(RuleBucket bucket, SlaughterPreference p)
    {
        switch (bucket)
        {
            case RuleBucket.AdultMale:
                malePref = p;
                break;
            case RuleBucket.YoungMale:
                maleYoungPref = p;
                break;
            case RuleBucket.AdultFemale:
                femalePref = p;
                break;
            case RuleBucket.YoungFemale:
                femaleYoungPref = p;
                break;
            case RuleBucket.AdultSexless:
                sexlessPref = p;
                break;
            default:
                sexlessYoungPref = p;
                break;
        }
    }
}
