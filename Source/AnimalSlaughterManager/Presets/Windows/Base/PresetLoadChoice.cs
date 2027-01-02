using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The choice of what a Load takes from a preset (the rule «Выбор источника загрузки»): the list the question shows
/// under its text and the source the list adds up to, by the window the question is asked in. The list is built from
/// the preset as it was read; every kind of the preset stands in it by name with every list of its own set under its
/// name — an empty list too, by its mark —, and the rules of every list under its row, so the window shows what each
/// list holds; a rule that does not fit where it loads stands muted: it is in the preset's list and will not load (the
/// same filters leave it out on the load). In the window of a kind the kind is chosen by the radio and the kind's
/// lists by checkboxes, all on at the asking and at every switch of the kind; in the window of all settings the kinds
/// and their lists are chosen by checkboxes, all on at the asking; in a list's window one bucket of a kind's slice is
/// chosen by the radio, and a preset of the window's own scope stands as its list's title with the rules under it; in
/// a special list's window the kind is chosen by the radio with the rules of its list under the name, and a preset of
/// the window's own scope or of a kind stands as the list's title with the preset's rules under it. In the window of a
/// kind the rules are muted and the lists titled by the kind of the window — the target —, whatever kind of the preset
/// is chosen; a chosen kind with another set of lists than the target's (a kind without sexes against one with) has
/// its lists shown without checkboxes, muted, under a name that says so: the load leaves the target's lists as they
/// are and takes the slice's preferences and special lists. An empty list is
/// offered all the same: choosing it and loading clears the target's list. A list switched off is left as it is. A
/// slice without a kind's name — a hand-made or damaged file — is skipped; a kind the game does not know is shown
/// under its defName and its slice loads. None — there is no choice (null): nothing to read, or no kind with a name.
/// </summary>
public sealed class PresetLoadChoice
{
    /// <summary>With this many kinds or fewer every kind's row stands open when the question opens; with more — the
    /// chosen kind's row only (the window of a kind), or the first kind's row (the window of all settings and a list's
    /// window without a chosen kind), the count in their names telling what they hold.</summary>
    private const int FewKinds = 4;

    /// <summary>The window the question is asked in: what its list chooses by.</summary>
    private enum Mode
    {
        /// <summary>The window of a kind: the kind by the radio, under the chosen kind its lists by checkboxes.</summary>
        KindChecks,

        /// <summary>The window of all settings: the kinds by checkboxes, under each its lists by checkboxes.</summary>
        AllChecks,

        /// <summary>A list's window: one bucket of a kind's slice by the radio.</summary>
        Bucket,

        /// <summary>A special list's window: the kind by the radio, the rules of its list under the name.</summary>
        SpecialList,

        /// <summary>A list's window or a special list's window and a preset of its own scope (or of a kind, in a special
        /// list's window): the list's title with the preset's rules under it.</summary>
        OwnList,
    }

    private readonly Mode mode;

    // The kinds the list shows, in the order of the list, their defNames and their buckets in the order of the list.
    private readonly List<PresetLoadRow> kinds = [];
    private readonly List<string> kindNames = [];
    private readonly List<List<RuleBucket>> bucketsOf = [];

    // The rows as the list shows them: each kind, then — where the kind stands open — its lists with their rules.
    private readonly List<PresetLoadRow> rows = [];

    // What each row with a button adds up to.
    private readonly Dictionary<PresetLoadRow, PresetLoadSource> sources = [];

    // In the window of a kind, per kind of the list: whether its lists are the target's own set and so are taken by
    // their checkboxes (true) or another set, shown without checkboxes and left alone by the load (false).
    private readonly List<bool> listsTaken = [];

    /// <summary>The kind rows in the order of the list; each holds the list rows under it — a list its rules; in a
    /// special list's window the rules of the kind's list stand under its name.</summary>
    public IReadOnlyList<PresetLoadRow> Kinds => kinds;

    /// <summary>The rows in the order the list shows them — the folded kinds' rows under them are not among them.</summary>
    public IReadOnlyList<PresetLoadRow> Rows => rows;

