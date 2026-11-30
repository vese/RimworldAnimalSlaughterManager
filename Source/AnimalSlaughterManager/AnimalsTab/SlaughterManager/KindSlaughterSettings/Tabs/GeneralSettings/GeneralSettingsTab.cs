using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The "General" tab: the global age directions. A change reaches only the kinds that follow the globals — those whose
/// four directions all equal them — and is asked first, with how many kinds it reaches. A kind with a direction of its
/// own is not touched at all, not even in the bucket that happened to match.
/// </summary>
public class GeneralSettingsTab : BaseSettingsTab
{
    public override TaggedString Name => ASMKeys.TabGeneral.Translate();

    private readonly PreferenceSettingsEditor preferenceSettingsPanel;

    public GeneralSettingsTab(Dictionary<ThingDef, KindSettings> kindSettings, GlobalSettings settings)
    {
        void SetPreference(bool male, bool adult, SlaughterPreference value)
        {
            if (settings.preferenceSettings.Get(male, adult) == value)
            {
                return;
            }

            // Before the global moves: the kinds that follow it are the ones equal to it now.
            List<KindSettings> followers = [.. kindSettings.Values.Where(ks => ks.preferenceSettings.Matches(settings.preferenceSettings))];
            var bucket = KindPrioritySettings.ruleSetsNames[(male, adult)].Translate();

            Find.WindowStack.Add(new Dialog_MessageBox(ASMKeys.ConfirmGlobalChange.Translate(bucket, followers.Count),
                ASMKeys.ChangeGlobalSetting.Translate(), () =>
                {
                    settings.preferenceSettings.Set(male, adult, value);

                    foreach (var ks in followers)
                    {
                        ks.preferenceSettings.Set(male, adult, value);
                    }
                },
                "No".Translate()) { doCloseX = true });
        }

        preferenceSettingsPanel = new(settings.preferenceSettings, SetPreference, ASMKeys.GeneralTabHelp);
    }

    protected override void DrawTabContent(float x, float y, float width, float contentHeight, KindSettings _settings, ISettingsProvider _comp, ThingDef _animalDef)
    {
        preferenceSettingsPanel.Draw(x, y, width);
    }
}
