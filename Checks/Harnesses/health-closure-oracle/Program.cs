// The closure validator of the health rule group against a plain enumeration of every set of diseases an animal may
// carry: three the rules may name and two no rule names. A rule is redundant when no set comes to it first; it
// exhausts the list when some set comes to it first and no set is left unmatched after it. Every list of up to the
// given length out of the 8 kinds of rules (sick with / not sick with each of the three diseases, sick with any,
// healthy), then random longer lists; then the lists from the game through the whole validation of a bucket.
// Needs the health group that counts a disease no rule names (PR #50 / #51, commit `fix: группа здоровья…`);
// before it the validator and the enumeration disagree, and the run is red.
//   bash health-closure-oracle/run.sh <worktree> [1.6|1.7] [max length] [random sets]   — or, by hand:
//   dotnet run --project health-closure-oracle -c Release -p:AsmDir=... -- <label> [max length] [random sets]
using ASM;
using Verse;

var label = args.Length > 0 ? args[0] : "dll";
var maxLength = args.Length > 1 ? int.Parse(args[1]) : 6;
var randomSets = args.Length > 2 ? int.Parse(args[2]) : 20000;

// Bits 0..2: the diseases the rules may name; bits 3..4: ones no rule names.
var named = new[] { "Flu", "Plague", "Malaria" }.Select(n => GenDefDatabase.Register(new HediffDef { defName = n })).ToArray();
var sets = 1 << (named.Length + 2);

var kinds = new List<Func<BasePriorityRule>>();

foreach (var has in new[] { true, false })
{
    foreach (var def in named)
    {
        kinds.Add(() => new DiseasePriorityRule { has = has, disease = def });
    }
}

kinds.Add(() => new DiseaseAnyPriorityRule { has = true });
kinds.Add(() => new DiseaseAnyPriorityRule { has = false });
var count = kinds.Count;

string Name(BasePriorityRule rule) => rule switch
{
    DiseasePriorityRule { disease: not null } s => $"{(s.has ? "sick with" : "not sick with")} {s.disease.defName}",
    DiseaseAnyPriorityRule a => a.has ? "sick with any" : "healthy",
    _ => rule.GetType().Name,
};

bool Matches(BasePriorityRule rule, int set) => rule switch
{
    DiseasePriorityRule { disease: not null } s => ((set & (1 << Array.IndexOf(named, s.disease))) != 0) == s.has,
    DiseaseAnyPriorityRule a => (set != 0) == a.has,
    _ => false,
};

var failures = 0;
var checkedSets = 0;

string? Check(BasePriorityRule[] rules, bool print)
{
    var n = rules.Length;
    var gotRedundant = new bool[n];
    var gotExhausts = new bool[n];
    var closers = new int[n][];

    var group = new HealthRuleGroup();

    for (int i = 0; i < n; i++)
    {
        group.Accept(rules[i], i);
    }

    group.ValidateClosure((i, message) =>
    {
        if (message.StartsWith(ASMKeys.ValidationRedundant))
        {
            gotRedundant[i] = true;
            // The rules the message names, by their 1-based numbers, each by the name the mod gives a rule — the caption
            // of its row and its number. None named is a message of the old health model: «redundant» with no rule named.
            closers[i] = [.. Enumerable.Range(1, n).Where(j => message.Contains(RuleNamingHelper.GetNameWithNumber(rules[j - 1], j - 1)))];
        }
        else if (message.StartsWith(ASMKeys.ValidationExhausts))
        {
            gotExhausts[i] = true;
        }
        else
        {
            throw new Exception($"unknown message: {message}");
        }
    });

    var first = new int[sets];
    var counts = new int[n];
    var unmatched = 0;

    for (int set = 0; set < sets; set++)
    {
        first[set] = -1;

        for (int i = 0; i < n && first[set] < 0; i++)
        {
            if (Matches(rules[i], set))
            {
                first[set] = i;
                counts[i]++;
            }
        }

        if (first[set] < 0)
        {
            unmatched++;
        }
    }

    var matched = 0;

    for (int i = 0; i < n; i++)
    {
        matched += counts[i];
        // A rule with a twin carries the duplicate message alone, marked redundant or not: the enumeration expects nothing of it.
        var redundant = counts[i] == 0 && !rules.Where((_, j) => j != i).Any(rule => rule.IsDuplicate(rules[i]));
        var exhausts = counts[i] > 0 && matched == sets;

        if (redundant != gotRedundant[i])
        {
            return $"rule {i + 1} {Name(rules[i])}: {(gotRedundant[i] ? "" : "not ")}marked redundant, the enumeration says {(redundant ? "" : "not ")}redundant";
        }

        if (exhausts != gotExhausts[i])
        {
            return $"rule {i + 1} {Name(rules[i])}: {(gotExhausts[i] ? "" : "not ")}marked exhausting, the enumeration says {(exhausts ? "" : "not ")}exhausting; {unmatched} of {sets} sets reach no rule";
        }
    }

    for (int i = 0; i < n; i++)
    {
        if (!gotRedundant[i])
        {
            continue;
        }

        for (int set = 0; set < sets; set++)
        {
            if (Matches(rules[i], set) && !closers[i].Any(c => Matches(rules[c - 1], set)))
            {
                return $"rule {i + 1} {Name(rules[i])}: named rules {string.Join(", ", closers[i])} do not cover set {set}";
            }
        }
    }

    if (print)
    {
        var marks = rules.Select((r, i) => (r, i)).Where(x => gotRedundant[x.i] || gotExhausts[x.i]).Select(x => $"{x.i + 1} {(gotRedundant[x.i] ? "redundant by " + string.Join(", ", closers[x.i]) : "")}{(gotExhausts[x.i] ? "exhausts" : "")}");
        Console.WriteLine($"  ok: [{string.Join(", ", rules.Select(Name))}] -> {(marks.Any() ? string.Join("; ", marks) : "nothing")}");
    }

    return null;
}

