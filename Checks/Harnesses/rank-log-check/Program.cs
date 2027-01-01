// The cull order (SlaughterListBuilder.SortBucket) and the per-animal log lines (SlaughterListBuilder.LogAnimals and
// SlaughterSelectionLog) on the real mod assembly outside the game: synthetic pawns of the stand-in game assembly
// with the ranks and the signals the build precomputes for them — the animal's signal (the mean of its sources'
// values) and the parts of the sources as the log line names them. The mod's methods are taken by reflection. Build
// itself needs the vanilla manager and is not run. The per-animal lines: with buckets and without, for a kind with
// sexes and for a kind without them (sexless: no animal that has a sex names a bucket).
//   rank-log-check <mod assemblies dir>        (in the default set of Checks/run-all.sh)
using System.Globalization;
using System.Reflection;
using Verse;

var mod = Assembly.LoadFrom(Path.Combine(args[0], "AnimalSlaughterManager.dll"));
var builder = mod.GetType("ASM.SlaughterListBuilder", throwOnError: true)!;
var logType = mod.GetType("ASM.SlaughterSelectionLog", throwOnError: true)!;
var bucketType = mod.GetType("ASM.CullBucket", throwOnError: true)!;
var preferenceType = mod.GetType("ASM.SlaughterPreference", throwOnError: true)!;
const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
var sortBucket = Require(builder.GetMethod("SortBucket", PrivateStatic), "SortBucket");
var logAnimals = Require(builder.GetMethod("LogAnimals", PrivateStatic), "LogAnimals");
var originalOut = Console.Out;
const long TicksPerYear = 3600000;

// An animal of a table with the signal the core counted for it: the mean of its sources' values, the parts of the
// sources as the log line names them (none: no sources), and whether it is sick.
var animals = new (string Label, Gender Gender, bool Reproductive, float Years, int Rule, int RuleCount, float Signal, string Parts, bool Sick)[]
{
    ("F", Gender.Female, true, 5.0f, -1, 0, 0f, "", true),
    ("G", Gender.Male, false, 1.0f, -1, 2, 0f, "", false),
    ("A", Gender.Female, true, 3.0f, -1, 3, 0f, "", false),
    ("E", Gender.Male, true, 0.1f, 2, 3, -1f, "traits -1.00", false),
    ("C", Gender.None, true, 0.5f, 2, 3, 0f, "", false),
    ("D", Gender.Female, false, 9.0f, 2, 3, 1f, "traits 1.00", false),
    ("B", Gender.Male, true, 1.0f, 0, 3, 0f, "", false),
};

var pawns = animals.Select(a => MakePawn(a.Label, a.Gender, a.Reproductive, a.Years)).ToList();
var ranks = new Dictionary<Pawn, (int Rule, int RuleCount)>();
var signals = new Dictionary<Pawn, (float Signal, string Parts, bool Sick)>();

for (int i = 0; i < animals.Length; i++)
{
    ranks[pawns[i]] = (animals[i].Rule, animals[i].RuleCount);
    signals[pawns[i]] = (animals[i].Signal, animals[i].Parts, animals[i].Sick);
}

Console.WriteLine($"{Path.GetFileName(args[0])}: with the per-animal lines");

// The order: at an equal rank the smaller signal goes first, then the sick animal, then the age.
Console.WriteLine("--- order");
int checks = 0;
int mismatches = 0;
Order("youngest first: at an equal signal the sick animal goes first, then the younger one; the smaller signal before the larger; the top rule last",
    "YoungestFirst", "F, G, A, E, C, D, B");
Order("oldest first: the age tie flips", "OldestFirst", "F, A, G, E, C, D, B");

// The share of the traits of Animal Traits System as the signal: one bad; one good and four bad — a sick animal: the
// signal decides before the sickness —; without traits (no sources: the line names the signal alone); a good one and a
// bad one; two good and one bad; one good. Of the two with 0 the younger goes first.
var share = new (string Label, float Years, float Signal, string Parts, bool Sick)[]
{
    ("one bad", 5.0f, -1f, "traits -1.00", false),
    ("one good and four bad", 5.0f, -0.6f, "traits -0.60", true),
    ("without traits", 4.0f, 0f, "", false),
    ("good and bad", 6.0f, 0f, "traits 0.00", false),
    ("two good and one bad", 5.0f, 1f / 3, "traits 0.33", false),
    ("one good", 5.0f, 1f, "traits 1.00", false),
};
var sharePawns = share.Select(a => MakePawn(a.Label, Gender.Female, true, a.Years)).ToList();
var shareRanks = sharePawns.ToDictionary(pawn => pawn, _ => (-1, 0));
var shareSignals = sharePawns.Select((pawn, i) => (pawn, (share[i].Signal, share[i].Parts, share[i].Sick))).ToDictionary(x => x.Item1, x => x.Item2);
var shareList = new List<Pawn>(sharePawns);

