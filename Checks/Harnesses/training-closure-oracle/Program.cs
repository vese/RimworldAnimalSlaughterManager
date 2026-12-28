// The training rule validators against a plain enumeration of every animal there may be: a kind learns a set of
// skills L and the animal has learned a set K ⊆ L. Three skills in the world: X and Y the rules may name, Z no rule
// names. Status by the rules' own definitions: none — K is empty; full — L is not empty and K = L; partial — the rest.
// For every list: a rule is redundant when no animal comes to it first; it exhausts the list when some animal comes
// to it first and no animal is left unmatched after it. Two answers are compared with that — the closure of the
// group alone and the whole validation of a bucket — and, for the pairs, the rules' own Covers where the build
// has them. Needs the training closure of PR #50 / #51; before it the closure and the enumeration disagree, and
// the run is red.
//   bash training-closure-oracle/run.sh <worktree> [1.6|1.7] [random sets]   — or, by hand:
//   dotnet run --project training-closure-oracle -c Release -p:AsmDir=... -- <label> [random sets]
using ASM;
using RimWorld;
using Verse;

var label = args.Length > 0 ? args[0] : "dll";
var randomSets = args.Length > 1 ? int.Parse(args[1]) : 20000;

var skills = new[] { "X", "Y", "Z" }.Select(n => GenDefDatabase.Register(new TrainableDef { defName = n, label = n })).ToArray();

// Every animal: (L, K) with K ⊆ L, as bit masks over the three skills.
var animals = new List<(int l, int k)>();

for (int l = 0; l < 8; l++)
{
    for (int k = 0; k < 8; k++)
    {
        if ((k & ~l) == 0)
        {
            animals.Add((l, k));
        }
    }
}

string Status((int l, int k) a) => a.k == 0 ? "none" : a.l != 0 && a.k == a.l ? "full" : "partial";

string[] StatusesOf(TrainingGeneralType type) => type switch
{
    TrainingGeneralType.None => ["none"],
    TrainingGeneralType.Partial => ["partial"],
    TrainingGeneralType.PartialOrFull => ["partial", "full"],
    TrainingGeneralType.Full => ["full"],
    _ => [],
};

bool Matches(BasePriorityRule rule, (int l, int k) a) => rule switch
{
    TrainingGeneralPriorityRule g => StatusesOf(g.type).Contains(Status(a)),
    TrainingPriorityRule { trainable: not null } s => ((a.k & (1 << Array.IndexOf(skills, s.trainable))) != 0) == s.has,
    _ => false,
};

var kinds = new List<Func<BasePriorityRule>>();

foreach (var type in new[] { TrainingGeneralType.None, TrainingGeneralType.Partial, TrainingGeneralType.PartialOrFull, TrainingGeneralType.Full })
{
    kinds.Add(() => new TrainingGeneralPriorityRule { type = type });
}

foreach (var has in new[] { true, false })
{
    foreach (var skill in skills.Take(2))
    {
        kinds.Add(() => new TrainingPriorityRule { has = has, trainable = skill });
    }
}

var count = kinds.Count;

string Name(BasePriorityRule rule) => rule switch
{
    TrainingGeneralPriorityRule g => g.type.ToString(),
    TrainingPriorityRule { trainable: not null } s => $"{(s.has ? "learned" : "not learned")} {s.trainable.defName}",
    _ => rule.GetType().Name,
};

var failures = 0;
var checkedLists = 0;

// The enumeration: which rule every animal comes to first.
(int[] counts, int unmatched) First(BasePriorityRule[] rules)
{
    var counts = new int[rules.Length];
    var unmatched = 0;

    foreach (var animal in animals)
    {
        var first = -1;

        for (int i = 0; i < rules.Length && first < 0; i++)
        {
            if (Matches(rules[i], animal))
            {
                first = i;
            }
        }

        if (first < 0)
        {
            unmatched++;
        }
        else
        {
            counts[first]++;
        }
    }

    return (counts, unmatched);
}

