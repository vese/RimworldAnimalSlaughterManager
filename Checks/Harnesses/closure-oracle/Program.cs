// The closure validator of the trait group against a plain enumeration of every set of traits an animal may carry:
// four traits the rules may name (one per class «polarity × inheritability») and four no rule names. A rule is
// redundant when no set comes to it first; it exhausts the list when some set comes to it first and no set is
// left unmatched after it. Every ordered pair and triple of the 26 kinds of rules, then random longer lists, then
// a few lists through the whole validation of a bucket. The closure of the trait group must know inheritability
// (PR #50 / #51); before it the validator and the enumeration disagree.
//   bash closure-oracle/run.sh <worktree> [1.6|1.7] [random sets]   — or, by hand:
//   dotnet run --project closure-oracle -c Release -p:AsmDir=... -- <label> <off|ats|noinherit> [random sets]
using ASM;
using AnimalTraitExtension;
using Verse;

var label = args.Length > 0 ? args[0] : "dll";
var mode = args.Length > 1 ? args[1] : "off";
var randomSets = args.Length > 2 ? int.Parse(args[2]) : 20000;

if (mode != "off")
{
    LoadedModManager.Mods.Add(new ModContentPack { PackageId = "luved.animaltraits" });
    AnimalTraitsGameComponent.InheritanceChances["AnimalTrait_PosInh"] = 100;
    AnimalTraitsGameComponent.InheritanceChances["AnimalTrait_NegInh"] = 100;
}

var named = new[]
{
    GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_PosInh", isBad = false }),
    GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_NegInh", isBad = true }),
    GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_PosNon", isBad = false }),
    GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_NegNon", isBad = true }),
};
var foreign = GenDefDatabase.Register(new HediffDef { defName = "SomeOtherModTrait", isBad = false });

// The class of every trait of the world, by bit: the named ones as ATS's own answer says (the method the rule's
// Matches asks at run time; with ATS off or without a chance every trait is non-inheritable), the unnamed ones
// one of each.
int[] classes =
[
    .. named.Select(d => (d.isBad ? 1 : 0) | (TraitInheritability.Inheritable.Matches(d) ? 0 : 2)),
    0, 1, 2, 3,
];

var kinds = new List<Func<BasePriorityRule>>();
foreach (var has in new[] { true, false })
{
    foreach (var type in new[] { TraitType.Both, TraitType.Positive, TraitType.Negative })
    {
        foreach (var inheritability in new[] { TraitInheritability.Both, TraitInheritability.Inheritable, TraitInheritability.NonInheritable })
        {
            kinds.Add(() => new TraitGeneralPriorityRule { has = has, type = type, inheritability = inheritability });
        }
    }
}
foreach (var has in new[] { true, false })
{
    foreach (var def in named)
    {
        kinds.Add(() => new TraitPriorityRule { has = has, trait = def });
    }
}
var foreignKind = kinds.Count;
kinds.Add(() => new TraitPriorityRule { has = true, trait = foreign });

string Name(BasePriorityRule rule) => rule switch
{
    TraitGeneralPriorityRule g => $"general({(g.has ? "has" : "no")}, {g.type}, {g.inheritability})",
    TraitPriorityRule s => $"specific({(s.has ? "has" : "no")}, {s.trait?.defName})",
    _ => rule.GetType().Name,
};

// A general rule's filters asked one by one; a specific one — whether the trait is carried.
bool Fits(TraitGeneralPriorityRule g, int cls) =>
    (g.type == TraitType.Both || ((cls & 1) == 1) == (g.type == TraitType.Negative))
    && (g.inheritability == TraitInheritability.Both || ((cls & 2) == 2) == (g.inheritability == TraitInheritability.NonInheritable));

bool Matches(BasePriorityRule rule, int set)
{
    switch (rule)
    {
        case TraitGeneralPriorityRule g:
            for (int b = 0; b < classes.Length; b++)
            {
                if ((set & (1 << b)) != 0 && Fits(g, classes[b]))
                {
                    return g.has;
                }
            }

            return !g.has;
        case TraitPriorityRule { trait: not null } s:
            int bit = Array.IndexOf(named, s.trait);
            return bit >= 0 && ((set & (1 << bit)) != 0) == s.has;
        default:
            return false;
    }
}