OrderOf("the share of the traits, youngest first: one bad, one good and four bad (sick, but after the smaller signal), without traits, good and bad, two good and one bad, one good",
    shareList, shareRanks, shareSignals, "YoungestFirst", "one bad, one good and four bad, without traits, good and bad, two good and one bad, one good");
OrderOf("the share of the traits, oldest first: the two with 0 change places, the rest keep them",
    shareList, shareRanks, shareSignals, "OldestFirst", "one bad, one good and four bad, good and bad, without traits, two good and one bad, one good");
SortWith(shareList, shareRanks, shareSignals, "YoungestFirst");

var random = new Random(20261205);

for (int table = 0; table < 300; table++)
{
    int count = random.Next(2, 13);
    var tablePawns = new List<Pawn>();
    var tableRanks = new Dictionary<Pawn, (int Rule, int RuleCount)>();
    var tableSignals = new Dictionary<Pawn, (float Signal, string Parts, bool Sick)>();

    for (int i = 0; i < count; i++)
    {
        int rule = random.Next(-1, 5);
        var pawn = MakePawn($"a{i}", (Gender)random.Next(0, 3), random.Next(2) == 0, (float)random.Next(1, 200) / 10f);
        float signal = (random.Next(5) - 2) / 2f;
        tablePawns.Add(pawn);
        tableRanks[pawn] = (rule, rule < 0 ? random.Next(0, 6) : random.Next(rule + 1, rule + 4));
        tableSignals[pawn] = (signal, $"x {signal.ToString("0.00", CultureInfo.InvariantCulture)}", random.Next(2) == 0);
    }

    OrderTable($"random table {table}", tablePawns, tableRanks, tableSignals, table % 2 == 0 ? "YoungestFirst" : "OldestFirst");
}

// The per-animal lines.
Console.WriteLine("--- animal lines");
var ordered = new List<Pawn>(pawns);
sorted(ordered, "YoungestFirst");
var deferred = new List<Pawn> { pawns[1] };
var buckets = Array.CreateInstance(bucketType, 4);
buckets.SetValue(Activator.CreateInstance(bucketType, Gender.Female, true, -1), 0);
buckets.SetValue(Activator.CreateInstance(bucketType, Gender.Female, false, -1), 1);
buckets.SetValue(Activator.CreateInstance(bucketType, Gender.Male, true, -1), 2);
buckets.SetValue(Activator.CreateInstance(bucketType, Gender.Male, false, -1), 3);
// The log takes the map it is written for as its second constructor argument (null: no map).
var logConstructor = logType.GetConstructors().SingleOrDefault(c => c.GetParameters() is [var first, var second] && first.ParameterType == typeof(bool) && !second.ParameterType.IsValueType)
    ?? throw new MissingMethodException("the mod assembly has no constructor SlaughterSelectionLog(bool, Map)");

Lines("a bucket's own list: the first three are out, one of them deferred as pregnant", 3, deferred, null, false, true,
    """
    [Log.Message] [ASM] Slaughter list: 7 of 7 animals
          1. F — rank 1 (no rules); signals: 0.00, sick; age 5.0; culled
          2. G — rank 1 (no rule); signals: 0.00, not sick; age 1.0; deferred as pregnant
          3. A — rank 1 (no rule); signals: 0.00, not sick; age 3.0; culled
          4. E — rank 0.667 (rule 3 of 3); signals: -1.00 (traits -1.00), not sick; age 0.1; kept
          5. C — rank 0.667 (rule 3 of 3); signals: 0.00, not sick; age 0.5; kept
          6. D — rank 0.667 (rule 3 of 3); signals: 1.00 (traits 1.00), not sick; age 9.0; kept
          7. B — rank 0 (rule 1 of 3); signals: 0.00, not sick; age 1.0; kept
    """);