void Run(string part, IEnumerable<BasePriorityRule[]> lists, bool print)
{
    var partSets = 0;
    var partFailures = 0;

    foreach (var rules in lists)
    {
        partSets++;
        var mismatch = Check(rules, print);

        if (mismatch != null)
        {
            partFailures++;

            if (!print && partFailures <= 8)
            {
                Console.WriteLine($"MISMATCH {part}: [{string.Join(", ", rules.Select(Name))}] -> {mismatch}");
            }
        }
    }

    checkedSets += partSets;
    failures += partFailures;
    Console.WriteLine($"{part}: {partSets} lists, {partFailures} mismatches");
}

BasePriorityRule[] Rules(params int[] ks) => [.. ks.Select(k => kinds[k]())];

// Every list of every length up to the maximum: the kinds' indices never decrease.
var lists = new List<BasePriorityRule[]>();
void Build(int length, int from, List<int> ks)
{
    if (ks.Count == length)
    {
        lists.Add(Rules([.. ks]));
        return;
    }

    for (int k = from; k < count; k++)
    {
        ks.Add(k);
        Build(length, k, ks);
        ks.RemoveAt(ks.Count - 1);
    }
}

for (int length = 1; length <= maxLength; length++)
{
    Build(length, 0, []);
}

Run($"every list of 1 to {maxLength} rules", lists, false);

var random = new Random(20261209);
Run($"random lists of {maxLength + 1} to {maxLength + 4} rules", Enumerable.Range(0, randomSets).Select(_ => Rules([.. Enumerable.Range(0, random.Next(maxLength + 1, maxLength + 5)).Select(_ => random.Next(count))])), false);

// The lists from the game, through the whole validation of a bucket: duplicates and the pairwise coverage included.
DiseasePriorityRule Sick(bool has, int d) => new() { has = has, disease = named[d] };
DiseaseAnyPriorityRule Any(bool has) => new() { has = has };
PregnancyPriorityRule Pregnancy() => new() { has = true };

void Table(string name, BasePriorityRule[] rules, int expected)
{
    var settings = new KindPrioritySettings();

    foreach (var rule in rules)
    {
        settings.Add(true, true, rule);
    }

    var reported = settings.Validate(true, true).Select((p, i) => (p, i)).Where(x => x.p is not null).ToList();
    var same = reported.Count == expected;

    if (!same)
    {
        failures++;
    }

    var text = string.Join(" | ", reported.Select(x => $"rule {x.i + 1}: {string.Join(" + ", x.p!)}"));
    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: [{string.Join(", ", rules.Select(Name))}] -> {reported.Count} problem(s), expected {expected}{(text.Length > 0 ? ": " + text : "")}");
}

Console.WriteLine("--- whole validation");
Table("healthy alone", [Any(false)], 0);
Table("sick with any alone", [Any(true)], 0);
Table("sick with a disease alone", [Sick(true, 0)], 0);
Table("not sick with a disease alone", [Sick(false, 0)], 0);
Table("healthy, then sick with a disease", [Any(false), Sick(true, 0)], 0);
Table("healthy, then not sick with a disease", [Any(false), Sick(false, 0)], 0);
Table("sick with any, then sick with a disease: the lower is redundant", [Any(true), Sick(true, 0)], 1);
Table("sick with any, then not sick with a disease: exhausts (a healthy animal is caught by the second)", [Any(true), Sick(false, 0)], 1);
Table("sick with a disease, then sick with any", [Sick(true, 0), Any(true)], 0);
Table("not sick with a disease, then healthy: redundant", [Sick(false, 0), Any(false)], 1);
Table("sick with a disease, then not sick with it: exhausts", [Sick(true, 0), Sick(false, 0)], 1);
Table("not sick with it, then sick with it (exhausts), then healthy and sick with any: both below are redundant", [Sick(false, 0), Sick(true, 0), Any(false), Any(true)], 3);
Table("healthy, sick with any (exhausts), then a disease and a duplicate: all below are flagged", [Any(false), Any(true), Sick(true, 1), Any(true)], 3);
Table("healthy, sick with any, next to a pregnancy rule: the second one exhausts", [Pregnancy(), Any(false), Any(true)], 1);

Console.WriteLine($"{checkedSets} enumerated lists, {failures} failures ({label})");
return failures;