(bool[] redundant, bool[] exhausts) Truth(BasePriorityRule[] rules)
{
    var (counts, unmatched) = First(rules);
    var redundant = new bool[rules.Length];
    var exhausts = new bool[rules.Length];
    var matched = 0;

    for (int i = 0; i < rules.Length; i++)
    {
        matched += counts[i];
        // A rule with a twin carries the duplicate message alone, marked redundant or not: the enumeration expects nothing of it.
        redundant[i] = counts[i] == 0 && !rules.Where((_, j) => j != i).Any(rule => rule.IsDuplicate(rules[i]));
        exhausts[i] = counts[i] > 0 && matched == animals.Count;
    }

    return (redundant, exhausts);
}

(bool[] redundant, bool[] exhausts) Closure(BasePriorityRule[] rules)
{
    var group = new TrainingRuleGroup();
    var redundant = new bool[rules.Length];
    var exhausts = new bool[rules.Length];

    for (int i = 0; i < rules.Length; i++)
    {
        group.Accept(rules[i], i);
    }

    group.ValidateClosure((i, message) =>
    {
        if (message.StartsWith(ASMKeys.ValidationRedundant))
        {
            redundant[i] = true;
        }
        else if (message.StartsWith(ASMKeys.ValidationExhausts))
        {
            exhausts[i] = true;
        }
        else
        {
            throw new Exception($"unknown message: {message}");
        }
    });

    return (redundant, exhausts);
}

(bool[] redundant, bool[] exhausts, bool[] duplicate) Whole(BasePriorityRule[] rules)
{
    var settings = new KindPrioritySettings();

    foreach (var rule in rules)
    {
        settings.Add(true, true, rule);
    }

    var redundant = new bool[rules.Length];
    var exhausts = new bool[rules.Length];
    var duplicate = new bool[rules.Length];
    var problems = settings.Validate(true, true);

    for (int i = 0; i < rules.Length; i++)
    {
        foreach (var message in problems[i] ?? [])
        {
            if (message.StartsWith(ASMKeys.ValidationRedundant))
            {
                redundant[i] = true;
            }
            else if (message.StartsWith(ASMKeys.ValidationExhausts))
            {
                exhausts[i] = true;
            }
            else if (message.StartsWith(ASMKeys.ValidationDuplicate))
            {
                duplicate[i] = true;
            }
        }
    }

    return (redundant, exhausts, duplicate);
}

// By reflection: a build without the pairwise coverage (the rules have no Covers) answers false.
bool Pairwise(BasePriorityRule upper, BasePriorityRule lower) =>
    upper.GetType().GetMethod("Covers", [lower.GetType()])?.Invoke(upper, [lower]) is true;

string Text(BasePriorityRule[] rules) => string.Join(", ", rules.Select(Name));

// 1. Every ordered pair.
Console.WriteLine("--- every ordered pair: truth = the lower rule's animals are all caught by the upper one");
var pairMisses = 0;
var pairOnly = 0;