    /// <summary>The row whose radio is on; a choice with a radio always has one. Null where the list chooses by
    /// checkboxes only (the window of all settings); in a list's window with a preset of its own scope the title row
    /// stands here without a radio — the list is shown, and «Load» takes the preset whole.</summary>
    public PresetLoadRow? Chosen { get; private set; }

    /// <summary>What the Load takes: in a list's window the chosen bucket of the chosen kind's slice; in the window of
    /// a kind the chosen kind with the lists switched on under it; in the window of all settings every kind switched on
    /// with the lists switched on under it; nothing special in a special list's window beyond the chosen kind.</summary>
    public PresetLoadSource Source
    {
        get
        {
            if (mode == Mode.AllChecks)
            {
                var lists = new Dictionary<string, IReadOnlyCollection<RuleBucket>>();

                for (var i = 0; i < kinds.Count; i++)
                {
                    if (kinds[i].IsChecked)
                    {
                        lists[kindNames[i]] = GetCheckedLists(i);
                    }
                }

                return new PresetLoadSource { ListsOfKinds = lists };
            }

            if (Chosen is not { } chosen || !sources.TryGetValue(chosen, out var source))
            {
                return new PresetLoadSource();
            }

            return new PresetLoadSource { KindDefName = source.KindDefName, Bucket = source.Bucket, Buckets = mode == Mode.KindChecks ? GetCheckedLists(kinds.IndexOf(chosen)) : null };
        }
    }

    /// <summary>The rules of a special list preset — of the window's own scope, or of a kind in a special list's
    /// window — under the list's title: what the preset holds, for the player to see before the load, muted where a rule
    /// would not load for the kind of the window. Nothing is chosen here — «Load» takes the preset whole, an empty list
    /// clearing the target's. Null: nothing to read.</summary>
    public static PresetLoadChoice? ForOwnSpecialList(SpecialListPreset? preset, ThingDef target) // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
    {
        if (preset is null)
        {
            return null;
        }

        return ForOwnList(GetListTitle(preset.List), GetSpecialRuleRows(preset.Rules, target));
    }

    // The list's own name as the title of its preset in a question: «Protect from slaughter» or «Force slaughter».
    private static TaggedString GetListTitle(SpecialListKind list) =>
        (list == SpecialListKind.Protect ? ASMKeys.KeepTraits : ASMKeys.ForceCullTraits).Translate();

    // A preset shown as the title of its list with its rules under them, one step in — there is no list's row between.
    private static PresetLoadChoice ForOwnList(TaggedString title, List<PresetLoadRow> rules) // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
    {
        var choice = new PresetLoadChoice(Mode.OwnList);

        foreach (var rule in rules)
        {
            rule.Depth = 1;
        }

        var header = new PresetLoadRow(title, rules) { IsFoldable = true, IsExpanded = true };

        choice.kinds.Add(header);
        choice.kindNames.Add(string.Empty);
        choice.bucketsOf.Add([]);
        choice.listsTaken.Add(true);
        choice.sources[header] = new PresetLoadSource();
        choice.Chosen = header;
        choice.RefreshRows();

        return choice;
    }

    /// <summary>The kind whose settings a kind's window loads from a Kind preset: the preset's kind by name with every
    /// list of its own set under it, all on. Null: nothing to read, or the kind has no name.</summary>
    public static PresetLoadChoice? ForKind(KindPreset? preset, ThingDef target) => // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
        preset is null ? null : ForKinds([preset], target, Mode.KindChecks);

    /// <summary>The kind whose settings a kind's window loads from an All-scope preset: every kind of the preset by name,
    /// the target's own chosen by default, with every list of its own set under the chosen kind, all on. Null: nothing to
    /// read, or no kind with a name.</summary>
    public static PresetLoadChoice? ForKind(AllKindsPreset? preset, ThingDef target) =>
        preset is null ? null : ForKinds(preset.Kinds, target, Mode.KindChecks);

