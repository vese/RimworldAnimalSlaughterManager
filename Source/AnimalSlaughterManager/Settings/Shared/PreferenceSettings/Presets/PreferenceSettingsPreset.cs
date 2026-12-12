namespace ASM;

/// <summary>The preset model of the sex×age slaughter preferences: the cull direction of each bucket — the four
/// groups of a kind with sexes and the two of a kind without.</summary>
public class PreferenceSettingsPreset
{
    public SlaughterPreference MalePref { get; set; }
    public SlaughterPreference FemalePref { get; set; }
    public SlaughterPreference MaleYoungPref { get; set; }
    public SlaughterPreference FemaleYoungPref { get; set; }
    public SlaughterPreference SexlessPref { get; set; }
    public SlaughterPreference SexlessYoungPref { get; set; }

    public SlaughterPreference GetBucket(RuleBucket bucket) => bucket switch
    {
        RuleBucket.AdultMale => MalePref,
        RuleBucket.YoungMale => MaleYoungPref,
        RuleBucket.AdultFemale => FemalePref,
        RuleBucket.YoungFemale => FemaleYoungPref,
        RuleBucket.AdultSexless => SexlessPref,
        _ => SexlessYoungPref
    };

    public void SetBucket(RuleBucket bucket, SlaughterPreference preference)
    {
        switch (bucket)
        {
            case RuleBucket.AdultMale:
                MalePref = preference;
                break;
            case RuleBucket.YoungMale:
                MaleYoungPref = preference;
                break;
            case RuleBucket.AdultFemale:
                FemalePref = preference;
                break;
            case RuleBucket.YoungFemale:
                FemaleYoungPref = preference;
                break;
            case RuleBucket.AdultSexless:
                SexlessPref = preference;
                break;
            default:
                SexlessYoungPref = preference;
                break;
        }
    }
}