Lines("the total list: every animal names its bucket, a genderless one has none", 7, [], buckets, false, true,
    """
    [Log.Message] [ASM] Slaughter list: 7 of 7 animals
          1. F (females) — rank 1 (no rules); signals: 0.00, sick; age 5.0; culled
          2. G (males young) — rank 1 (no rule); signals: 0.00, not sick; age 1.0; culled
          3. A (females) — rank 1 (no rule); signals: 0.00, not sick; age 3.0; culled
          4. E (males) — rank 0.667 (rule 3 of 3); signals: -1.00 (traits -1.00), not sick; age 0.1; culled
          5. C — rank 0.667 (rule 3 of 3); signals: 0.00, not sick; age 0.5; culled
          6. D (females young) — rank 0.667 (rule 3 of 3); signals: 1.00 (traits 1.00), not sick; age 9.0; culled
          7. B (males) — rank 0 (rule 1 of 3); signals: 0.00, not sick; age 1.0; culled
    """);
Lines("a kind without sexes: the buckets are passed, but no animal that has a sex names one", 7, [], buckets, true, true,
    """
    [Log.Message] [ASM] Slaughter list: 7 of 7 animals
          1. F — rank 1 (no rules); signals: 0.00, sick; age 5.0; culled
          2. G — rank 1 (no rule); signals: 0.00, not sick; age 1.0; culled
          3. A — rank 1 (no rule); signals: 0.00, not sick; age 3.0; culled
          4. E — rank 0.667 (rule 3 of 3); signals: -1.00 (traits -1.00), not sick; age 0.1; culled
          5. C — rank 0.667 (rule 3 of 3); signals: 0.00, not sick; age 0.5; culled
          6. D — rank 0.667 (rule 3 of 3); signals: 1.00 (traits 1.00), not sick; age 9.0; culled
          7. B — rank 0 (rule 1 of 3); signals: 0.00, not sick; age 1.0; culled
    """);
Lines("nothing removed: every animal stays", 0, [], null, false, true,
    """
    [Log.Message] [ASM] Slaughter list: 7 of 7 animals
          1. F — rank 1 (no rules); signals: 0.00, sick; age 5.0; kept
          2. G — rank 1 (no rule); signals: 0.00, not sick; age 1.0; kept
          3. A — rank 1 (no rule); signals: 0.00, not sick; age 3.0; kept
          4. E — rank 0.667 (rule 3 of 3); signals: -1.00 (traits -1.00), not sick; age 0.1; kept
          5. C — rank 0.667 (rule 3 of 3); signals: 0.00, not sick; age 0.5; kept
          6. D — rank 0.667 (rule 3 of 3); signals: 1.00 (traits 1.00), not sick; age 9.0; kept
          7. B — rank 0 (rule 1 of 3); signals: 0.00, not sick; age 1.0; kept
    """);
Lines("the log switched off in the constructor: nothing is written", 3, deferred, null, false, false, "");
Lines("a pregnant female closing her bucket in Always mode: the mark instead of the rank", 3, deferred, null, false, true,
    """
    [Log.Message] [ASM] Slaughter list: 7 of 7 animals
          1. F — pregnant, closest to birth first; culled
          2. G — rank 1 (no rule); signals: 0.00, not sick; age 1.0; deferred as pregnant
          3. A — rank 1 (no rule); signals: 0.00, not sick; age 3.0; culled
          4. E — rank 0.667 (rule 3 of 3); signals: -1.00 (traits -1.00), not sick; age 0.1; kept
          5. C — rank 0.667 (rule 3 of 3); signals: 0.00, not sick; age 0.5; kept
          6. D — rank 0.667 (rule 3 of 3); signals: 1.00 (traits 1.00), not sick; age 9.0; kept
          7. B — rank 0 (rule 1 of 3); signals: 0.00, not sick; age 1.0; kept
    """, byProgress: [pawns[0]]);
Lines("an empty list: only the summary", 0, [], null, false, true, "[Log.Message] [ASM] Slaughter list: 0 of 0 animals", []);
Lines("the share of the traits: two decimals of the signal, the parts of the sources in brackets, the signal alone without sources; a sick animal after a smaller signal",
    3, [], null, false, true,
    """
    [Log.Message] [ASM] Slaughter list: 6 of 6 animals
          1. one bad — rank 1 (no rules); signals: -1.00 (traits -1.00), not sick; age 5.0; culled
          2. one good and four bad — rank 1 (no rules); signals: -0.60 (traits -0.60), sick; age 5.0; culled
          3. without traits — rank 1 (no rules); signals: 0.00, not sick; age 4.0; culled
          4. good and bad — rank 1 (no rules); signals: 0.00 (traits 0.00), not sick; age 6.0; kept
          5. two good and one bad — rank 1 (no rules); signals: 0.33 (traits 0.33), not sick; age 5.0; kept
          6. one good — rank 1 (no rules); signals: 1.00 (traits 1.00), not sick; age 5.0; kept
    """, list: shareList, tableRanks: shareRanks, tableSignals: shareSignals);

