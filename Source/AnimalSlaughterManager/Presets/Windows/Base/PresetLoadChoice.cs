using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The choice of what a Load takes from a preset of a broader scope (the rule «Выбор источника загрузки»): the list
/// the question shows under its text — everything the preset has that fits — and the source the chosen row adds up
/// to: the kind of an All-scope preset, and in a list window the bucket of that kind's slice under it. The list is
/// built from the preset as it was read; only the fitting rows are in it (decisions.md, 15): every kind of the
/// preset in a kind's window, the kinds and the buckets with a non-empty list in the list windows, the kinds with
/// a non-empty list of the window's type in a special list's window. The target's own kind and bucket are chosen
/// when the preset has them, the first row otherwise; none — there is no choice (null).
/// </summary>
public sealed class PresetLoadChoice
{
    /// <summary>With this many kinds or fewer every kind's row stands open when the question opens; with more — the
    /// chosen kind's row only, the others folded (the count in their names tells what they hold).</summary>
    private const int FewKinds = 4;

    // The kinds the list shows, in the order of the list, and their defNames.
    private readonly List<PresetLoadRow> kinds = [];
    private readonly List<string> kindNames = [];

    // The rows as the list shows them: each kind, then the buckets of the kinds that stand open.
    private readonly List<PresetLoadRow> rows = [];

    // What each row with a button adds up to.
    private readonly Dictionary<PresetLoadRow, PresetLoadSource> sources = [];

    /// <summary>The kind rows in the order of the list; in a list window each holds the bucket rows under it.</summary>
    public IReadOnlyList<PresetLoadRow> Kinds => kinds;

    /// <summary>The rows in the order the list shows them — the folded kinds' buckets are not among them.</summary>
    public IReadOnlyList<PresetLoadRow> Rows => rows;

    /// <summary>The row whose button is on; a choice always has one.</summary>
    public PresetLoadRow? Chosen { get; private set; }

    /// <summary>What the Load takes: the chosen kind of an All-scope preset and the chosen bucket of its slice (null —
    /// the window has no buckets).</summary>
    public PresetLoadSource Source => Chosen is { } chosen ? sources[chosen] : new PresetLoadSource();

    /// <summary>The kind whose settings a kind's window loads from an All-scope preset: every kind of the preset — its
    /// slice replaces the target's settings whole, empty lists too —, by name. Null: nothing to read, or no kind.</summary>
    public static PresetLoadChoice? ForKind(AllKindsPreset? preset, ThingDef target) =>
        preset is null ? null : ForKinds(preset.Kinds, target, null);

    /// <summary>The kind whose list of the window's type a special list's window loads from an All-scope preset: the
    /// kinds with a non-empty list of that type, by name. Null: nothing to read, or no such kind.</summary>
    public static PresetLoadChoice? ForSpecialList(AllKindsPreset? preset, ThingDef target, SpecialListKind list) => // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
        preset is null ? null : ForKinds(preset.Kinds.Where(slice => GetList(slice, list) is { Count: > 0 }), target, null);

    /// <summary>The kind and the bucket of its slice a list window loads from an All-scope preset: the kinds with at
    /// least one non-empty bucket, by name, and the buckets of every such kind. Null: nothing to read, or no such kind.</summary>
    public static PresetLoadChoice? ForPriorityList(AllKindsPreset? preset, ThingDef target, RuleBucket bucket) => // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
        preset is null ? null : ForKinds(preset.Kinds.Where(slice => GetNonEmptyBuckets(slice).Count > 0), target, bucket);

    /// <summary>The buckets of the kind's slice a list window loads from a Kind-scope preset, under the kind's name:
    /// the buckets with a non-empty list, in the order of the buckets. Null: nothing to read, or no such bucket.</summary>
    public static PresetLoadChoice? ForPriorityListOfKind(KindPreset? preset, ThingDef target, RuleBucket bucket) =>
        preset is null || GetNonEmptyBuckets(preset).Count == 0 ? null : new PresetLoadChoice([preset], target, bucket);

    // The choice over the kinds that fit, by name: the list of their rows; null when there is none. A slice
    // without a kind's name — an All preset of a hand-made or damaged file — is skipped, as the applying of an All preset
    // as a whole (SlaughterSettings.FromPreset) skips a kind the game does not know: it has no name to show and no slice
    // to read. A kind the game does not know is not skipped here: it is shown under its defName and its slice loads.
    private static PresetLoadChoice? ForKinds(IEnumerable<KindPreset> kinds, ThingDef target, RuleBucket? bucket) // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
    {
        List<KindPreset> ordered = [.. kinds.Where(slice => HasKindName(slice.AnimalDefName)).OrderBy(kind => GetKindLabel(kind.AnimalDefName).ToString())];

        return ordered.Count == 0 ? null : new PresetLoadChoice(ordered, target, bucket);
    }