var sets = 1 << classes.Length;

// First matching rule of every set; -1 when none.
int[] FirstOfEverySet(BasePriorityRule[] rules)
{
    var first = new int[sets];

    for (int set = 0; set < sets; set++)
    {
        first[set] = -1;

        for (int i = 0; i < rules.Length && first[set] < 0; i++)
        {
            if (Matches(rules[i], set))
            {
                first[set] = i;
            }
        }
    }

    return first;
}

var failures = 0;
var checkedSets = 0;

// The validator against the enumeration; the first mismatch is returned.
string? Check(BasePriorityRule[] rules, bool verbose)
{
    var n = rules.Length;
    var gotRedundant = new bool[n];
    var gotExhausts = new bool[n];
    var closers = new int[n][];

    var group = new AnimalTraitSet();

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
            // of its row and its number.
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

    var first = FirstOfEverySet(rules);
    var matched = 0;

    for (int i = 0; i < n; i++)
    {
        int mine = first.Count(f => f == i);
        matched += mine;
        // A rule about a trait that is not one of ATS's is no state of the group: the closure says nothing of it.
        var ofAts = rules[i] is not TraitPriorityRule { trait: not null } s || AtsApi.IsAnimalTraitDef(s.trait);
        // A rule with a twin carries the duplicate message alone, marked redundant or not: the enumeration expects nothing of it.
        var redundant = mine == 0 && ofAts && !rules.Where((_, j) => j != i).Any(rule => rule.IsDuplicate(rules[i]));
        var exhausts = mine > 0 && matched == sets;

        if (redundant != gotRedundant[i])
        {
            return $"rule {i + 1} {Name(rules[i])}: {(gotRedundant[i] ? "" : "not ")}marked redundant, the enumeration says {(redundant ? "" : "not ")}redundant";
        }

        if (exhausts != gotExhausts[i])
        {
            return $"rule {i + 1} {Name(rules[i])}: {(gotExhausts[i] ? "" : "not ")}marked exhausting, the enumeration says {(exhausts ? "" : "not ")}exhausting";
        }
    }

    // The rules a redundant rule names must alone leave it nothing: every set it matches is matched by one of them.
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

    if (verbose)
    {
        Console.WriteLine($"  ok: [{string.Join(", ", rules.Select(Name))}] -> {rules.Where((r, i) => gotRedundant[i] || gotExhausts[i]).Select((r, i) => $"{i + 1} {(gotRedundant[i] ? "redundant by " + string.Join(", ", closers[i]) : "")}{(gotExhausts[i] ? "exhausts" : "")}").DefaultIfEmpty("nothing").Aggregate((a, b) => a + "; " + b)}");
    }

    return null;
}

void Run(string part, IEnumerable<BasePriorityRule[]> lists)
{
    var partSets = 0;
    var partFailures = 0;

    foreach (var rules in lists)
    {
        partSets++;
        var mismatch = Check(rules, false);

        if (mismatch != null)
        {
            partFailures++;

            if (partFailures <= 6)
            {
                Console.WriteLine($"MISMATCH {part}: [{string.Join(", ", rules.Select(Name))}] -> {mismatch}");
            }
        }
    }

    checkedSets += partSets;
    failures += partFailures;
    Console.WriteLine($"{part}: {partSets} sets, {partFailures} mismatches");
}

BasePriorityRule[] Rules(params int[] ks) => [.. ks.Select(k => kinds[k]())];

var count = kinds.Count;
var pairsAndTriples = new List<BasePriorityRule[]>();

for (int a = 0; a < count; a++)
{
    for (int b = a; b < count; b++)
    {
        pairsAndTriples.Add(Rules(a, b));

        for (int c = b; c < count; c++)
        {
            pairsAndTriples.Add(Rules(a, b, c));
        }
    }
}

var quadruples = new List<BasePriorityRule[]>();

for (int a = 0; a < count - 1; a++)
{
    for (int b = a; b < count - 1; b++)
    {
        for (int c = b; c < count - 1; c++)
        {
            for (int d = c; d < count - 1; d++)
            {
                quadruples.Add(Rules(a, b, c, d));
            }
        }
    }
}