    /// <summary>The kinds the window of all settings loads from an All-scope preset: every kind of the preset by name —
    /// with the count of its non-empty lists —, switched on, with every list of its own set under it, switched on.
    /// Null: nothing to read, or no kind with a name.</summary>
    public static PresetLoadChoice? ForAll(AllKindsPreset? preset) => // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
        preset is null ? null : ForKinds(preset.Kinds, null, Mode.AllChecks);

    /// <summary>The kind whose list of the window's type a special list's window loads from an All-scope preset: every kind
    /// of the preset by name — the rules of its list under the name, an empty list by its mark; a preset without a single
    /// non-empty list of this type is asked all the same — its empty lists are offered, and the load of one clears the
    /// target's list. Null: nothing to read, or no kind with a name — the question about such a preset is not asked at
    /// all.</summary>
    public static PresetLoadChoice? ForSpecialList(AllKindsPreset? preset, ThingDef target, SpecialListKind list) => // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
        preset is null ? null : ForKinds(preset.Kinds, target, Mode.SpecialList, list: list);

    /// <summary>The kind and the bucket of its slice a list window loads from an All-scope preset: every kind of the
    /// preset by name with the count of its non-empty lists, every list of its own set under its name — an empty list
    /// too, by its mark —, and the rules of every list under its row. A preset without a single non-empty list is asked
    /// all the same: its empty lists are offered, and the load of one clears the target's list. Null: nothing to read,
    /// or no kind with a name.</summary>
    public static PresetLoadChoice? ForPriorityList(AllKindsPreset? preset, ThingDef target, RuleBucket bucket) => // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
        preset is null ? null : ForKinds(preset.Kinds, target, Mode.Bucket, bucket: bucket);

    /// <summary>The buckets of the kind's slice a list window loads from a Kind-scope preset, under the kind's name with
    /// the count of its non-empty lists: the kind's own lists, an empty one too, by its mark, and the rules of every
    /// list under its row; a preset without a single non-empty list is asked all the same (ForPriorityList). Null:
    /// nothing to read, or the kind has no name.</summary>
    public static PresetLoadChoice? ForPriorityListOfKind(KindPreset? preset, ThingDef target, RuleBucket bucket) =>
        preset is null ? null : ForKinds([preset], target, Mode.Bucket, bucket: bucket);

    /// <summary>The rules of a list preset of the window's own scope, under the title of the list it was saved as: what
    /// the preset holds, for the player to see before the load. Nothing is chosen here — «Load» takes the preset whole
    /// (the rules load into the window's bucket, muted where they would not load). Null: nothing to read.</summary>
    public static PresetLoadChoice? ForOwnList(PriorityListPreset? preset, ThingDef target, RuleBucket bucket, RuleBucket? savedAs, ThingDef? ofKind) // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
    {
        if (preset is null)
        {
            return null;
        }

        return ForOwnList(KindPrioritySettings.GetTitle(ofKind, savedAs ?? bucket), GetPriorityRuleRows(preset.Rules, target, bucket, bucket));
    }

    // The choice over the kinds that name a kind, by name: the list of their rows; null when there is none. A slice
    // without a kind's name — an All preset of a hand-made or damaged file — is skipped, as the applying of an All preset
    // as a whole (SlaughterSettings.FromPreset) skips a kind the game does not know: it has no name to show and no slice
    // to read. A kind the game does not know is not skipped here: it is shown under its defName and its slice loads.
    private static PresetLoadChoice? ForKinds(IEnumerable<KindPreset> kinds, ThingDef? target, Mode mode, RuleBucket? bucket = null, SpecialListKind? list = null) // naming-check: ok фабрика выбора по образцу ConditionSpecialRule.For: имя говорит, для чего выбор, а не что он читает
    {
        List<KindPreset> ordered = [.. kinds.Where(slice => HasKindName(slice.AnimalDefName)).OrderBy(kind => GetKindLabel(kind.AnimalDefName).ToString())];

        return ordered.Count == 0 ? null : new PresetLoadChoice(ordered, target, mode, bucket, list);
    }

