namespace ASM;

public class GlobalPreferenceSettings : BasePreferenceSettings
{
    protected override string MalePrefKey => "globalMalePref";
    protected override string FemalePrefKey => "globalFemalePref";
    protected override string MaleYoungPrefKey => "globalMaleYoungPref";
    protected override string FemaleYoungPrefKey => "globalFemaleYoungPref";
    protected override string SexlessPrefKey => "globalSexlessPref";
    protected override string SexlessYoungPrefKey => "globalSexlessYoungPref";
}
