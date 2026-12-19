// The cull order (SlaughterListBuilder.SortBucket) and the per-animal log lines (SlaughterListBuilder.LogAnimals and
// SlaughterSelectionLog) on the real mod assembly outside the game: synthetic pawns of the stand-in game assembly
// with the ranks and the signals the build precomputes for them. The mod's methods are taken by reflection, so the
// same run works on the assembly before the change (it has no LogAnimals: only the order is printed). Build itself
// needs the vanilla manager and is not run. The per-animal lines: with buckets and without, for a kind with sexes and
// for a kind without them (sexless: no animal that has a sex names a bucket).
//   rank-log-check <mod assemblies dir>        (in the default set of Checks/run-all.sh)
using System.Reflection;
using Verse;

var mod = Assembly.LoadFrom(Path.Combine(args[0], "AnimalSlaughterManager.dll"));
var builder = mod.GetType("ASM.SlaughterListBuilder", throwOnError: true)!;
var logType = mod.GetType("ASM.SlaughterSelectionLog", throwOnError: true)!;
var bucketType = mod.GetType("ASM.CullBucket", throwOnError: true)!;
var preferenceType = mod.GetType("ASM.SlaughterPreference", throwOnError: true)!;
const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
var sortBucket = Require(builder.GetMethod("SortBucket", PrivateStatic), "SortBucket");
// The assembly before the change takes the rank as its value rather than as the rule and the rule count.
var rankValueType = sortBucket.GetParameters()[1].ParameterType.GetGenericArguments()[1];
var logAnimals = builder.GetMethod("LogAnimals", PrivateStatic);
var originalOut = Console.Out;
const long TicksPerYear = 3600000;

var animals = new (string Label, Gender Gender, bool Reproductive, float Years, int Rule, int RuleCount, int Good, int Bad, bool Sick)[]
{
    ("F", Gender.Female, true, 5.0f, -1, 0, 0, 0, true),
    ("G", Gender.Male, false, 1.0f, -1, 2, 0, 0, false),
    ("A", Gender.Female, true, 3.0f, -1, 3, 0, 0, false),
    ("E", Gender.Male, true, 0.1f, 2, 3, 0, 2, false),
    ("C", Gender.None, true, 0.5f, 2, 3, 0, 0, false),
    ("D", Gender.Female, false, 9.0f, 2, 3, 1, 0, false),
    ("B", Gender.Male, true, 1.0f, 0, 3, 0, 0, false),
};

var pawns = animals.Select(a => MakePawn(a.Label, a.Gender, a.Reproductive, a.Years)).ToList();
var ranks = new Dictionary<Pawn, (int Rule, int RuleCount)>();
var signals = new Dictionary<Pawn, (int Good, int Bad, bool Sick)>();

for (int i = 0; i < animals.Length; i++)
{
    ranks[pawns[i]] = (animals[i].Rule, animals[i].RuleCount);
    signals[pawns[i]] = (animals[i].Good, animals[i].Bad, animals[i].Sick);
}

Console.WriteLine($"{Path.GetFileName(args[0])}: {(logAnimals == null ? "the build before the per-animal lines" : "with the per-animal lines")}");

// The order: the same tables go to the old and the new assembly, so the two outputs can be diffed.
Console.WriteLine("--- order");
Order("youngest first: sick first, then the youngest, bad signals before none, good ones last, the top rule last",
    "YoungestFirst", "F, G, A, E, C, D, B");
Order("oldest first: the age tie flips", "OldestFirst", "F, A, G, E, C, D, B");

var random = new Random(20261205);

for (int table = 0; table < 300; table++)
{
    int count = random.Next(2, 13);
    var tablePawns = new List<Pawn>();
    var tableRanks = new Dictionary<Pawn, (int Rule, int RuleCount)>();
    var tableSignals = new Dictionary<Pawn, (int Good, int Bad, bool Sick)>();

    for (int i = 0; i < count; i++)
    {
        int rule = random.Next(-1, 5);
        var pawn = MakePawn($"a{i}", (Gender)random.Next(0, 3), random.Next(2) == 0, (float)random.Next(1, 200) / 10f);
        tablePawns.Add(pawn);
        tableRanks[pawn] = (rule, rule < 0 ? random.Next(0, 6) : random.Next(rule + 1, rule + 4));
        tableSignals[pawn] = (random.Next(3), random.Next(3), random.Next(2) == 0);
    }

    OrderTable($"random table {table}", tablePawns, tableRanks, tableSignals, table % 2 == 0 ? "YoungestFirst" : "OldestFirst", null);
}

if (logAnimals == null)
{
    return 0;
}

// The per-animal lines.
int checks = 0;
int mismatches = 0;

