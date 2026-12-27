using System;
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

    /// <summary>Whether the kind has the bucket: only such a kind takes a change of the bucket's direction.</summary>
    private static bool HasBucket(ThingDef def, RuleBucket bucket) => KindPrioritySettings.GetBuckets(def).Contains(bucket);

    /// <summary>Sets the direction of the bucket: to the global and to every follower that has the bucket.</summary>
    public static void Apply(GlobalSettings settings, Dictionary<ThingDef, KindSettings> kindSettings, RuleBucket bucket, SlaughterPreference value, List<ThingDef> followers)
    {
        settings.preferenceSettings.Set(bucket, value);

        // Only a kind that has the bucket takes the change.
        foreach (var def in followers)
        {
            if (HasBucket(def, bucket))
            {
                kindSettings[def].preferenceSettings.Set(bucket, value);
            }
        }
    }

    /// <summary>
    /// The kinds of the settings by whether the change of the bucket's direction reaches them — what the asking
    /// shows (Dialog_ConfirmGlobalChange). The reached are the ones the change comes to: of the followers, the kinds
    /// that have the bucket — and so does a kind of the map without settings of its own, by the spec's rule of a
    /// kind without its own settings: it follows the globals as long as its window has not been opened, so the lists
    /// name it, while its settings are not made. The others are every other kind of the bucket's sex: a follower
    /// without the bucket, a kind with a direction of its own and a kind without settings that has no such bucket.
    /// A kind of the other sex — without sexes for a bucket of males or females, with sexes for a bucket without a
    /// sex — is in neither list: the change is not about its animals. Both lists come from the same followers as
    /// the change itself — read before the global moves —, in one order: by the kind's def name, the same in every
    /// language.
    /// </summary>
    public static (List<ThingDef> Reached, List<ThingDef> NotReached) GetKindsByReaching(Dictionary<ThingDef, KindSettings> kindSettings, RuleBucket bucket, List<ThingDef> followers, List<ThingDef> kindsWithoutSettings)
    {
        var withBucket = followers.Concat(kindsWithoutSettings).Where(def => HasBucket(def, bucket)).ToList();
        var notReached = kindSettings.Keys.Concat(kindsWithoutSettings).Where(def => IsOfBucketsSex(def, bucket) && !withBucket.Contains(def));

        return (GetOrdered(withBucket), GetOrdered(notReached));
    }

    /// <summary>
    /// Whether the change can be about the kind's animals at all: they are of the bucket's sex — a kind without
    /// sexes has the two buckets without a sex, every other kind the four others (KindPrioritySettings.GetBuckets).
    /// </summary>
    private static bool IsOfBucketsSex(ThingDef def, RuleBucket bucket) => KindSexHelper.IsSexless(def) == RuleBuckets.IsSexless(bucket);

    /// <summary>
    /// How many kinds the asking does not name by a line, though the change reaches them: the kinds of the game
    /// without settings of their own that have the bucket and no animal of the player's faction on the map — the
    /// animals of the map are named by lines, and are not counted again. The kinds of the game are the rows of the
    /// map's slaughter manager: the game gives it a row for every tameable kind (AutoSlaughterManager.TryPopulateMissingAnimals)
    /// and keeps one row to a kind. The asking tells this number in one line instead of naming each kind.
    /// </summary>
    private static int GetKindsWithoutSettingsCount(Dictionary<ThingDef, KindSettings> kindSettings, RuleBucket bucket, List<ThingDef> named, Map? map) =>
        map == null ? 0 : map.autoSlaughterManager.configs.Select(config => config.animal).Where(def => def != null && !kindSettings.ContainsKey(def) && !named.Contains(def) && HasBucket(def, bucket)).Distinct().Count();

    /// <summary>
    /// The kinds on the map that have no settings of their own yet: the spawned colony animals of the map — the
    /// animals of the player's faction on it. The manager's table is not the source: it has a row for every tameable
    /// kind of the game, and a kind without settings and without an animal on the map is in neither list, though the
    /// change reaches it through the globals. A kind whose window was never opened follows the globals (the spec's
    /// rule of a kind without its own settings). Only read: the settings of such a kind are not made here — the
    /// asking changes nothing until it is confirmed, and the change writes to a kind's settings only when they exist.
    /// </summary>
    private static List<ThingDef> GetKindsWithoutSettings(Dictionary<ThingDef, KindSettings> kindSettings, Map? map) =>
        map == null ? [] : [.. map.mapPawns.SpawnedColonyAnimals.Select(pawn => pawn.def).Where(def => !kindSettings.ContainsKey(def)).Distinct()];

    private static List<ThingDef> GetOrdered(IEnumerable<ThingDef> kinds) => [.. kinds.OrderBy(def => def.defName, StringComparer.Ordinal)];

    /// <summary>
    /// Changes the global direction of the bucket: nothing when it is that already; asked first while the mod
    /// setting asks, at once otherwise. The map is the one whose kinds the asking names — null names the kinds of
    /// the settings alone.
    /// </summary>
    public static void Change(GlobalSettings settings, Dictionary<ThingDef, KindSettings> kindSettings, RuleBucket bucket, SlaughterPreference value, Map? map = null)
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
            var unrecorded = GetKindsWithoutSettings(kindSettings, map);
            var kinds = GetKindsByReaching(kindSettings, bucket, followers, unrecorded);
            Find.WindowStack.Add(new Dialog_ConfirmGlobalChange(ASMKeys.ConfirmGlobalChange.Translate(KindPrioritySettings.GetTitle(null, bucket)), kinds, GetKindsWithoutSettingsCount(kindSettings, bucket, kinds.Reached, map), apply));
            return;
        }

        apply();
    }
}