for (int a = 0; a < count; a++)
for (int b = 0; b < count; b++)
{
    var rules = new[] { kinds[a](), kinds[b]() };
    var (truthRedundant, truthExhausts) = Truth(rules);
    var (closureRedundant, closureExhausts) = Closure(rules);
    var (wholeRedundant, wholeExhausts, _) = Whole(rules);
    var pairwise = Pairwise(rules[0], rules[1]);
    var truth = truthRedundant[1];

    if (!(truth || pairwise || closureRedundant[1] || wholeRedundant[1] || truthExhausts[1] || closureExhausts[1] || wholeExhausts[1] || wholeExhausts[0] || closureExhausts[0]))
    {
        continue;
    }

    var flags = new[]
    {
        $"truth {(truth ? "REDUNDANT" : "-")}{(truthExhausts[1] ? "+EXHAUSTS" : "")}",
        $"pairwise {(pairwise ? "REDUNDANT" : "-")}",
        $"closure {(closureRedundant[1] ? "REDUNDANT" : "-")}{(closureExhausts[1] ? "+EXHAUSTS" : "")}{(closureExhausts[0] ? " (upper exhausts)" : "")}",
        $"whole {(wholeRedundant[1] ? "REDUNDANT" : "-")}{(wholeExhausts[1] ? "+EXHAUSTS" : "")}{(wholeExhausts[0] ? " (upper exhausts)" : "")}",
    };

    var pairWrong = truth != pairwise;
    var wrong = truth != closureRedundant[1] || truth != wholeRedundant[1] || truthExhausts[1] != closureExhausts[1] || truthExhausts[1] != wholeExhausts[1] || truthExhausts[0] != closureExhausts[0] || truthExhausts[0] != wholeExhausts[0];
    pairMisses += wrong ? 1 : 0;
    pairOnly += pairWrong ? 1 : 0;
    Console.WriteLine($"{(wrong ? "DIFF " : pairWrong ? "pair " : "same ")}[{Text(rules)}]: {string.Join(" | ", flags)}");
}

Console.WriteLine($"pairs: {pairMisses} where the closure or the whole validation differs from the enumeration, {pairOnly} where the pairwise coverage does");

// 2. Lists: the closure and the whole validation against the enumeration.
void Run(string part, IEnumerable<BasePriorityRule[]> lists)
{
    var partLists = 0;
    var partFailures = 0;

    foreach (var rules in lists)
    {
        partLists++;
        var (truthRedundant, truthExhausts) = Truth(rules);
        var (closureRedundant, closureExhausts) = Closure(rules);
        var (wholeRedundant, wholeExhausts, _) = Whole(rules);
        var first = -1;
        string? why = null;

        for (int i = 0; i < rules.Length && why == null; i++)
        {
            if (closureRedundant[i] != truthRedundant[i])
            {
                first = i;
                why = $"closure: rule {i + 1} {Name(rules[i])} {(closureRedundant[i] ? "" : "not ")}marked redundant, the enumeration says {(truthRedundant[i] ? "" : "not ")}redundant";
            }
            else if (closureExhausts[i] != truthExhausts[i])
            {
                first = i;
                why = $"closure: rule {i + 1} {Name(rules[i])} {(closureExhausts[i] ? "" : "not ")}marked exhausting, the enumeration says {(truthExhausts[i] ? "" : "not ")}exhausting";
            }
            else if (wholeRedundant[i] != truthRedundant[i])
            {
                first = i;
                why = $"whole: rule {i + 1} {Name(rules[i])} {(wholeRedundant[i] ? "" : "not ")}marked redundant, the enumeration says {(truthRedundant[i] ? "" : "not ")}redundant";
            }
            else if (wholeExhausts[i] != truthExhausts[i])
            {
                first = i;
                why = $"whole: rule {i + 1} {Name(rules[i])} {(wholeExhausts[i] ? "" : "not ")}marked exhausting, the enumeration says {(truthExhausts[i] ? "" : "not ")}exhausting";
            }
        }

        if (why != null)
        {
            partFailures++;

            if (partFailures <= 40)
            {
                Console.WriteLine($"DIFF {part}: [{Text(rules)}] -> {why}");
            }
        }
    }

    checkedLists += partLists;
    failures += partFailures;
    Console.WriteLine($"{part}: {partLists} lists, {partFailures} with a difference");
}

BasePriorityRule[] Rules(params int[] ks) => [.. ks.Select(k => kinds[k]())];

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

for (int length = 1; length <= 5; length++)
{
    Build(length, 0, []);
}

Run("every list of 1 to 5 rules", lists);

var random = new Random(20261210);
Run("random lists of 4 to 9 rules", Enumerable.Range(0, randomSets).Select(_ => Rules([.. Enumerable.Range(0, random.Next(4, 10)).Select(_ => random.Next(count))])));

Console.WriteLine($"{checkedLists} lists, {failures} with a difference ({label})");
return Math.Min(255, failures);