Run("pairs and triples", pairsAndTriples);
Run("quadruples without the foreign rule", quadruples);

var random = new Random(20261209);
Run("random lists of 4 to 8 rules", Enumerable.Range(0, randomSets).Select(_ => Rules([.. Enumerable.Range(0, random.Next(4, 9)).Select(_ => random.Next(count))])));

// A few lists through the whole validation of a bucket: duplicates and the pairwise coverage included.
TraitGeneralPriorityRule General(bool has, TraitType type, TraitInheritability inheritability = TraitInheritability.Both) => new() { has = has, type = type, inheritability = inheritability };
TraitPriorityRule Specific(bool has, HediffDef trait) => new() { has = has, trait = trait };
const TraitInheritability Inh = TraitInheritability.Inheritable, Non = TraitInheritability.NonInheritable;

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
Table("no inheritable + no non-inheritable positive + no non-inheritable negative = no trait", [General(false, TraitType.Both, Inh), General(false, TraitType.Positive, Non), General(false, TraitType.Negative, Non), General(false, TraitType.Both)], 1);
Table("has inheritable + has non-inheritable positive + has non-inheritable negative = has any", [General(true, TraitType.Both, Inh), General(true, TraitType.Positive, Non), General(true, TraitType.Negative, Non), General(true, TraitType.Both)], 1);
Table("has inheritable positive + has inheritable negative + has non-inheritable = has any", [General(true, TraitType.Positive, Inh), General(true, TraitType.Negative, Inh), General(true, TraitType.Both, Non), General(true, TraitType.Both)], 1);
Table("has inheritable positive + has inheritable negative + has non-inheritable, then no trait: exhausts", [General(true, TraitType.Positive, Inh), General(true, TraitType.Negative, Inh), General(true, TraitType.Both, Non), General(false, TraitType.Both)], 1);
Table("the same three, then has any: redundant; then no trait: exhausts", [General(true, TraitType.Positive, Inh), General(true, TraitType.Negative, Inh), General(true, TraitType.Both, Non), General(true, TraitType.Both), General(false, TraitType.Both)], 2);
Table("no trait under no inheritable: redundant", [General(false, TraitType.Both, Inh), General(false, TraitType.Both, Non), General(false, TraitType.Both)], 1);
Table("has positive by halves, then has negative inheritable, then has any: a non-inheritable negative trait is still left", [General(true, TraitType.Positive, Inh), General(true, TraitType.Positive, Non), General(true, TraitType.Negative, Inh), General(true, TraitType.Both)], 0);
Table("has all four classes by name, then has any: the last is redundant", [General(true, TraitType.Positive, Inh), General(true, TraitType.Positive, Non), General(true, TraitType.Negative, Inh), General(true, TraitType.Negative, Non), General(true, TraitType.Both)], 1);
Table("has inheritable positive above has any: nothing is redundant", [General(true, TraitType.Positive, Inh), General(true, TraitType.Both)], 0);
Table("has inheritable + two non-inheritable halves, then a specific trait, then has any: both lower ones are redundant", [General(true, TraitType.Both, Inh), General(true, TraitType.Positive, Non), General(true, TraitType.Negative, Non), Specific(true, named[1]), General(true, TraitType.Both)], 2);
Table("no positive, no negative, then a specific negative trait: an animal with it and an unnamed positive one is left", [General(false, TraitType.Positive), General(false, TraitType.Negative), Specific(true, named[3])], 0);
Table("no positive, no negative, then a specific trait of each polarity: both still work", [General(false, TraitType.Positive), General(false, TraitType.Negative), Specific(true, named[2]), Specific(true, named[3])], 0);
Table("no non-inheritable, then a specific missing non-inheritable trait: another one may be carried", [General(false, TraitType.Both, Non), Specific(false, named[3])], 0);
Table("no inheritable trait, then a specific missing inheritable one: the trait may be absent next to another", [General(false, TraitType.Both, Inh), Specific(false, named[1])], 0);
Table("a specific trait missing, then carried: exhausts", [Specific(false, named[0]), Specific(true, named[0])], 1);

Console.WriteLine($"{checkedSets} enumerated lists, {failures} failures ({label}, ATS {mode})");
return failures;
