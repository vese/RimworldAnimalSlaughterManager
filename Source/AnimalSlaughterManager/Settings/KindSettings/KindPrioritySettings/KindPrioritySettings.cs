using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

public class KindPrioritySettings : IPresettable<PrioritySettingsPreset>
{
    private const int currentDataVersion = 1;

    // New instances start at the current version; loading an old save overwrites it with the saved one.
    private int dataVersion = currentDataVersion;

    // Per-bucket ordered priority rule lists (top = keep, bottom = cull): the four of a kind with sexes and the two of
    // a kind without. A kind uses its own alone (GetBuckets); its other lists stay empty.
    public Dictionary<RuleBucket, PriorityRuleSet> ruleSets = new()
    {
        [RuleBucket.AdultMale] = new(),
        [RuleBucket.YoungMale] = new(),
        [RuleBucket.AdultFemale] = new(),
        [RuleBucket.YoungFemale] = new(),
        [RuleBucket.AdultSexless] = new(),
        [RuleBucket.YoungSexless] = new()
    };

    public static readonly Dictionary<RuleBucket, string> ruleSetsNames = new()
    {
        [RuleBucket.AdultMale] = ASMKeys.AdultMales,
        [RuleBucket.YoungMale] = ASMKeys.YoungMales,
        [RuleBucket.AdultFemale] = ASMKeys.AdultFemales,
        [RuleBucket.YoungFemale] = ASMKeys.YoungFemales,
        [RuleBucket.AdultSexless] = ASMKeys.AdultSexless,
        [RuleBucket.YoungSexless] = ASMKeys.YoungSexless
    };

    // The buckets of a kind with sexes, in the settings' order; then those of a kind without — its own, not the females'.
    public static readonly List<RuleBucket> keys =
    [
        RuleBucket.AdultMale,
        RuleBucket.YoungMale,
        RuleBucket.AdultFemale,
        RuleBucket.YoungFemale
    ];

    public static readonly List<RuleBucket> sexlessKeys =
    [
        RuleBucket.AdultSexless,
        RuleBucket.YoungSexless
    ];

    private static readonly List<RuleBucket> everyKeys = [.. keys, .. sexlessKeys];

    // True after reading a save written before a kind without sexes had lists of its own: no dataVersion, or no node of
    // either of the kind's two lists. Asked when the lists are brought to the kind (FitBuckets) — a second pass finds
    // the females' lists empty and moves nothing.
    private bool loadedBeforeSexlessBuckets;

    /// <summary>
    /// The kind's general priority list: a row per rule of every list of the kind, in the order the player dragged
    /// them to; the total limit ranks by it once the order is set (GeneralPriorityList).
    /// </summary>
    public GeneralPriorityList general = new();

    /// <summary>True while the player has set the order of the general priority list and the kind still has rules: the total limit ranks by it.</summary>
    public bool HasGeneralOrder { get { general.Sync(this); return general.IsCustomized; } }

    /// <summary>
    /// The map these settings belong to, when they are a map's: handed down by the kind's settings
    /// (KindSettings.HandDownMap);
    /// a list moved or dropped after a save is read is named in the log with it (LogHelper).
    /// </summary>
    public Map? map;

    /// <summary>
    /// The buckets a kind's age settings and rule lists are split by, in the settings' order: the four of a kind with
    /// sexes, a kind without sexes has its two — and with no kind given, all six.
    /// </summary>
    public static IReadOnlyList<RuleBucket> GetBuckets(ThingDef? kind) =>
        kind == null ? everyKeys : KindSexHelper.IsSexless(kind) ? sexlessKeys : keys;

    /// <summary>
    /// The bucket's title as a kind's window shows it: by sex and age; to a kind without sexes its two buckets are
    /// titled by age alone.
    /// </summary>
    public static TaggedString GetTitle(ThingDef? kind, RuleBucket bucket) =>
        KindSexHelper.IsSexless(kind) && RuleBuckets.IsSexless(bucket)
            ? (RuleBuckets.IsAdult(bucket) ? ASMKeys.Adults.Translate() : ASMKeys.Young.Translate())
            : ruleSetsNames[bucket].Translate();

    /// <summary>Number of rules with validation problems, across the kind's buckets — every bucket with no kind given.</summary>
    // A loop, not Sum: the alert on rule problems asks this for every kind of every map at each of its asks — a whole alert cycle
    // and every frame of a hover — and a lambda would allocate its closure, delegate and enumerator each time.
    public int CountProblems(ThingDef? kind = null)
    {
        var buckets = GetBuckets(kind);
        var count = 0;

        for (var i = 0; i < buckets.Count; i++)
        {
            count += ruleSets[buckets[i]].GetProblemCount(kind);
        }

        return count;
    }

    /// <summary>The problem counts bucket by bucket, as the kind's window names the buckets; null without problems.</summary>
    public string? GetProblemsCountsMessage(ThingDef? animalDef = null)
    {
        var messages = GetBuckets(animalDef)
            .Select(bucket => (Bucket: bucket, ProblemsCount: ruleSets[bucket].GetProblemCount(animalDef)))
            .Where(x => x.ProblemsCount > 0)
            .Select(x => $"{GetTitle(animalDef, x.Bucket)} ({x.ProblemsCount})")
            .ToList();
        return messages.Count > 0 ? string.Join(", ", messages) : null;
    }

