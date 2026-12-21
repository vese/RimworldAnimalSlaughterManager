using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The "General" tab: the global age directions, of all six buckets. A change is made by GlobalSettingsChangeHelper:
/// it reaches only the kinds that follow the globals and is asked while the mod setting asks.
/// </summary>
public class GeneralSettingsTab : BaseSettingsTab
{
    public override TaggedString Name => ASMKeys.TabGeneral.Translate();

    private readonly PreferenceSettingsEditor preferenceSettingsPanel;

    public GeneralSettingsTab(Dictionary<ThingDef, KindSettings> kindSettings, GlobalSettings settings, Map? map)
    {
        void SetPreference(RuleBucket bucket, SlaughterPreference value) => GlobalSettingsChangeHelper.Change(settings, kindSettings, bucket, value, map);

        preferenceSettingsPanel = new(settings.preferenceSettings, SetPreference, ASMKeys.GeneralTabHelp);
    }

    protected override void DrawTabContent(float x, float y, float width, float contentHeight, KindSettings _settings, ISettingsProvider _comp, ThingDef _animalDef)
    {
        preferenceSettingsPanel.Draw(x, y, width);
    }
}
