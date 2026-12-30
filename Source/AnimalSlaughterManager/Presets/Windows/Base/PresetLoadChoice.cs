using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The choice of what a Load takes from a preset of a broader scope (the rule «Выбор источника загрузки»): the rows
/// the question shows under its text and the source they add up to — the kind of an All-scope preset, and in a list
/// window the bucket of that kind's slice under it. The rows are built from the preset as it was read; only the
/// fitting options are offered (decisions.md, 15): every kind of the preset in a kind's window, the kinds and the
/// buckets with a non-empty list in the list windows, the kinds with a non-empty list of the window's type in a
/// special list's window. The target's own kind and bucket are chosen when the preset has them, the first option
/// otherwise; one option is no choice — its button shows it, disabled; none — there is no choice (null).
/// </summary>
public sealed class PresetLoadChoice
{
    // The kinds the choice offers, in the order of the kind row, and their defNames.
    private readonly List<KindPreset> kinds = [];
    private readonly List<string> kindNames = [];

    // The buckets the bucket row offers, in its order.
    private readonly List<RuleBucket> buckets = [];

    // The window's target and, in a list window, its bucket: what is chosen by default and how the buckets are named.
    private readonly ThingDef target;
    private readonly RuleBucket? bucket;
    private readonly List<PresetLoadRow> rows = [];

    /// <summary>The row of the kind of an All-scope preset; null when the preset's kind is the window's own.</summary>
    public PresetLoadRow? Kind { get; private set; }

    /// <summary>The row of the bucket of the kind's slice; null outside a list window.</summary>
    public PresetLoadRow? Bucket { get; private set; }

    /// <summary>The rows in the order the question shows them: the kind, then the bucket.</summary>
    public IReadOnlyList<PresetLoadRow> Rows => rows;

    /// <summary>What the Load takes: the chosen kind of an All-scope preset (null — none is chosen) and the chosen
    /// bucket of its slice (null — the window has no buckets).</summary>
    public PresetLoadSource Source => new()
    {
        KindDefName = Kind is { } kind ? kindNames[kind.Selected] : null,
        Bucket = Bucket is { } bucket ? buckets[bucket.Selected] : null
    };

    /// <summary>The kind whose settings a kind's window loads from an All-scope preset: every kind of the preset — its
    /// slice replaces the target's settings whole, empty lists too —, by name. Null: nothing to read, or no kind.</summary>
    public static PresetLoadChoice? ForKind(AllKindsPreset? preset, ThingDef target) =>
        preset is null ? null : ForKinds(preset.Kinds, target, null);

    /// <summary>The kind whose list of the window's type a special list's window loads from an All-scope preset: the
    /// kinds with a non-empty list of that type, by name. Null: nothing to read, or no such kind.</summary>
    public static PresetLoadChoice? ForSpecialList(AllKindsPreset? preset, ThingDef target, SpecialListKind list) => // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
        preset is null ? null : ForKinds(preset.Kinds.Where(slice => GetList(slice, list) is { Count: > 0 }), target, null);

    /// <summary>The kind and the bucket of its slice a list window loads from an All-scope preset: the kinds with at
    /// least one non-empty bucket, by name, and the buckets of the chosen kind. Null: nothing to read, or no such kind.</summary>
    public static PresetLoadChoice? ForPriorityList(AllKindsPreset? preset, ThingDef target, RuleBucket bucket) => // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
        preset is null ? null : ForKinds(preset.Kinds.Where(slice => GetNonEmptyBuckets(slice).Count > 0), target, bucket);

    /// <summary>The bucket a list window loads from a Kind-scope preset: the buckets of the kind's slice with a
    /// non-empty list, in the order of the buckets. Null: nothing to read, or no such bucket.</summary>
    public static PresetLoadChoice? ForPriorityListOfKind(KindPreset? preset, ThingDef target, RuleBucket bucket) =>
        preset is null || GetNonEmptyBuckets(preset).Count == 0 ? null : new PresetLoadChoice(target, [preset], bucket, false);

    // The choice over the kinds that fit, by name: the row of the kind over them all; null when there is none. A slice
    // without a kind's name — an All preset of a hand-made or damaged file — is skipped, as the applying of an All preset
    // as a whole (SlaughterSettings.FromPreset) skips a kind the game does not know: it has no name to show and no slice
    // to read. A kind the game does not know is not skipped here: it is offered under its defName and its slice loads.
    private static PresetLoadChoice? ForKinds(IEnumerable<KindPreset> kinds, ThingDef target, RuleBucket? bucket) // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
    {
        List<KindPreset> ordered = [.. kinds.Where(slice => HasKindName(slice.AnimalDefName)).OrderBy(kind => GetKindLabel(kind.AnimalDefName).ToString())];

        return ordered.Count == 0 ? null : new PresetLoadChoice(target, ordered, bucket, true);
    }

    private PresetLoadChoice(ThingDef target, List<KindPreset> kinds, RuleBucket? bucket, bool withKind)
    {
        this.target = target;
        this.kinds = kinds;
        this.bucket = bucket;
        kindNames = [.. kinds.Select(kind => kind.AnimalDefName)];

        if (withKind)
        {
            Kind = new PresetLoadRow(ASMKeys.LoadSourceKind.Translate(), [.. kinds.Select(kind => GetKindLabel(kind.AnimalDefName))],
                GetDefaultKindIndex(kindNames, target));

            if (bucket != null)
            {
                Kind.Changed = RebuildBucket;
            }
        }

        if (bucket != null)
        {
            RebuildBucket();
        }
        else
        {
            RefreshRows();
        }
    }

    // The bucket row is the chosen kind's: the buckets of its slice with a non-empty list, in their order — the window's
    // own bucket chosen when the kind has it. Built again at every change of the kind.
    private void RebuildBucket()
    {
        buckets.Clear();
        buckets.AddRange(GetNonEmptyBuckets(kinds[Kind?.Selected ?? 0]));
        Bucket = new PresetLoadRow(ASMKeys.LoadSourceBucket.Translate(), [.. buckets.Select(option => KindPrioritySettings.GetTitle(target, option))],
            GetDefaultBucketIndex(buckets, bucket!.Value));
        RefreshRows();
    }

    private void RefreshRows()
    {
        rows.Clear();

        if (Kind is { } kind)
        {
            rows.Add(kind);
        }

        if (Bucket is { } bucket)
        {
            rows.Add(bucket);
        }
    }

    // The target's own kind when the choice offers it, the first option otherwise.
    private static int GetDefaultKindIndex(List<string> kindNames, ThingDef target)
    {
        var own = kindNames.IndexOf(target.defName);

        return own >= 0 ? own : 0;
    }

    // The window's own bucket when the row offers it, the first option otherwise.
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