Console.WriteLine("--- animal lines");
var ordered = new List<Pawn>(pawns);
sorted(ordered, "YoungestFirst");
var deferred = new List<Pawn> { pawns[1] };
var buckets = Array.CreateInstance(bucketType, 4);
buckets.SetValue(Activator.CreateInstance(bucketType, Gender.Female, true, -1), 0);
buckets.SetValue(Activator.CreateInstance(bucketType, Gender.Female, false, -1), 1);
buckets.SetValue(Activator.CreateInstance(bucketType, Gender.Male, true, -1), 2);
buckets.SetValue(Activator.CreateInstance(bucketType, Gender.Male, false, -1), 3);
// The log of the release takes the map it is written for as its second constructor argument (null: no map); an assembly
// before it took the switch only.
var logConstructor = logType.GetConstructors().SingleOrDefault(c => c.GetParameters() is [var first, var second] && first.ParameterType == typeof(bool) && !second.ParameterType.IsValueType)
    ?? logType.GetConstructors().SingleOrDefault(c => c.GetParameters() is [var only] && only.ParameterType == typeof(bool))
    ?? throw new MissingMethodException("the mod assembly has no constructor SlaughterSelectionLog(bool) or (bool, Map)");
var logArity = logAnimals?.GetParameters().Length ?? 0; // 9 with «sexless», 8 before it

Lines("a bucket's own list: the first three are out, one of them deferred as pregnant", 3, deferred, null, false, true,
    """
    [Log.Message] [ASM] Slaughter list: 7 of 7 animals
          1. F — rank 1 (no rules); signals: good 0, bad 0, sick; age 5.0; culled
          2. G — rank 1 (no rule); signals: good 0, bad 0, not sick; age 1.0; deferred as pregnant
          3. A — rank 1 (no rule); signals: good 0, bad 0, not sick; age 3.0; culled
          4. E — rank 0.667 (rule 3 of 3); signals: good 0, bad 2, not sick; age 0.1; kept
          5. C — rank 0.667 (rule 3 of 3); signals: good 0, bad 0, not sick; age 0.5; kept
          6. D — rank 0.667 (rule 3 of 3); signals: good 1, bad 0, not sick; age 9.0; kept
          7. B — rank 0 (rule 1 of 3); signals: good 0, bad 0, not sick; age 1.0; kept
    """);
Lines("the total list: every animal names its bucket, a genderless one has none", 7, [], buckets, false, true,
    """
    [Log.Message] [ASM] Slaughter list: 7 of 7 animals
          1. F (females) — rank 1 (no rules); signals: good 0, bad 0, sick; age 5.0; culled
          2. G (males young) — rank 1 (no rule); signals: good 0, bad 0, not sick; age 1.0; culled
          3. A (females) — rank 1 (no rule); signals: good 0, bad 0, not sick; age 3.0; culled
          4. E (males) — rank 0.667 (rule 3 of 3); signals: good 0, bad 2, not sick; age 0.1; culled
          5. C — rank 0.667 (rule 3 of 3); signals: good 0, bad 0, not sick; age 0.5; culled
          6. D (females young) — rank 0.667 (rule 3 of 3); signals: good 1, bad 0, not sick; age 9.0; culled
          7. B (males) — rank 0 (rule 1 of 3); signals: good 0, bad 0, not sick; age 1.0; culled
    """);
if (logArity >= 9)
{
    Lines("a kind without sexes: the buckets are passed, but no animal that has a sex names one", 7, [], buckets, true, true,
        """
        [Log.Message] [ASM] Slaughter list: 7 of 7 animals
              1. F — rank 1 (no rules); signals: good 0, bad 0, sick; age 5.0; culled
              2. G — rank 1 (no rule); signals: good 0, bad 0, not sick; age 1.0; culled
              3. A — rank 1 (no rule); signals: good 0, bad 0, not sick; age 3.0; culled
              4. E — rank 0.667 (rule 3 of 3); signals: good 0, bad 2, not sick; age 0.1; culled
              5. C — rank 0.667 (rule 3 of 3); signals: good 0, bad 0, not sick; age 0.5; culled
              6. D — rank 0.667 (rule 3 of 3); signals: good 1, bad 0, not sick; age 9.0; culled
              7. B — rank 0 (rule 1 of 3); signals: good 0, bad 0, not sick; age 1.0; culled
        """);
}
Lines("nothing removed: every animal stays", 0, [], null, false, true,
    """
    [Log.Message] [ASM] Slaughter list: 7 of 7 animals
          1. F — rank 1 (no rules); signals: good 0, bad 0, sick; age 5.0; kept
          2. G — rank 1 (no rule); signals: good 0, bad 0, not sick; age 1.0; kept
          3. A — rank 1 (no rule); signals: good 0, bad 0, not sick; age 3.0; kept
          4. E — rank 0.667 (rule 3 of 3); signals: good 0, bad 2, not sick; age 0.1; kept
          5. C — rank 0.667 (rule 3 of 3); signals: good 0, bad 0, not sick; age 0.5; kept
          6. D — rank 0.667 (rule 3 of 3); signals: good 1, bad 0, not sick; age 9.0; kept
          7. B — rank 0 (rule 1 of 3); signals: good 0, bad 0, not sick; age 1.0; kept
    """);
