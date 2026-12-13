using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The "General" tab: the global age directions, of all six buckets. A change reaches only the kinds that follow the
/// globals — those whose directions all equal them, in the buckets the kind has — and is asked first. A kind with a
/// direction of its own is not touched at all, not even in the bucket that happened to match; nor is a kind that has
/// no such bucket.
/// </summary>
public class GeneralSettingsTab : BaseSettingsTab
{
    public override TaggedString Name => ASMKeys.TabGeneral.Translate();

    private readonly PreferenceSettingsEditor preferenceSettingsPanel;

    public GeneralSettingsTab(Dictionary<ThingDef, KindSettings> kindSettings, GlobalSettings settings)
    {
        void SetPreference(RuleBucket bucket, SlaughterPreference value)
        {
            if (settings.preferenceSettings.Get(bucket) == value)
            {
                return;
            }

            // Before the global moves: the kinds that follow it are the ones equal to it now.
            List<ThingDef> followers = [.. kindSettings.Where(pair => pair.Value.preferenceSettings.Matches(settings.preferenceSettings, pair.Key)).Select(pair => pair.Key)];

            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(ASMKeys.ConfirmGlobalChange.Translate(KindPrioritySettings.GetTitle(null, bucket)), () =>
            {
                settings.preferenceSettings.Set(bucket, value);

                // Only a kind that has the bucket takes the change.
                foreach (var def in followers)
                {
                    if (KindPrioritySettings.GetBuckets(def).Contains(bucket))
                    {
                        kindSettings[def].preferenceSettings.Set(bucket, value);
                    }
                }
            }));
        }

        preferenceSettingsPanel = new(settings.preferenceSettings, SetPreference, ASMKeys.GeneralTabHelp);
    }

    protected override void DrawTabContent(float x, float y, float width, float contentHeight, KindSettings _settings, ISettingsProvider _comp, ThingDef _animalDef)
    {
        preferenceSettingsPanel.Draw(x, y, width);
    }
}
