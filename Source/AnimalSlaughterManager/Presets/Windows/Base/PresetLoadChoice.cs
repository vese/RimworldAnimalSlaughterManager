using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The choice of what a Load takes from a preset of a broader scope (the rule «Выбор источника загрузки»): the list
/// the question shows under its text and the source the chosen row adds up to: the kind of an All-scope preset, and
/// in a list window the bucket of that kind's slice under it. The list is built from the preset as it was read; every
/// kind of the preset stands in it by name, in a list window with every bucket of the window's type under its name —
/// an empty list too, by its mark —, and the rules of every list under its row, so the window shows what each list
/// holds; a rule that does not fit the window's target stands muted: it is in the preset's list and will not load
/// (the same filters leave it out on the load). An empty list is offered all the same: choosing it and loading
/// clears the target's list. The question about a preset is asked when at least one list of the window's type has
/// rules; the target's own kind and bucket are chosen when the preset has them, the first row otherwise; none —
/// there is no choice (null).
/// </summary>
public sealed class PresetLoadChoice
{
    /// <summary>With this many kinds or fewer every kind's row stands open when the question opens; with more — the
    /// chosen kind's row only, the others folded (the count in their names tells what they hold).</summary>
    private const int FewKinds = 4;

    // The kinds the list shows, in the order of the list, and their defNames.
    private readonly List<PresetLoadRow> kinds = [];
    private readonly List<string> kindNames = [];

    // The rows as the list shows them: each kind, then — where the kind stands open — its buckets with their rules.
    private readonly List<PresetLoadRow> rows = [];

    // What each row with a button adds up to.
    private readonly Dictionary<PresetLoadRow, PresetLoadSource> sources = [];

    /// <summary>The kind rows in the order of the list; in a list window each holds the bucket rows under it, a bucket
    /// its rules; in a special list's window the rules of the kind's list stand under its name.</summary>
    public IReadOnlyList<PresetLoadRow> Kinds => kinds;

    /// <summary>The rows in the order the list shows them — the folded kinds' rows under them are not among them.</summary>
    public IReadOnlyList<PresetLoadRow> Rows => rows;

    /// <summary>The row whose button is on; a choice always has one.</summary>
    public PresetLoadRow? Chosen { get; private set; }

    /// <summary>What the Load takes: the chosen kind of an All-scope preset and the chosen bucket of its slice (null —
    /// the window has no buckets).</summary>
    public PresetLoadSource Source => Chosen is { } chosen ? sources[chosen] : new PresetLoadSource();

    /// <summary>The kind whose settings a kind's window loads from an All-scope preset: every kind of the preset — its
    /// slice replaces the target's settings whole, empty lists too —, by name. Null: nothing to read, or no kind.</summary>
    public static PresetLoadChoice? ForKind(AllKindsPreset? preset, ThingDef target) =>
        preset is null ? null : ForKinds(preset.Kinds, target, null, null);

    /// <summary>The kind whose list of the window's type a special list's window loads from an All-scope preset: when
    /// at least one kind of the preset has rules in the list of this type, every kind of the preset by name — the
    /// rules of its list under the name, an empty list by its mark. Null: nothing to read, or no list of this type
    /// with rules — the question about such a preset is not asked at all.</summary>
    public static PresetLoadChoice? ForSpecialList(AllKindsPreset? preset, ThingDef target, SpecialListKind list) => // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
        preset is null || !preset.Kinds.Any(slice => GetList(slice, list) is { Count: > 0 }) ? null : ForKinds(preset.Kinds, target, null, list);

    /// <summary>The kind and the bucket of its slice a list window loads from an All-scope preset: when at least one
    /// kind of the preset has rules in a bucket of the window's type, every kind of the preset by name with every
    /// bucket of the window's type under its name — an empty bucket too, by its mark —, and the rules of every bucket
    /// under its row. Null: nothing to read, or no bucket with rules — the question about such a preset is not asked
    /// at all.</summary>
    public static PresetLoadChoice? ForPriorityList(AllKindsPreset? preset, ThingDef target, RuleBucket bucket) => // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
        preset is null || !preset.Kinds.Any(slice => Fits(slice, target, bucket)) ? null : ForKinds(preset.Kinds, target, bucket, null);

    /// <summary>The buckets of the kind's slice a list window loads from a Kind-scope preset, under the kind's name:
    /// the buckets of the window's type, an empty one too, by its mark, and the rules of every bucket under its row.
    /// Null: nothing to read, or no bucket with rules — the question about such a preset is not asked at all.</summary>
    public static PresetLoadChoice? ForPriorityListOfKind(KindPreset? preset, ThingDef target, RuleBucket bucket) =>
        preset is null || !Fits(preset, target, bucket) ? null : new PresetLoadChoice([preset], target, bucket, null);

    // The choice over the kinds that fit, by name: the list of their rows; null when there is none. A slice
    // without a kind's name — an All preset of a hand-made or damaged file — is skipped, as the applying of an All preset
    // as a whole (SlaughterSettings.FromPreset) skips a kind the game does not know: it has no name to show and no slice
    // to read. A kind the game does not know is not skipped here: it is shown under its defName and its slice loads.
    private static PresetLoadChoice? ForKinds(IEnumerable<KindPreset> kinds, ThingDef target, RuleBucket? bucket, SpecialListKind? list) // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
    {
        List<KindPreset> ordered = [.. kinds.Where(slice => HasKindName(slice.AnimalDefName)).OrderBy(kind => GetKindLabel(kind.AnimalDefName).ToString())];

        return ordered.Count == 0 ? null : new PresetLoadChoice(ordered, target, bucket, list);
    }

