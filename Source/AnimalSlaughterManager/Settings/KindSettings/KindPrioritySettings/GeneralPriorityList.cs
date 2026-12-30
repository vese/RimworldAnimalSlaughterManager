using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The kind's general priority list: a row per rule of every rule list of the kind — the rule itself (the object of
/// its bucket's list, not a copy) and the bucket — in the order the player dragged them to. Once the player has
/// set the order, the slaughter by the total limit ranks every animal by the place of the rule it matched
/// (SlaughterListBuilder.GetGeneralRanks); until then the rows are shown in the derived order (<see cref="GetDisplayOrder"/>)
/// and the total limit goes on as before. The list follows the kind's lists lazily — at every read (<see cref="Sync"/>):
/// a rule new to a list gets the last row, a rule gone takes its row along, a rule back in its bucket as the same
/// rule (BasePriorityRule.IsDuplicate) takes its former row. The order of a bucket's list is not touched from here,
/// and nothing here changes it.
/// </summary>
public class GeneralPriorityList
{
    private bool customized;
    private List<GeneralPriorityEntry> entries = [];

    /// <summary>True once the player set the order and the kind still has rules: the total limit ranks by this list.</summary>
    public bool IsCustomized => customized && entries.Count > 0;

    /// <summary>
    /// Brings the rows to the kind's lists: dead rows go (a null rule, a rule whose def did not resolve); a row whose
    /// rule is no longer the object in its bucket's list — the list was replaced by a preset, a paste or a save
    /// read — is given to the first rule of the bucket not taken yet that is the same rule (the type and
    /// BasePriorityRule.IsDuplicate), or goes when there is none; a rule of any list without a row gets the last one.
    /// When no rule is left, the order is no longer set. Raises nothing: the change that moved the rules did.
    /// </summary>
    public void Sync(KindPrioritySettings owner)
    {
        entries ??= [];
        entries.RemoveAll(e => e is null || e.rule is null || e.rule.HasNullDef);

        var taken = new HashSet<BasePriorityRule>();
        var kept = new List<GeneralPriorityEntry>(entries.Count);

        foreach (var entry in entries)
        {
            var rule = IsLiveIn(owner, entry.bucket, entry.rule) && !taken.Contains(entry.rule) ? entry.rule : FindFree(owner, entry.bucket, entry.rule, taken);

            if (rule is null)
            {
                continue;
            }

            entry.rule = rule;
            taken.Add(rule);
            kept.Add(entry);
        }

        entries = kept;

        foreach (var bucket in KindPrioritySettings.GetBuckets(null))
        {
            foreach (var rule in owner.Get(bucket))
            {
                if (taken.Contains(rule))
                {
                    continue;
                }

                taken.Add(rule);
                entries.Add(new GeneralPriorityEntry { bucket = bucket, rule = rule });
            }
        }

        if (entries.Count == 0)
        {
            customized = false;
        }
    }

    /// <summary>The place of every rule in the list — the kind's rules as the objects of its lists.</summary>
    public Dictionary<BasePriorityRule, int> GetPlaces(KindPrioritySettings owner)
    {
        Sync(owner);

        var places = new Dictionary<BasePriorityRule, int>(entries.Count);

        for (int i = 0; i < entries.Count; i++)
        {
            places[entries[i].rule] = i;
        }

        return places;
    }

    /// <summary>
    /// The rows as the kind's window lists them: the player's order while it is set; the derived one until the first
    /// drag — by the rule's relative place in its own list (its number over the list's length), ties by the order
    /// of the kind's buckets, and inside a bucket by the order of its list. The derived order is what the first drag
    /// makes the list's order.
    /// </summary>
    public IReadOnlyList<GeneralPriorityEntry> GetDisplayOrder(KindPrioritySettings owner, ThingDef? kind)
    {
        Sync(owner);

        if (customized)
        {
            return entries;
        }

        var buckets = KindPrioritySettings.GetBuckets(kind);

        return [.. entries.OrderBy(e => GetRelativePlace(owner, e)).ThenBy(e => GetBucketIndex(buckets, e.bucket)).ThenBy(e => GetListIndex(owner, e))];
    }

    /// <summary>
    /// A row dragged from <paramref name="from"/> to <paramref name="to"/> (as PriorityRuleSet.Move counts them): the
    /// derived order becomes the list's order, the move is applied to it, and the order is set from now on. The change
    /// is reported (SettingsChangeTracker).
    /// </summary>
    public void Move(int from, int to, KindPrioritySettings owner, ThingDef? kind)
    {
        Sync(owner);

        if (!customized)
        {
            entries = [.. GetDisplayOrder(owner, kind)];
        }

        if (from < 0 || to < 0 || from == to || from >= entries.Count || to > entries.Count)
        {
            return;
        }

        var entry = entries[from];
        entries.RemoveAt(from);

        if (from < to)
        {
            entries.Insert(to - 1, entry);
        }
        else
        {
            entries.Insert(to, entry);
        }

        customized = true;
        SettingsChangeTracker.Raise();
    }