    public List<BasePriorityRule> Get(RuleBucket bucket) => ruleSets[bucket].rules;

    public bool HasRules => ruleSets.Values.Any(x => x.HasRules);

    /// <param name="kind">The kind whose list it is — the rule groups whose closure depends on the kind's animals
    /// get it; without a kind such a group closes by its kindless model.</param>
    public List<List<string>> Validate(RuleBucket bucket, ThingDef? kind = null) => ruleSets[bucket].Validate(kind);

    public void Add(RuleBucket bucket, BasePriorityRule rule) => ruleSets[bucket].Add(rule);

    /// <summary>Opens the add-rule menu of one bucket: the options come from every registered
    /// IRuleOptionsSource, each applying its rule through Add.</summary>
    public void OpenAddRuleMenu(RuleBucket bucket, ThingDef animalDef)
    {
        var options = new List<FloatMenuOption>();

        foreach (var source in ServiceRegistry.GetServices<IRuleOptionsSource>())
        {
            source.AddRuleOptions(options, bucket, animalDef, rule => Add(bucket, rule));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    public void RemoveAt(RuleBucket bucket, int index) => ruleSets[bucket].RemoveAt(index);

    public void CopyAt(RuleBucket bucket, int index) => ruleSets[bucket].CopyAt(index);

    public void ChangeVariant(RuleBucket bucket, int index) => ruleSets[bucket].ChangeVariant(index);

    public void Move(RuleBucket bucket, int from, int to) => ruleSets[bucket].Move(from, to);

    public void ReplaceAll(RuleBucket bucket, List<BasePriorityRule> replacement) => ruleSets[bucket].ReplaceAll(replacement);

    /// <summary>
    /// Another list's rules, copied, in place of the bucket's own: a copy of each that belongs in the bucket's
    /// list (BasePriorityRule.IsSuitableFor, the add menu's own answer) and can work for the kind's animals
    /// (BasePriorityRule.WorksForKind) — the pregnancy rule copied out of the adult females' list is left out of
    /// every other list here, as it is left out of a preset. Of the bucket a rule is answered without a kind;
    /// of the kind nothing is left out without one.
    /// </summary>
    public void Paste(RuleBucket bucket, List<BasePriorityRule> copied, ThingDef? kind = null) =>
        ruleSets[bucket].ReplaceAll([.. copied.Select(c => c.Clone()).Where(r => r.IsSuitableFor(bucket) && r.WorksForKind(kind))]);

    public void Clear(RuleBucket bucket) => ruleSets[bucket].Clear();

    /// <summary>
    /// Brings the six lists to the kind's buckets once the save is read. The post-load passes come in no order the
    /// settings can rely on, and a save that lacks a list's node leaves the list null (Scribe_Collections), so every
    /// list is made a list here first. A save written before a kind without sexes had lists of its own kept the kind's
    /// lists in the females' nodes — they were the kind's working lists, and become its own. What is left in a bucket
    /// that is not the kind's — the males' lists of a kind without sexes, the sexless ones of a kind with sexes — is
    /// dropped. Each list that moved or had to go is named in the log, the map these settings belong to first
    /// (LogHelper).
    /// </summary>
    public void FitBuckets(ThingDef kind)
    {
        foreach (var ruleSet in ruleSets.Values)
        {
            ruleSet.AfterLoad();
        }

        if (loadedBeforeSexlessBuckets && KindSexHelper.IsSexless(kind))
        {
            foreach (var (own, females) in RuleBuckets.SexlessWithFemales)
            {
                var count = ruleSets[females].rules.Count;

                if (count > 0)
                {
                    ruleSets[own].rules = ruleSets[females].rules;
                    ruleSets[females].rules = [];
                    LogHelper.Message(map, $"{kind.LabelCap}: {count} {(count == 1 ? "priority rule" : "priority rules")} of the {GetTitle(null, females)} list {(count == 1 ? "is" : "are")} now the kind's own — the save was written before a kind without sexes had lists of its own.");
                }
            }
        }

        foreach (var bucket in everyKeys.Except(GetBuckets(kind)))
        {
            var count = ruleSets[bucket].rules.Count;

            if (count > 0)
            {
                ruleSets[bucket].Clear();
                LogHelper.Message(map, $"{kind.LabelCap}: {count} {(count == 1 ? "priority rule" : "priority rules")} of the {GetTitle(null, bucket)} list dropped after loading — the kind {(KindSexHelper.IsSexless(kind) ? "has no sexes" : "has sexes")}.");
            }
        }
    }

    public void Reset()
    {
        foreach (var ruleSet in ruleSets.Values)
        {
            ruleSet.Reset();
        }

        general.Reset();
    }

    /// <summary>A preset with no kind given fills every bucket.</summary>
    public void FromPreset(PrioritySettingsPreset preset) => FromPreset(preset, null);

    /// <summary>The kind's buckets from the preset, each with the preset's list of it; the kind's other buckets are left alone.</summary>
    public void FromPreset(PrioritySettingsPreset preset, ThingDef? kind)
    {
        foreach (var bucket in GetBuckets(kind))
        {
            FromPreset(preset.GetBucket(bucket), bucket, kind);
        }

        general.FromPreset(this, preset.GeneralPriority, preset.GeneralCustomized);
    }

    /// <summary>
    /// One bucket's rules from a list preset: only the entries that belong in the bucket — the pregnancy rule
    /// in the adult females' list alone, whatever list's preset it came in (BasePriorityRule.IsSuitableFor, the
    /// add menu's own answer) —, whose def resolved, as on save load, and that can work for the kind's animals
    /// (BasePriorityRule.WorksForKind). Of the bucket a rule is answered without a kind; of the kind nothing
    /// is left out without one.
    /// </summary>
    public void FromPreset(List<BasePriorityRulePreset> rules, RuleBucket bucket, ThingDef? kind = null) =>
        ruleSets[bucket].ReplaceAll([.. rules.Select(p => p.ToSetting()).Where(r => !r.HasNullDef && r.IsSuitableFor(bucket) && r.WorksForKind(kind))]);

    /// <summary>The preset with no kind given: every bucket.</summary>
    public PrioritySettingsPreset ToPreset() => ToPreset(null);

    /// <summary>The kind's buckets in the preset; its other buckets stay empty there.</summary>
    public PrioritySettingsPreset ToPreset(ThingDef? kind)
    {
        var preset = new PrioritySettingsPreset();

        foreach (var bucket in GetBuckets(kind))
        {
            preset.SetBucket(bucket, ToPreset(bucket));
        }

        general.ToPreset(this, preset, kind);

        return preset;
    }

    /// <summary>One bucket's rules as a list preset.</summary>
    public List<BasePriorityRulePreset> ToPreset(RuleBucket bucket) =>
        [.. Get(bucket).Select(r => r.ToPreset())];

    // The same by the two flags a bucket was named by before RuleBucket. Nothing in the mod calls them: they are kept
    // for the harnesses of the check set, which are written against them and compile against the assembly of every
    // level they run on — a level below has no RuleBucket to offer.

    public List<BasePriorityRule> Get(bool male, bool adult) => Get(RuleBuckets.GetBucket(male, adult));

    public List<List<string>> Validate(bool male, bool adult) => Validate(RuleBuckets.GetBucket(male, adult));

    public void Add(bool male, bool adult, BasePriorityRule rule) => Add(RuleBuckets.GetBucket(male, adult), rule);

    public void OpenAddRuleMenu(bool male, bool adult, ThingDef animalDef) => OpenAddRuleMenu(RuleBuckets.GetBucket(male, adult), animalDef);

    public void Clear(bool male, bool adult) => Clear(RuleBuckets.GetBucket(male, adult));

    public void FromPreset(List<BasePriorityRulePreset> rules, (bool Male, bool Adult) bucket) => FromPreset(rules, RuleBuckets.GetBucket(bucket.Male, bucket.Adult));

    public List<BasePriorityRulePreset> ToPreset((bool Male, bool Adult) bucket) => ToPreset(RuleBuckets.GetBucket(bucket.Male, bucket.Adult));

    public void ExposeData()
    {
        Scribe_Values.Look(ref dataVersion, "dataVersion", 0);

        if (dataVersion == 0)
        {
#pragma warning disable CS0612
            // The v0 save format: the flat priority rule lists of main, read through Legacy.
            foreach (var (bucket, rules) in LegacyKindPriority.ReadRuleSets())
            {
                ruleSets[RuleBuckets.GetBucket(bucket.Male, bucket.Adult)].rules = rules;
            }
#pragma warning restore CS0612
        }
        else if (dataVersion == 1)
        {
            Scribe_Collections.Look(ref ruleSets[RuleBucket.AdultMale].rules, "priorityAdultMale", LookMode.Deep);
            Scribe_Collections.Look(ref ruleSets[RuleBucket.YoungMale].rules, "priorityYoungMale", LookMode.Deep);
            Scribe_Collections.Look(ref ruleSets[RuleBucket.AdultFemale].rules, "priorityAdultFemale", LookMode.Deep);
            Scribe_Collections.Look(ref ruleSets[RuleBucket.YoungFemale].rules, "priorityYoungFemale", LookMode.Deep);
            // A kind without sexes keeps its lists in their own nodes; a kind with sexes leaves them empty.
            Scribe_Collections.Look(ref ruleSets[RuleBucket.AdultSexless].rules, "priorityAdultSexless", LookMode.Deep);
            Scribe_Collections.Look(ref ruleSets[RuleBucket.YoungSexless].rules, "priorityYoungSexless", LookMode.Deep);
        }

        general.ExposeData(this);

        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            loadedBeforeSexlessBuckets = dataVersion == 0 || ruleSets[RuleBucket.AdultSexless].rules is null || ruleSets[RuleBucket.YoungSexless].rules is null;
        }

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            foreach (var ruleSet in ruleSets.Values)
            {
                ruleSet.AfterLoad();
            }

            dataVersion = currentDataVersion;
        }
    }
}