Console.WriteLine($"{checks} checks, {mismatches} mismatches");
return mismatches == 0 ? 0 : 1;

Pawn MakePawn(string label, Gender gender, bool reproductive, float years)
{
    var pawn = new Pawn { LabelShort = label, gender = gender };
    pawn.ageTracker.AgeBiologicalTicks = (long)(years * TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = reproductive;
    return pawn;
}

void sorted(List<Pawn> list, string preference) =>
    sortBucket.Invoke(null, [list, ranks, signals, Enum.Parse(preferenceType, preference)]);

void SortWith(List<Pawn> list, Dictionary<Pawn, (int Rule, int RuleCount)> tableRanks,
    Dictionary<Pawn, (float Signal, string Parts, bool Sick)> tableSignals, string preference) =>
    sortBucket.Invoke(null, [list, tableRanks, tableSignals, Enum.Parse(preferenceType, preference)]);

// The order and its expectation in one line: ok, or MISMATCH with what was expected — a counted check.
void Judge(string name, string names, string expected)
{
    checks++;

    if (names != expected)
    {
        mismatches++;
    }

    Console.WriteLine($"{(names == expected ? "ok      " : "MISMATCH ")}{name}: {names}{(names == expected ? "" : $" (expected {expected})")}");
}

void Order(string name, string preference, string expected)
{
    var list = new List<Pawn>(pawns);
    sorted(list, preference);
    Judge(name, string.Join(", ", list.Select(pawn => pawn.LabelShort)), expected);
}

// The list sorted from the order it was given in; its expectation is written by the order of that list.
void OrderOf(string name, List<Pawn> list, Dictionary<Pawn, (int Rule, int RuleCount)> tableRanks,
    Dictionary<Pawn, (float Signal, string Parts, bool Sick)> tableSignals, string preference, string expected)
{
    SortWith(list, tableRanks, tableSignals, preference);
    Judge(name, string.Join(", ", list.Select(pawn => pawn.LabelShort)), expected);
}

void OrderTable(string name, List<Pawn> list, Dictionary<Pawn, (int Rule, int RuleCount)> tableRanks,
    Dictionary<Pawn, (float Signal, string Parts, bool Sick)> tableSignals, string preference)
{
    sortBucket.Invoke(null, [list, tableRanks, tableSignals, Enum.Parse(preferenceType, preference)]);
    Console.WriteLine($"random {name}: {preference}: {string.Join(", ", list.Select(pawn => pawn.LabelShort))}");
}

void Lines(string name, int removed, List<Pawn> dropped, Array? mixedBuckets, bool sexless, bool enabled, string expected, List<Pawn>? list = null,
    List<Pawn>? byProgress = null, Dictionary<Pawn, (int Rule, int RuleCount)>? tableRanks = null,
    Dictionary<Pawn, (float Signal, string Parts, bool Sick)>? tableSignals = null)
{
    var log = logConstructor.Invoke([enabled, null]);
    var text = Capture(() => logAnimals.Invoke(null,
        [list ?? ordered, removed, dropped, mixedBuckets, sexless, byProgress ?? [], tableRanks ?? ranks, tableSignals ?? signals, log]));

    if (enabled)
    {
        text += Capture(() => Require(logType.GetMethod("Write"), "Write")!.Invoke(log, [$"{(list ?? ordered).Count} of {(list ?? ordered).Count} animals"]));
    }

    text = text.Replace("\r\n", "\n").TrimEnd('\n');
    string wanted = expected.Replace("\r\n", "\n").TrimEnd('\n');
    checks++;

    if (text == wanted)
    {
        Console.WriteLine($"ok      {name}");
        return;
    }

    mismatches++;
    Console.WriteLine($"MISMATCH {name}\n  expected:\n{Indent(wanted)}\n  actual:\n{Indent(text)}");
}

string Capture(Action action)
{
    var writer = new StringWriter();
    Console.SetOut(writer);

    try
    {
        action();
    }
    finally
    {
        Console.SetOut(originalOut);
    }

    return writer.ToString();
}

static string Indent(string text) => string.Join("\n", text.Split('\n').Select(line => "    " + line));

static MethodInfo Require(MethodInfo? method, string what) => method ?? throw new MissingMethodException($"the mod assembly has no {what}");