    private PresetLoadChoice(List<KindPreset> kinds, ThingDef target, RuleBucket? bucket, SpecialListKind? list)
    {
        List<List<RuleBucket>> bucketsOf = [];

        for (var i = 0; i < kinds.Count; i++)
        {
            var name = kinds[i].AnimalDefName;

            if (list is { } ofList)
            {
                // A special list's window: the kind's list of this type is the source, its rules stand under the name;
                // a kind without rules in the list stands by the mark of an empty list.
                var rules = GetList(kinds[i], ofList);
                var kindRow = new PresetLoadRow(rules.Count == 0 ? ASMKeys.LoadSourceEmptyList.Translate(GetKindLabel(name)) : GetKindLabel(name),
                    GetSpecialRuleRows(rules, target));
                this.kinds.Add(kindRow);
                kindNames.Add(name);
                sources[kindRow] = new PresetLoadSource { KindDefName = name };
                kindRow.IsChoosable = true;
                kindRow.IsFoldable = rules.Count > 0;
                bucketsOf.Add([]);
                continue;
            }

            List<RuleBucket> buckets = bucket == null ? [] : [.. KindPrioritySettings.GetBuckets(GenDefDatabase.GetDef(typeof(ThingDef), name, false) as ThingDef)];
            var kindRow2 = new PresetLoadRow(bucket == null ? GetKindLabel(name) : ASMKeys.LoadSourceKindBuckets.Translate(GetKindLabel(name), buckets.Count(option => kinds[i].Priorities.GetBucket(option).Count > 0)),
                [.. buckets.Select(option => GetBucketRow(kinds[i], option, target, bucket))]);
            this.kinds.Add(kindRow2);
            kindNames.Add(name);
            bucketsOf.Add(buckets);

            if (bucket == null)
            {
                sources[kindRow2] = new PresetLoadSource { KindDefName = name };
                kindRow2.IsChoosable = true;
                continue;
            }

            kindRow2.IsFoldable = true;

            for (var j = 0; j < buckets.Count; j++)
            {
                kindRow2.Rows[j].Depth = 1;
                sources[kindRow2.Rows[j]] = new PresetLoadSource { KindDefName = name, Bucket = buckets[j] };
                kindRow2.Rows[j].IsChoosable = true;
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

    /// <summary>Folds or unfolds a kind's row — what a click on its name does. A row without rows under it changes nothing.</summary>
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

    // The rows as the list shows them: each kind, then — where the kind stands open — its buckets with their rules under them.
    private void RefreshRows()
    {
        rows.Clear();

        foreach (var kind in kinds)
        {
            rows.Add(kind);

            if (kind.IsExpanded)
            {
                foreach (var row in kind.Rows)
                {
                    rows.Add(row);
                    rows.AddRange(row.Rows);
                }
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

    // Whether the kind's slice has at least one rule in a bucket of the window's type: the question about a preset
    // with nothing to take from it is not asked at all (the rule «Подтверждение загрузки пресета»).
    private static bool Fits(KindPreset slice, ThingDef target, RuleBucket bucket) =>
        KindPrioritySettings.GetBuckets(target).Any(option => slice.Priorities.GetBucket(option).Count > 0);

    // A bucket's row: its title by the target's naming — of an empty list by the mark of an empty list —, and the
    // rules of the bucket's list under it, muted where the rule would not load into the window's own bucket.
    private static PresetLoadRow GetBucketRow(KindPreset slice, RuleBucket option, ThingDef target, RuleBucket? windowBucket)
    {
        var rules = slice.Priorities.GetBucket(option);
        var title = KindPrioritySettings.GetTitle(target, option);

        return new PresetLoadRow(rules.Count == 0 ? ASMKeys.LoadSourceEmptyList.Translate(title) : title, GetPriorityRuleRows(rules, target, option, windowBucket));
    }

    // The rows of a bucket's rules: every rule of the preset's list by its own name — muted where the rule would not
    // load into the window's own bucket: its def does not resolve, it does not fit that bucket, it cannot work for
    // the kind's animals — the same filters leave it out of the list on the load (KindPrioritySettings.FromPreset).
    private static List<PresetLoadRow> GetPriorityRuleRows(List<BasePriorityRulePreset> rules, ThingDef target, RuleBucket option, RuleBucket? windowBucket) =>
        [.. rules.Select(preset => preset.ToSetting()).Select(rule => new PresetLoadRow(rule.Label)
        {
            Depth = 2,
            IsMuted = windowBucket is not { } window || rule.HasNullDef || !rule.IsSuitableFor(window) || !rule.WorksForKind(target)
        })];

    // The rows of a special list's rules: every rule of the preset's list by its own name — the mod's lists hold the
    // condition rules, whose label the row shows —, muted where the rule would not load into the window's target: its
    // def does not resolve, it cannot work for the kind's animals (the same filters leave it out of the list on the
    // load, SpecialRulesSet.FromPreset).
    private static List<PresetLoadRow> GetSpecialRuleRows(List<BaseSpecialRulePreset> rules, ThingDef target) =>
        [.. rules.Select(preset => preset.ToRule()).OfType<ConditionSpecialRule>().Select(rule => new PresetLoadRow(rule.Label)
        {
            Depth = 1,
            IsMuted = rule.HasNullDef || !rule.WorksForKind(target)
        })];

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