    private PresetLoadChoice(Mode mode)
    {
        this.mode = mode;
    }

    private PresetLoadChoice(List<KindPreset> kinds, ThingDef? target, Mode mode, RuleBucket? bucket, SpecialListKind? list)
    {
        this.mode = mode;

        for (var i = 0; i < kinds.Count; i++)
        {
            var name = kinds[i].AnimalDefName;
            var def = GenDefDatabase.GetDef(typeof(ThingDef), name, false) as ThingDef;

            if (list is { } ofList)
            {
                // A special list's window: the kind's list of this type is the source, its rules stand under the name;
                // a kind without rules in the list stands by the mark of an empty list.
                var rules = GetList(kinds[i], ofList);
                var kindRow = new PresetLoadRow(rules.Count == 0 ? ASMKeys.LoadSourceEmptyList.Translate(GetKindLabel(name)) : GetKindLabel(name),
                    GetSpecialRuleRows(rules, target!));
                this.kinds.Add(kindRow);
                kindNames.Add(name);
                sources[kindRow] = new PresetLoadSource { KindDefName = name };
                kindRow.IsChoosable = true;
                kindRow.IsFoldable = rules.Count > 0;
                bucketsOf.Add([]);
                listsTaken.Add(true);
                continue;
            }

            // The kind's own lists, in the order of the list: the four of a kind with sexes, the two of a kind without.
            List<RuleBucket> buckets = [.. KindPrioritySettings.GetBuckets(def)];

            // In the window of a kind a chosen kind with another set of lists than the target's (a kind without sexes
            // against one with, or the other way) has nothing to take by checkbox: its lists are shown as they are —
            // under a name that says they stay as they are —, without checkboxes and muted, and the load leaves the
            // target's lists alone. The other kinds' lists are the target's own set, titled and muted by the target.
            var taken = mode != Mode.KindChecks || KindSexHelper.IsSexless(def) == KindSexHelper.IsSexless(target);
            var listsTarget = mode == Mode.AllChecks ? def : taken ? target : def;

            // In a list's window and in the window of all settings the kind's name carries the count of its non-empty
            // lists: the row folds, and the count tells what it holds while folded. A rule loads into the window's bucket
            // in a list's window and is muted where it would not load there; in the other windows it loads into its own
            // bucket of its own kind and is muted where it would not load there — for the target's animals in the window
            // of a kind, whoever the preset's kind is.
            var kindRow2 = new PresetLoadRow(mode is Mode.Bucket or Mode.AllChecks ? ASMKeys.LoadSourceKindBuckets.Translate(GetKindLabel(name), buckets.Count(option => kinds[i].Priorities.GetBucket(option).Count > 0))
                    : taken ? GetKindLabel(name) : ASMKeys.LoadSourceListsKept.Translate(GetKindLabel(name)),
                [.. buckets.Select(option => GetBucketRow(kinds[i], option, listsTarget, taken ? (mode == Mode.Bucket ? bucket : option) : null))]);
            this.kinds.Add(kindRow2);
            kindNames.Add(name);
            bucketsOf.Add(buckets);
            this.listsTaken.Add(taken);

            foreach (var listRow in kindRow2.Rows)
            {
                listRow.Depth = 1;

                if (!taken)
                {
                    listRow.IsMuted = true;
                }
            }

            switch (mode)
            {
                case Mode.Bucket:
                    kindRow2.IsFoldable = true;

                    for (var j = 0; j < buckets.Count; j++)
                    {
                        sources[kindRow2.Rows[j]] = new PresetLoadSource { KindDefName = name, Bucket = buckets[j] };
                        kindRow2.Rows[j].IsChoosable = true;
                    }

                    break;

                case Mode.KindChecks:
                    kindRow2.IsChoosable = true;
                    sources[kindRow2] = new PresetLoadSource { KindDefName = name };

                    if (taken)
                    {
                        SetListsOn(kindRow2);
                    }

                    break;

                case Mode.AllChecks:
                    kindRow2.IsCheckable = true;
                    kindRow2.IsChecked = true;
                    kindRow2.IsFoldable = true;
                    SetListsOn(kindRow2);
                    break;
            }
        }

        // The chosen kind's row: the target's own kind when the list has it, the first otherwise. In a list's window the
        // chosen row under it — the window's own bucket while the kind holds rules in it, the kind's first list with rules
        // otherwise, and the first row with rules of the whole list where the kind's lists are empty — the load of an empty
        // row would clear the target's list, so an empty row stands on only when nothing in the preset has rules. In a
        // special list's window the current kind's list of this type is empty — the first kind with rules in the list
        // stands on while there is one; where nothing in the preset has rules, the current kind stands on all the same —
        // its empty list is offered, and the load of it clears the target's list — a preset without a single
        // non-empty list of this type is asked here as in a list's window.
        var chosenKindIndex = GetDefaultKindIndex(kindNames, target);
        var chosenKind = this.kinds[chosenKindIndex];
        var chosenRow = chosenKind;

        if (bucket is { } own)
        {
            var kindIndex = chosenKindIndex;
            var bucketIndex = GetDefaultBucketIndex(kinds[chosenKindIndex], bucketsOf[chosenKindIndex], own);

            if (kinds[kindIndex].Priorities.GetBucket(bucketsOf[kindIndex][bucketIndex]).Count == 0)
            {
                for (var i = 0; i < bucketsOf.Count; i++)
                {
                    var withRules = bucketsOf[i].FindIndex(option => kinds[i].Priorities.GetBucket(option).Count > 0);

                    if (withRules >= 0)
                    {
                        kindIndex = i;
                        bucketIndex = withRules;
                        break;
                    }
                }
            }

            chosenRow = this.kinds[kindIndex].Rows[bucketIndex];
            chosenKind = this.kinds[kindIndex];
        }
        else if (list is { } ofList && GetList(kinds[chosenKindIndex], ofList).Count == 0)
        {
            for (var i = 0; i < kinds.Count; i++)
            {
                if (GetList(kinds[i], ofList).Count > 0)
                {
                    chosenKind = chosenRow = this.kinds[i];
                    break;
                }
            }
        }

        Chosen = mode == Mode.AllChecks ? null : chosenRow;

        if (Chosen is { } on)
        {
            on.IsChosen = true;
        }

        foreach (var kind in this.kinds)
        {
            kind.IsExpanded = mode == Mode.KindChecks ? kind == chosenKind : this.kinds.Count <= FewKinds || kind == chosenKind;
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

    /// <summary>Chooses the row — what its radio does. A row without a radio, or the row already chosen, changes nothing.
    /// In the window of a kind a new kind stands open under its name with every list of it switched on, the other kinds
    /// folded.</summary>
    public void Select(PresetLoadRow row)
    {
        if (!row.IsChoosable || row == Chosen)
        {
            return;
        }

        Chosen!.IsChosen = false;
        Chosen = row;
        row.IsChosen = true;

        if (mode == Mode.KindChecks && kinds.Contains(row))
        {
            foreach (var kind in kinds)
            {
                kind.IsExpanded = kind == row;

                // The lists of a kind with another set than the target's have no checkboxes to switch on.
                if (listsTaken[kinds.IndexOf(kind)])
                {
                    SetListsOn(kind);
                }
            }

            RefreshRows();
        }
    }

    /// <summary>Switches the row's checkbox — what a press on it does. A row without a checkbox changes nothing. A kind's
    /// row of the window of all settings switches its lists with it: off — every list under it is off, on again — every
    /// list under it is on again.</summary>
    public void ToggleCheck(PresetLoadRow row)
    {
        if (!row.IsCheckable)
        {
            return;
        }

        if (kinds.Contains(row))
        {
            SetListsOn(row, !row.IsChecked);
            row.IsChecked = !row.IsChecked;
            return;
        }

        row.IsChecked = !row.IsChecked;
    }

    // Every list of the kind on (or as given).
    private static void SetListsOn(PresetLoadRow kind, bool on = true)
    {
        foreach (var list in kind.Rows)
        {
            list.IsCheckable = true;
            list.IsChecked = on;
        }
    }

    // The lists of the kind switched on, in the order of the list; none where the kind's lists are not the target's set.
    private IReadOnlyCollection<RuleBucket> GetCheckedLists(int kindIndex)
    {
        List<RuleBucket> on = [];

        if (!listsTaken[kindIndex])
        {
            return on;
        }

        for (var j = 0; j < kinds[kindIndex].Rows.Count; j++)
        {
            if (kinds[kindIndex].Rows[j].IsChecked)
            {
                on.Add(bucketsOf[kindIndex][j]);
            }
        }

        return on;
    }

    // The rows as the list shows them: each kind, then — where the kind stands open — its lists with their rules under them.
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
    private static int GetDefaultKindIndex(List<string> kindNames, ThingDef? target)
    {
        var own = target is null ? -1 : kindNames.IndexOf(target.defName);

        return own >= 0 ? own : 0;
    }

    // The window's own bucket while the kind holds rules in it, the kind's first bucket with rules otherwise — the
    // own bucket, or the first, where the kind's lists are empty (an empty row stands on only then).
    private static int GetDefaultBucketIndex(KindPreset kind, List<RuleBucket> buckets, RuleBucket bucket)
    {
        var ownBucket = buckets.IndexOf(bucket);

        if (ownBucket >= 0 && kind.Priorities.GetBucket(bucket).Count > 0)
        {
            return ownBucket;
        }

        var firstWithRules = buckets.FindIndex(option => kind.Priorities.GetBucket(option).Count > 0);

        return firstWithRules >= 0 ? firstWithRules : ownBucket >= 0 ? ownBucket : 0;
    }

    // A list's row: its title by the target's naming — of an empty list by the mark of an empty list —, and the
    // rules of the list under it, muted where the rule would not load where the row's list loads.
    private static PresetLoadRow GetBucketRow(KindPreset slice, RuleBucket option, ThingDef? target, RuleBucket? windowBucket)
    {
        var rules = slice.Priorities.GetBucket(option);
        var title = KindPrioritySettings.GetTitle(target, option);

        return new PresetLoadRow(rules.Count == 0 ? ASMKeys.LoadSourceEmptyList.Translate(title) : title, GetPriorityRuleRows(rules, target, option, windowBucket));
    }

    // The rows of a list's rules: every rule of the preset's list by its own name — muted where the rule would not load
    // where the row's list loads: its def does not resolve, it does not fit that bucket, it cannot work for the kind's
    // animals — the same filters leave it out of the list on the load (KindPrioritySettings.FromPreset); muted all the
    // same where the row's list is not loaded at all (no window bucket: the lists of a kind with another set).
    private static List<PresetLoadRow> GetPriorityRuleRows(List<BasePriorityRulePreset> rules, ThingDef? target, RuleBucket option, RuleBucket? windowBucket) =>
        [.. rules.Select(preset => preset.ToSetting()).Select(rule => new PresetLoadRow(rule.Label)
        {
            Depth = 2,
            IsMuted = windowBucket is not { } window || rule.HasNullDef || !rule.IsSuitableFor(window) || !rule.WorksForKind(target)
        })];

    // The rows of a special list's rules: every rule of the preset's list by its own name — the mod's condition rules
    // by the label of their condition, a rule of a foreign integration by the name of its type (the window cannot read
    // its condition) —, muted where the rule would not load into the window's target: its def does not resolve, it
    // cannot work for the kind's animals (the same filters leave it out of the list on the load, SpecialRulesSet.FromPreset).
    private static List<PresetLoadRow> GetSpecialRuleRows(List<BaseSpecialRulePreset> rules, ThingDef target) =>
        [.. rules.Select(preset => preset.ToRule()).Select(rule => new PresetLoadRow(rule is ConditionSpecialRule condition ? condition.Label : rule.GetType().Name)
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
