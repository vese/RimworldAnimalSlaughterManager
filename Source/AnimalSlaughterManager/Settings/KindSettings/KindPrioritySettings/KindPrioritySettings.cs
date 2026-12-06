using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

public class KindPrioritySettings : IPresettable<PrioritySettingsPreset>
{
    private const int currentDataVersion = 1;

    // New instances start at the current version; loading an old save overwrites it with the saved one.
    private int dataVersion = currentDataVersion;

    // Per-bucket ordered priority rule lists (top = keep, bottom = cull).
    public Dictionary<(bool Male, bool Adult), PriorityRuleSet> ruleSets = new()
    {
        { (true, true), new PriorityRuleSet() },
        { (true, false), new PriorityRuleSet() },
        { (false, true), new PriorityRuleSet() },
        { (false, false), new PriorityRuleSet() }
    };

    public static readonly Dictionary<(bool Male, bool Adult), string> ruleSetsNames = new()
    {
        { (true, true), ASMKeys.AdultMales },
        { (true, false), ASMKeys.YoungMales },
        { (false, true), ASMKeys.AdultFemales },
        { (false, false), ASMKeys.YoungFemales }
    };

    public static readonly List<(bool Male, bool Adult)> keys =
    [
        (true, true),
        (true, false),
        (false, true),
        (false, false)
    ];

    // The buckets of a kind without a sex: adults and young, the not-male half of the four.
    public static readonly List<(bool Male, bool Adult)> sexlessKeys =
    [
        (false, true),
        (false, false)
    ];

    /// <summary>
    /// The buckets a kind's age settings and rule lists are split by, in the settings' order: the four, or for a
    /// kind without a sex its two.
    /// </summary>
    public static IReadOnlyList<(bool Male, bool Adult)> GetBuckets(ThingDef? kind) => KindSex.IsSexless(kind) ? sexlessKeys : keys;

    /// <summary>
    /// The bucket's title as a kind's window shows it: by sex and age; for a kind without a sex the two buckets
    /// are titled by age alone.
    /// </summary>
    public static TaggedString GetTitle(ThingDef? kind, (bool Male, bool Adult) bucket)
    {
        if (KindSex.IsSexless(kind))
        {
            return bucket.Adult ? ASMKeys.Adults.Translate() : ASMKeys.Young.Translate();
        }

        return ruleSetsNames[bucket].Translate();
    }

    /// <summary>Number of rules with validation problems, across all buckets.</summary>
    public int CountProblems() => ruleSets.Values.Sum(set => set.ProblemCount);

    /// <summary>The problem counts bucket by bucket, as the kind's window names the buckets; null without problems.</summary>
    public string? GetProblemsCountsMessage(ThingDef? animalDef = null)
    {
        var messages = ruleSets.Keys
            .Select(key => (Key: key, ProblemsCount: ruleSets[key].ProblemCount))
            .Where(x => x.ProblemsCount > 0)
            .Select(x => $"{GetTitle(animalDef, x.Key)} ({x.ProblemsCount})")
            .ToList();
        return messages.Count > 0 ? string.Join(", ", messages) : null;
    }

    public List<BasePriorityRule> Get(bool male, bool adult) => ruleSets[(male, adult)].rules;

    public bool HasRules => ruleSets.Values.Any(x => x.HasRules);

    public List<List<string>> Validate(bool male, bool adult) => ruleSets[(male, adult)].Validate();

    public void Add(bool male, bool adult, BasePriorityRule rule) => ruleSets[(male, adult)].Add(rule);

    /// <summary>Opens the add-rule menu of one bucket: the options come from every registered
    /// IRuleOptionsSource, each applying its rule through Add.</summary>
    public void OpenAddRuleMenu(bool male, bool adult, ThingDef animalDef)
    {
        var options = new List<FloatMenuOption>();

        foreach (var source in ServiceRegistry.GetServices<IRuleOptionsSource>())
        {
            source.AddRuleOptions(options, male, adult, animalDef, rule => Add(male, adult, rule));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }

    public void RemoveAt(bool male, bool adult, int index) => ruleSets[(male, adult)].RemoveAt(index);

    public void CopyAt(bool male, bool adult, int index) => ruleSets[(male, adult)].CopyAt(index);

    public void ChangeVariant(bool male, bool adult, int index) => ruleSets[(male, adult)].ChangeVariant(index);

    public void Move(bool male, bool adult, int from, int to) => ruleSets[(male, adult)].Move(from, to);

    public void ReplaceAll(bool male, bool adult, List<BasePriorityRule> replacement) => ruleSets[(male, adult)].ReplaceAll(replacement);

    public void Clear(bool male, bool adult) => ruleSets[(male, adult)].Clear();

    public void Reset()
    {
        foreach (var ruleSet in ruleSets.Values)
        {
            ruleSet.Reset();
        }
    }

    public void FromPreset(PrioritySettingsPreset preset)
    {
        foreach (var key in keys)
        {
            FromPreset(preset.GetBucket(key), key);
        }
    }

    /// <summary>One bucket's rules from a list preset: only the entries whose def resolved, as on save load.</summary>
    public void FromPreset(List<BasePriorityRulePreset> rules, (bool Male, bool Adult) bucket) =>
        ruleSets[bucket].ReplaceAll([.. rules.Select(p => p.ToSetting()).Where(r => !r.HasNullDef)]);

    public PrioritySettingsPreset ToPreset()
    {
        var preset = new PrioritySettingsPreset();

        foreach (var key in keys)
        {
            preset.SetBucket(key, ToPreset(key));
        }

        return preset;
    }

    /// <summary>One bucket's rules as a list preset.</summary>
    public List<BasePriorityRulePreset> ToPreset((bool Male, bool Adult) bucket) =>
        [.. Get(bucket.Male, bucket.Adult).Select(r => r.ToPreset())];

    public void ExposeData()
    {
        Scribe_Values.Look(ref dataVersion, "dataVersion", 0);

        if (dataVersion == 0)
        {
#pragma warning disable CS0612
            // The v0 save format: the flat priority rule lists of main, read through Legacy.
            foreach (var (key, rules) in LegacyKindPriority.ReadRuleSets())
            {
                ruleSets[key].rules = rules;
            }
#pragma warning restore CS0612
        }
        else if (dataVersion == 1)
        {
            Scribe_Collections.Look(ref ruleSets[(true, true)].rules, "priorityAdultMale", LookMode.Deep);
            Scribe_Collections.Look(ref ruleSets[(true, false)].rules, "priorityYoungMale", LookMode.Deep);
            Scribe_Collections.Look(ref ruleSets[(false, true)].rules, "priorityAdultFemale", LookMode.Deep);
            Scribe_Collections.Look(ref ruleSets[(false, false)].rules, "priorityYoungFemale", LookMode.Deep);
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