    private PresetLoadChoice(List<KindPreset> kinds, ThingDef target, RuleBucket? bucket)
    {
        List<List<RuleBucket>> bucketsOf = [];

        for (var i = 0; i < kinds.Count; i++)
        {
            var name = kinds[i].AnimalDefName;
            List<RuleBucket> buckets = bucket == null ? [] : GetNonEmptyBuckets(kinds[i]);
            var kindRow = new PresetLoadRow(bucket == null ? GetKindLabel(name) : ASMKeys.LoadSourceKindBuckets.Translate(GetKindLabel(name), buckets.Count),
                [.. buckets.Select(option => new PresetLoadRow(KindPrioritySettings.GetTitle(target, option)))]);
            this.kinds.Add(kindRow);
            kindNames.Add(name);
            bucketsOf.Add(buckets);

            if (bucket == null)
            {
                sources[kindRow] = new PresetLoadSource { KindDefName = name };
                continue;
            }

            for (var j = 0; j < buckets.Count; j++)
            {
                kindRow.Rows[j].Depth = 1;
                sources[kindRow.Rows[j]] = new PresetLoadSource { KindDefName = name, Bucket = buckets[j] };
            }
        }

        // The chosen kind's row: the target's own kind when the list has it, the first otherwise; the chosen row under it —
        // the window's own bucket when the kind has it, its first bucket otherwise, or the kind's row itself where there
        // are no buckets.
        var chosenKindIndex = GetDefaultKindIndex(kindNames, target);
        var chosenKind = this.kinds[chosenKindIndex];
        Chosen = bucket is { } own ? chosenKind.Rows[GetDefaultBucketIndex(bucketsOf[chosenKindIndex], own)] : chosenKind;
        Chosen.IsChosen = true;

        foreach (var kind in this.kinds)
        {
            kind.IsExpanded = this.kinds.Count <= FewKinds || kind == chosenKind;
        }

        RefreshRows();
    }

    /// <summary>Folds or unfolds a kind's row — what a click on it does. A row without rows under it changes nothing.</summary>
    public void Toggle(PresetLoadRow row)
    {
        if (!row.IsFoldable)
        {
            return;
        }

        row.IsExpanded = !row.IsExpanded;
        RefreshRows();
    }

    /// <summary>Chooses the row — what its button does. A row without a button, or the row already chosen, changes nothing.</summary>
    public void Select(PresetLoadRow row)
    {
        if (!row.IsChoosable || row == Chosen)
        {
            return;
        }

        Chosen!.IsChosen = false;
        Chosen = row;
        row.IsChosen = true;
    }

    // The rows as the list shows them: each kind, then the buckets of the kinds that stand open.
    private void RefreshRows()
    {
        rows.Clear();

        foreach (var kind in kinds)
        {
            rows.Add(kind);

            if (kind.IsExpanded)
            {
                rows.AddRange(kind.Rows);
            }
        }
    }

    // The target's own kind when the list has it, the first one otherwise.
    private static int GetDefaultKindIndex(List<string> kindNames, ThingDef target)
    {
        var own = kindNames.IndexOf(target.defName);

        return own >= 0 ? own : 0;
    }

    // The window's own bucket when the kind's rows have it, the first one otherwise.
    private static int GetDefaultBucketIndex(List<RuleBucket> buckets, RuleBucket bucket)
    {
        var ownBucket = buckets.IndexOf(bucket);

        return ownBucket >= 0 ? ownBucket : 0;
    }

    /// <summary>The buckets of a kind's slice with at least one rule, in the order of the buckets.</summary>
    private static List<RuleBucket> GetNonEmptyBuckets(KindPreset slice) =>
        [.. ((RuleBucket[])Enum.GetValues(typeof(RuleBucket))).Where(bucket => slice.Priorities.GetBucket(bucket).Count > 0)];

    private static List<BaseSpecialRulePreset> GetList(KindPreset slice, SpecialListKind list) =>
        list == SpecialListKind.Protect ? slice.ProtectRules : slice.ForceCullRules;

    /// <summary>The kind's name as the game shows it; its defName when the game has no such kind any more.</summary>
    public static TaggedString GetKindLabel(string defName)
    {
        var def = (ThingDef?)GenDefDatabase.GetDef(typeof(ThingDef), defName, false);

        return def != null ? def.LabelCap : defName;
    }

    /// <summary>Whether the slice names its kind: an All preset is read by that name, and the name is the row's label. A
    /// missing, empty or blank name is no name.</summary>
    private static bool HasKindName(string? defName) => !string.IsNullOrWhiteSpace(defName);
}
