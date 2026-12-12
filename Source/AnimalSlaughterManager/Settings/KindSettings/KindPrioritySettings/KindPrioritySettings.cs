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

    /// <summary>
    /// The buckets a kind's age settings and rule lists are split by, in the settings' order: the four of a kind with
    /// sexes, a kind without sexes has its two — and with no kind given, all six.
    /// </summary>
    public static IReadOnlyList<RuleBucket> GetBuckets(ThingDef? kind) =>
        kind == null ? everyKeys : KindSex.IsSexless(kind) ? sexlessKeys : keys;

    /// <summary>
    /// The bucket's title as a kind's window shows it: by sex and age; to a kind without sexes its two buckets are
    /// titled by age alone.
    /// </summary>
    public static TaggedString GetTitle(ThingDef? kind, RuleBucket bucket) =>
        KindSex.IsSexless(kind) && RuleBuckets.Sex(bucket) == BucketSex.Sexless
            ? (RuleBuckets.Adult(bucket) ? ASMKeys.Adults.Translate() : ASMKeys.Young.Translate())
            : ruleSetsNames[bucket].Translate();

    /// <summary>Number of rules with validation problems, across the kind's buckets — every bucket with no kind given.</summary>
    public int CountProblems(ThingDef? kind = null) => GetBuckets(kind).Sum(bucket => ruleSets[bucket].ProblemCount);

    /// <summary>The problem counts bucket by bucket, as the kind's window names the buckets; null without problems.</summary>
    public string? GetProblemsCountsMessage(ThingDef? animalDef = null)
    {
        var messages = GetBuckets(animalDef)
            .Select(bucket => (Bucket: bucket, ProblemsCount: ruleSets[bucket].ProblemCount))
            .Where(x => x.ProblemsCount > 0)
            .Select(x => $"{GetTitle(animalDef, x.Bucket)} ({x.ProblemsCount})")
            .ToList();
        return messages.Count > 0 ? string.Join(", ", messages) : null;
    }

    public List<BasePriorityRule> Get(RuleBucket bucket) => ruleSets[bucket].rules;

    public List<BasePriorityRule> Get(bool male, bool adult) => Get(RuleBuckets.Of(male, adult));

    public bool HasRules => ruleSets.Values.Any(x => x.HasRules);

    public List<List<string>> Validate(RuleBucket bucket) => ruleSets[bucket].Validate();

    public List<List<string>> Validate(bool male, bool adult) => Validate(RuleBuckets.Of(male, adult));

    public void Add(RuleBucket bucket, BasePriorityRule rule) => ruleSets[bucket].Add(rule);

    public void Add(bool male, bool adult, BasePriorityRule rule) => Add(RuleBuckets.Of(male, adult), rule);

    /// <summary>Opens the add-rule menu of one bucket: the options come from every registered
    /// IRuleOptionsSource, each applying its rule through Add.</summary>
    public void OpenAddRuleMenu(RuleBucket bucket, ThingDef animalDef)
    {
        var options = new List<FloatMenuOption>();

        foreach (var source in ServiceRegistry.GetServices<IRuleOptionsSource>())
        {
            source.AddRuleOptions(options, RuleBuckets.Sex(bucket) == BucketSex.Male, RuleBuckets.Adult(bucket), animalDef, rule => Add(bucket, rule));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    public void OpenAddRuleMenu(bool male, bool adult, ThingDef animalDef) => OpenAddRuleMenu(RuleBuckets.Of(male, adult), animalDef);

    public void RemoveAt(RuleBucket bucket, int index) => ruleSets[bucket].RemoveAt(index);

    public void RemoveAt(bool male, bool adult, int index) => RemoveAt(RuleBuckets.Of(male, adult), index);

    public void CopyAt(RuleBucket bucket, int index) => ruleSets[bucket].CopyAt(index);

    public void CopyAt(bool male, bool adult, int index) => CopyAt(RuleBuckets.Of(male, adult), index);

    public void ChangeVariant(RuleBucket bucket, int index) => ruleSets[bucket].ChangeVariant(index);

    public void ChangeVariant(bool male, bool adult, int index) => ChangeVariant(RuleBuckets.Of(male, adult), index);

    public void Move(RuleBucket bucket, int from, int to) => ruleSets[bucket].Move(from, to);

    public void Move(bool male, bool adult, int from, int to) => Move(RuleBuckets.Of(male, adult), from, to);

    public void ReplaceAll(RuleBucket bucket, List<BasePriorityRule> replacement) => ruleSets[bucket].ReplaceAll(replacement);

    public void ReplaceAll(bool male, bool adult, List<BasePriorityRule> replacement) => ReplaceAll(RuleBuckets.Of(male, adult), replacement);

    public void Clear(RuleBucket bucket) => ruleSets[bucket].Clear();

    public void Clear(bool male, bool adult) => Clear(RuleBuckets.Of(male, adult));

    /// <summary>
    /// Empties the buckets that are not the kind's — the males' and females' of a kind without sexes, the sexless ones
    /// of a kind with sexes: no window shows them and no preset fills them. Returns each list that had rules, with
    /// its count, for the log.
    /// </summary>
    public List<(RuleBucket Bucket, int Count)> DropForeignBuckets(ThingDef kind)
    {
        var dropped = new List<(RuleBucket Bucket, int Count)>();

        foreach (var bucket in everyKeys.Except(GetBuckets(kind)))
        {
            var count = ruleSets[bucket].rules.Count;

            if (count > 0)
            {
                dropped.Add((bucket, count));
                ruleSets[bucket].Clear();
            }
        }

        return dropped;
    }

    public void Reset()
    {
        foreach (var ruleSet in ruleSets.Values)
        {
            ruleSet.Reset();
        }
    }

    /// <summary>A preset with no kind given fills every bucket.</summary>
    public void FromPreset(PrioritySettingsPreset preset) => FromPreset(preset, null);

    /// <summary>The kind's buckets from the preset, each with the preset's list of it; the kind's other buckets are left alone.</summary>
    public void FromPreset(PrioritySettingsPreset preset, ThingDef? kind)
    {
        foreach (var bucket in GetBuckets(kind))
        {
            FromPreset(preset.GetBucket(bucket), bucket);
        }
    }

    /// <summary>One bucket's rules from a list preset: only the entries whose def resolved, as on save load.</summary>
    public void FromPreset(List<BasePriorityRulePreset> rules, RuleBucket bucket) =>
        ruleSets[bucket].ReplaceAll([.. rules.Select(p => p.ToSetting()).Where(r => !r.HasNullDef)]);

    public void FromPreset(List<BasePriorityRulePreset> rules, (bool Male, bool Adult) bucket) => FromPreset(rules, RuleBuckets.Of(bucket.Male, bucket.Adult));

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

        return preset;
    }

    /// <summary>One bucket's rules as a list preset.</summary>
    public List<BasePriorityRulePreset> ToPreset(RuleBucket bucket) =>
        [.. Get(bucket).Select(r => r.ToPreset())];

    public List<BasePriorityRulePreset> ToPreset((bool Male, bool Adult) bucket) => ToPreset(RuleBuckets.Of(bucket.Male, bucket.Adult));

    public void ExposeData()
    {
        Scribe_Values.Look(ref dataVersion, "dataVersion", 0);

        if (dataVersion == 0)
        {
#pragma warning disable CS0612
            // The v0 save format: the flat priority rule lists of main, read through Legacy.
            foreach (var (bucket, rules) in LegacyKindPriority.ReadRuleSets())
            {
                ruleSets[RuleBuckets.Of(bucket.Male, bucket.Adult)].rules = rules;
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

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            foreach (var ruleSet in ruleSets.Values)
            {
                ruleSet.PostLoadInit();
            }

            dataVersion = currentDataVersion;
        }
    }
}