    /// <summary>«Default order»: the player's order is dropped, the rows stay, the total limit goes on as before.</summary>
    public void ResetOrder()
    {
        if (!customized)
        {
            return;
        }

        customized = false;
        SettingsChangeTracker.Raise();
    }

    /// <summary>Empty: no order, no rows. Reported when the order was set — the rows go with their rules, which report themselves.</summary>
    public void Reset()
    {
        var wasCustomized = customized;

        customized = false;
        entries.Clear();

        if (wasCustomized)
        {
            SettingsChangeTracker.Raise();
        }
    }

    /// <summary>The list into the kind's preset: whether its order is set, and its rows of the kind's buckets in that order.</summary>
    public void ToPreset(KindPrioritySettings owner, PrioritySettingsPreset preset, ThingDef? kind)
    {
        Sync(owner);

        var buckets = KindPrioritySettings.GetBuckets(kind);
        preset.GeneralCustomized = IsCustomized;
        preset.GeneralPriority = IsCustomized
            ? [.. entries.Where(e => buckets.Contains(e.bucket)).Select(e => new GeneralPriorityEntryPreset { Bucket = e.bucket, Rule = e.rule.ToPreset() })]
            : [];
    }

    /// <summary>
    /// The preset's rows onto the kind's lists, which already hold the preset's rules: each row takes the first rule
    /// of its bucket not taken yet that is the same rule (the type and BasePriorityRule.IsDuplicate); a row whose rule
    /// was left out of the list — a rule the bucket does not take, one that cannot work for the kind — is skipped.
    /// The rules that got no row fall to the end (<see cref="Sync"/>). A preset without the order leaves it unset.
    /// </summary>
    public void FromPreset(KindPrioritySettings owner, List<GeneralPriorityEntryPreset>? preset, bool isCustomized)
    {
        var taken = new HashSet<BasePriorityRule>();
        var rows = new List<GeneralPriorityEntry>();

        if (preset != null)
        {
            foreach (var entry in preset)
            {
                var probe = entry.Rule?.ToSetting();

                if (probe is null || probe.HasNullDef)
                {
                    continue;
                }

                var rule = FindFree(owner, entry.Bucket, probe, taken);

                if (rule is null)
                {
                    continue;
                }

                taken.Add(rule);
                rows.Add(new GeneralPriorityEntry { bucket = entry.Bucket, rule = rule });
            }
        }

        entries = rows;
        customized = isCustomized;
        Sync(owner);
    }

    /// <summary>
    /// The order's flag and the rows — the bucket and a copy of the rule — under the kind's settings; a save without
    /// the nodes reads as no order set. The rows read are copies: each finds the rule of its bucket at the first read
    /// (<see cref="Sync"/>), after the load's own passes are over — they are not run over the kind's rules twice.
    /// </summary>
    public void ExposeData(KindPrioritySettings owner)
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            Sync(owner);
        }

        Scribe_Values.Look(ref customized, "generalCustomized", false);

        if (Scribe.mode == LoadSaveMode.Saving && !customized)
        {
            return;
        }

        Scribe_Collections.Look(ref entries, "generalPriority", LookMode.Deep);
        entries ??= [];
    }

    private static bool IsLiveIn(KindPrioritySettings owner, RuleBucket bucket, BasePriorityRule rule)
    {
        foreach (var candidate in owner.Get(bucket))
        {
            if (ReferenceEquals(candidate, rule))
            {
                return true;
            }
        }

        return false;
    }

    // The first rule of the bucket not taken yet that is the same as the given one; null when there is none.
    private static BasePriorityRule? FindFree(KindPrioritySettings owner, RuleBucket bucket, BasePriorityRule same, HashSet<BasePriorityRule> taken)
    {
        foreach (var candidate in owner.Get(bucket))
        {
            if (!taken.Contains(candidate) && candidate.GetType() == same.GetType() && same.IsDuplicate(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    // The rule's number in its own list over the list's length; 1 when the list no longer holds it — behind every rule.
    private static float GetRelativePlace(KindPrioritySettings owner, GeneralPriorityEntry entry)
    {
        var list = owner.Get(entry.bucket);
        int index = GetListIndex(owner, entry);

        return index < 0 || list.Count == 0 ? 1f : (float)index / list.Count;
    }

    private static int GetListIndex(KindPrioritySettings owner, GeneralPriorityEntry entry)
    {
        var list = owner.Get(entry.bucket);

        for (int i = 0; i < list.Count; i++)
        {
            if (ReferenceEquals(list[i], entry.rule))
            {
                return i;
            }
        }

        return -1;
    }

    // The bucket's place among the kind's buckets; behind the last one when it is not one of them.
    private static int GetBucketIndex(IReadOnlyList<RuleBucket> buckets, RuleBucket bucket)
    {
        for (int i = 0; i < buckets.Count; i++)
        {
            if (buckets[i] == bucket)
            {
                return i;
            }
        }

        return buckets.Count;
    }
}
