using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// One change of a global age direction (the "General" tab). It reaches only the kinds that follow the globals —
/// those whose directions all equal them, in the buckets the kind has. A kind with a direction of its own is not
/// touched at all, not even in the bucket that happened to match; nor is a kind that has no such bucket. While the
/// mod setting asks (ASMSettings.confirmGlobalChange) the change is asked first — Dialog_ConfirmGlobalChange — and
/// made only when confirmed; otherwise it is made at once.
/// </summary>
public static class GlobalSettingsChangeHelper
{
    /// <summary>
    /// The kinds that follow the globals — the ones a change of the globals reaches. Read before the global moves:
    /// a follower is a kind whose directions all equal the globals now.
    /// </summary>
    public static List<ThingDef> GetFollowers(GlobalSettings settings, Dictionary<ThingDef, KindSettings> kindSettings) =>
        [.. kindSettings.Where(pair => pair.Value.preferenceSettings.Matches(settings.preferenceSettings, pair.Key)).Select(pair => pair.Key)];

    /// <summary>Sets the direction of the bucket: to the global and to every follower that has the bucket.</summary>
    public static void Apply(GlobalSettings settings, Dictionary<ThingDef, KindSettings> kindSettings, RuleBucket bucket, SlaughterPreference value, List<ThingDef> followers)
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
    }

    /// <summary>
    /// Changes the global direction of the bucket: nothing when it is that already; asked first while the mod
    /// setting asks, at once otherwise.
    /// </summary>
    public static void Change(GlobalSettings settings, Dictionary<ThingDef, KindSettings> kindSettings, RuleBucket bucket, SlaughterPreference value)
    {
        if (settings.preferenceSettings.Get(bucket) == value)
        {
            return;
        }

        // Before the global moves: the kinds that follow it are the ones equal to it now.
        var followers = GetFollowers(settings, kindSettings);
        void apply() => Apply(settings, kindSettings, bucket, value, followers);

        if (ASMMod.Settings.confirmGlobalChange)
        {
            Find.WindowStack.Add(new Dialog_ConfirmGlobalChange(ASMKeys.ConfirmGlobalChange.Translate(KindPrioritySettings.GetTitle(null, bucket)), apply));
            return;
        }

        apply();
    }
}