Lines("the log switched off in the constructor: nothing is written", 3, deferred, null, false, false, "");
Lines("a pregnant female closing her bucket in Always mode: the mark instead of the rank", 3, deferred, null, false, true,
    """
    [Log.Message] [ASM] Slaughter list: 7 of 7 animals
          1. F — pregnant, closest to birth first; culled
          2. G — rank 1 (no rule); signals: good 0, bad 0, not sick; age 1.0; deferred as pregnant
          3. A — rank 1 (no rule); signals: good 0, bad 0, not sick; age 3.0; culled
          4. E — rank 0.667 (rule 3 of 3); signals: good 0, bad 2, not sick; age 0.1; kept
          5. C — rank 0.667 (rule 3 of 3); signals: good 0, bad 0, not sick; age 0.5; kept
          6. D — rank 0.667 (rule 3 of 3); signals: good 1, bad 0, not sick; age 9.0; kept
          7. B — rank 0 (rule 1 of 3); signals: good 0, bad 0, not sick; age 1.0; kept
    """, byProgress: [pawns[0]]);
Lines("an empty list: only the summary", 0, [], null, false, true, "[Log.Message] [ASM] Slaughter list: 0 of 0 animals", []);

Console.WriteLine($"{checks} checks, {mismatches} mismatches");
return mismatches == 0 ? 0 : 1;

Pawn MakePawn(string label, Gender gender, bool reproductive, float years)
{
    var pawn = new Pawn { LabelShort = label, gender = gender };
    pawn.ageTracker.AgeBiologicalTicks = (long)(years * TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = reproductive;
    return pawn;
}

// The dictionary of ranks as the assembly under test takes it.
object RankDictionary(Dictionary<Pawn, (int Rule, int RuleCount)> table) =>
    rankValueType == typeof(float)
        ? table.ToDictionary(pair => pair.Key, pair => pair.Value.Rule < 0 ? 1f : (float)pair.Value.Rule / pair.Value.RuleCount)
        : table;

void sorted(List<Pawn> list, string preference) =>
    sortBucket.Invoke(null, [list, RankDictionary(ranks), signals, Enum.Parse(preferenceType, preference)]);

void Order(string name, string preference, string expected)
{
    var list = new List<Pawn>(pawns);
    sorted(list, preference);
    string names = string.Join(", ", list.Select(pawn => pawn.LabelShort));
    Console.WriteLine($"{(names == expected ? "ok      " : "MISMATCH ")}{name}: {names}{(names == expected ? "" : $" (expected {expected})")}");
}

void OrderTable(string name, List<Pawn> list, Dictionary<Pawn, (int Rule, int RuleCount)> tableRanks,
    Dictionary<Pawn, (int Good, int Bad, bool Sick)> tableSignals, string preference, string? expected)
{
    sortBucket.Invoke(null, [list, RankDictionary(tableRanks), tableSignals, Enum.Parse(preferenceType, preference)]);
    string names = string.Join(", ", list.Select(pawn => pawn.LabelShort));
    Console.WriteLine($"random {name}: {preference}: {names}{(expected == null || names == expected ? "" : $" (expected {expected})")}");
}

void Lines(string name, int removed, List<Pawn> dropped, Array? mixedBuckets, bool sexless, bool enabled, string expected, List<Pawn>? list = null,
    List<Pawn>? byProgress = null)
{
    var log = logArity >= 9 ? logConstructor.Invoke([enabled, null]) : logConstructor.Invoke([enabled]);
    // Since the kind without sexes (sexless) LogAnimals takes it as its fifth argument: such a kind has no bucket for an
    // animal that has a sex. An assembly without it takes the eight arguments.
    object[] arguments = logArity >= 9
        ? [list ?? ordered, removed, dropped, mixedBuckets, sexless, byProgress ?? [], ranks, signals, log]
        : [list ?? ordered, removed, dropped, mixedBuckets, byProgress ?? [], ranks, signals, log];
    var text = Capture(() => logAnimals!.Invoke(null, arguments));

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
