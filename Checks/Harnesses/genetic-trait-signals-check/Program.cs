// The sources of the slaughter tie-breaker signal and the signal the core counts of them on the real mod and
// integration assemblies outside the game, by the names of the rules of Specs/slaughter-list.md:
//  «Сигналы по генетическим чертам» — GeneticTraitSlaughterSignals: the value of every genetic trait at the bounds of its
//    range, the wildness by the mod's own value (1 / max(value, 0.1)), the animal's mean without quantization, the
//    registration;
//  «Значение черт Animal Traits System» — TraitSlaughterSignals: the share of the animal's traits, the registration;
//  «Сигнал животного» — SlaughterListBuilder.GetSignals (by reflection): the weighted mean of the measurements — the
//    sources and the diseases — under the weights of the mod's settings, a source without data or failing on the call,
//    no sources, a value out of the range or not a number, the parts of the log line;
//  «Значение болезней» — the diseases as the last measurement: a sick animal is −1 in the signal and in the line;
//  «Веса измерений в настройках мода» — the signal by the weights: the weight of the diseases at 300 % and at 0, all the
//    weights 0, the ratio of the weights and not their sum, a source of another dimension at the default weight;
//  «Расклад выбора» — SlaughterListBuilder.DescribeSignals (by reflection): the text of the line of the cull choice;
//  «Кто режется первым», «Ранг», «Порядок по общему лимиту» — SlaughterListBuilder.SortBucket (by reflection as in
//    rank-log-check) with the signals the core counts from the real sources: the genetic traits alone, the traits
//    alone, both mods together.
// The process runs its part with both mods off, then starts itself with «ats-on», «ag-on» and «ag-on ats-on»: the
// registration classes run their static constructors once per process, as they do in the game.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AgStub=...] [-p:AtsStub=...] [-- ag-on] [ats-on]
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using AnimalGenetics;
using AnimalGenetics.HarmonyPatches;
using ASM;
using RimWorld;
using Verse;

bool agOn = args.Contains("ag-on");
bool atsOn = args.Contains("ats-on");

// The vanilla stats the mod makes genetic traits of; the mod's own stats exist with the mod alone.
StatDefOf.MoveSpeed = GenDefDatabase.Register(new StatDef { defName = "MoveSpeed", label = "move speed" });
StatDefOf.CarryingCapacity = GenDefDatabase.Register(new StatDef { defName = "CarryingCapacity", label = "carrying capacity" });
StatDefOf.MeatAmount = GenDefDatabase.Register(new StatDef { defName = "MeatAmount", label = "meat amount" });
StatDefOf.LeatherAmount = GenDefDatabase.Register(new StatDef { defName = "LeatherAmount", label = "leather amount" });
StatDefOf.Wildness = GenDefDatabase.Register(new StatDef { defName = "Wildness", label = "wildness" });

if (agOn)
{
    GenDefDatabase.Register(AnimalGenetics.AnimalGenetics.Health);
    GenDefDatabase.Register(AnimalGenetics.AnimalGenetics.Damage);
    GenDefDatabase.Register(AnimalGenetics.AnimalGenetics.GatherYield);

    ModsConfig.Active.Add(AgApi.PackageId);
}

if (atsOn)
{
    ModsConfig.Active.Add(AnimalTraitsSystemRegistration.PackageId);
}

// The traits of Animal Traits System — two good, four bad; a hediff of another mod, which is no trait of it; and a
// sickness, for the diseases of the core.
HediffDef Trait(string name, bool isBad) => new() { defName = $"AnimalTrait_{name}", label = name, isBad = isBad };

var goodA = Trait("GoodA", false);
var goodB = Trait("GoodB", false);
var badA = Trait("BadA", true);
var badB = Trait("BadB", true);
var badC = Trait("BadC", true);
var badD = Trait("BadD", true);
// The source reads the traits off the game's def database: the mod's content is there with the mod alone.
if (atsOn)
{
    DefDatabase<HediffDef>.AllDefsListForReading.AddRange([goodA, goodB, badA, badB, badC, badD]);
}
var foreign = new HediffDef { defName = "SomeOtherModTrait", label = "foreign", isBad = true };
var flu = new HediffDef { defName = "Flu", label = "flu", makesSickThought = true };

Constants.Rebuild();

// A kind the mod gathers from and one it does not: the yield genetic trait means something for the first alone.
var milkable = new ThingDef { defName = "MilkableKind" };
milkable.comps.Add(new CompProperties { compClass = typeof(MilkableStub) });
var plain = new ThingDef { defName = "PlainKind" };
AnimalGeneticsAssemblyLoader.GatherableTypes.AddRange([typeof(MilkableStub), typeof(ShearableStub)]);

var checks = 0;
var failures = 0;

void Check(string rule, string name, bool ok, string fact = "")
{
    checks++;

    if (!ok)
    {
        failures++;
    }

    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {rule}: {name}{(ok ? "" : " — " + fact)}");
}

// Specs/slaughter-list.md
const string geneticTraitRule = "Сигналы по генетическим чертам";
const string traitRule = "Значение черт Animal Traits System";
const string signalRule = "Сигнал животного";
const string weightsRule = "Веса измерений в настройках мода";
const string order = "Кто режется первым";
const string rankRule = "Ранг";
const string total = "Порядок по общему лимиту";
const string layout = "Расклад выбора";

bool IsNear(float value, float expected) => Math.Abs(value - expected) < 1e-6;

// An animal of the kind with the given genetic traits; a genetic trait without a record is the norm.
Pawn Named(string label, ThingDef? kind, params (StatDef GeneticTrait, float Value)[] geneticTraits)
{
    var pawn = new Pawn { LabelShort = label, def = kind! };

    foreach (var (geneticTrait, value) in geneticTraits)
    {
        Genes.SetGene(pawn, geneticTrait, value);
    }

    return pawn;
}

// An animal of the gatherable kind with every genetic trait of the mod at its worst (best: false) or its best (true), a
// whole deviation each: the wildness is counted the other way round (1 / value), so its worst is a value far over any
// the mod makes and its best is 0.
Pawn GenesAt(string label, bool best) => Named(label, milkable, [.. Constants.AffectedStats.Select(geneticTrait => (geneticTrait, AgApi.IsGeneticTraitInverted(geneticTrait) ? (best ? 0f : 1e9f) : (best ? 2f : 0f)))]);

// The animal with the traits of Animal Traits System added.
Pawn AddTraits(Pawn pawn, params HediffDef[] traits)
{
    foreach (var trait in traits)
    {
        pawn.health.hediffSet.hediffs.Add(new Hediff { def = trait });
    }

    return pawn;
}

Pawn MakePawn(string label, params HediffDef[] traits) => AddTraits(new Pawn { LabelShort = label }, traits);

Pawn Aged(Pawn pawn, float years)
{
    pawn.ageTracker.AgeBiologicalTicks = (long)(years * 3600000);
    return pawn;
}

// The game runs the static constructors of the registration classes.
RuntimeHelpers.RunClassConstructor(typeof(AnimalTraitsSystemRegistration).TypeHandle);
RuntimeHelpers.RunClassConstructor(typeof(AnimalGeneticsRegistration).TypeHandle);
var traitSources = ServiceRegistry.GetServices<IPawnSlaughterSignals>().OfType<TraitSlaughterSignals>().ToList();
var geneticTraitSources = ServiceRegistry.GetServices<IPawnSlaughterSignals>().OfType<GeneticTraitSlaughterSignals>().ToList();

if (!agOn && !atsOn)
{
    Console.WriteLine("--- Animal Traits System off, Animal Genetics off");
    Check(traitRule, "without Animal Traits System the source of the slaughter signals is not registered",
        traitSources.Count == 0, $"{traitSources.Count} source(s)");
    Check(geneticTraitRule, "without Animal Genetics the source of the slaughter signals is not registered",
        geneticTraitSources.Count == 0, $"{geneticTraitSources.Count} source(s)");
    Check(traitRule, "without Animal Traits System the source itself gives 0 for any animal",
        new TraitSlaughterSignals().GetSignals(MakePawn("a", badA, badB)) == 0f && new TraitSlaughterSignals().GetSignals(new Pawn()) == 0f);
    Check(geneticTraitRule, "without Animal Genetics the source itself gives 0 for any animal",
        new GeneticTraitSlaughterSignals().GetSignals(new Pawn()) == 0f && new GeneticTraitSlaughterSignals().GetSignals(Named("a", milkable, (StatDefOf.MeatAmount, 0f))) == 0f);

    // Every part with a mod runs in a fresh process: the static constructors run once. A child's exit code is its
    // count of failures.
    foreach (var part in new[] { "ats-on", "ag-on", "ag-on ats-on" })
    {
        using var child = Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { Arguments = part, UseShellExecute = false })!;
        child.WaitForExit();
        failures += child.ExitCode;
    }

    Console.WriteLine($"{checks} checks, {failures} failures");
    return failures;
}

if (atsOn)
{
    Console.WriteLine("--- Animal Traits System on");
    Check(traitRule, "with the mod active the source of the slaughter signals is registered — one",
        traitSources.Count == 1, $"{traitSources.Count} source(s)");
}

if (agOn)
{
    Console.WriteLine("--- Animal Genetics on");
    Check(geneticTraitRule, "with the mod active the source of the slaughter signals is registered — one",
        geneticTraitSources.Count == 1, $"{geneticTraitSources.Count} source(s)");
}

// The core by reflection: the signal of an animal from the sources, its text for the log line, the sort of a bucket.
const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
var builder = typeof(IPawnSlaughterSignals).Assembly.GetType("ASM.SlaughterListBuilder", throwOnError: true)!;
var coreSignals = builder.GetMethod("GetSignals", PrivateStatic)!;
var describeSignals = builder.GetMethod("DescribeSignals", PrivateStatic)!;

// The former name of the genetic trait — «gene» — alone as a word or at the head of a class name (ASM.GeneSlaughterSignals).
static bool HasGeneName(string text) => System.Text.RegularExpressions.Regex.IsMatch(text, @"(?<![A-Za-z0-9_])[Gg]ene(?![A-Za-z0-9_])|\bGene[A-Z]");
var sortBucket = builder.GetMethod("SortBucket", PrivateStatic)!;
var preferenceType = builder.GetMethod("GetPreference", PrivateStatic)!.ReturnType;

(float Signal, string Parts) Core(Pawn pawn, IReadOnlyList<IPawnSlaughterSignals> list, bool describe = true) =>
    ((float Signal, string Parts))coreSignals.Invoke(null, [pawn, list, describe])!;

// The signal as two fields: its value and the parts it names — the diseases are the last part, with the multiplier of
// a weight that is not the default behind its measurement.
string Shown(Pawn pawn, IReadOnlyList<IPawnSlaughterSignals> list, bool describe = true)
{
    try
    {
        var (value, parts) = Core(pawn, list, describe);
        return $"{value.ToString("0.####", CultureInfo.InvariantCulture)} | {parts}";
    }
    catch (TargetInvocationException exception)
    {
        // The core let a source's exception through: the check names it instead of stopping the run.
        return $"the core threw {exception.InnerException?.GetType().Name}: {exception.InnerException?.Message}";
    }
}

void Shows(string name, Pawn pawn, IReadOnlyList<IPawnSlaughterSignals> list, string expected, bool describe = true)
{
    var got = Shown(pawn, list, describe);
    Check(signalRule, name, got == expected, got);
}

// A source of the contract by a table: the value an animal is given, under the name the log line shows.
Source Fixed(string name, float value) => new(name, _ => value);

// The list sorted as the core sorts a bucket: every animal with the rule it matched (−1: none) of a list of the
// given length, its signals counted by the core from the sources, the age preference by name. Since the order by the
// next matched rules SortBucket takes the rules the animal matched (the one rule, none for −1) and whether the signals
// stand in the order — on, as with the mod's setting on.
string Order((Pawn Pawn, int Rule)[] animals, int ruleCount, IReadOnlyList<IPawnSlaughterSignals> list, string preference)
{
    var sorted = animals.Select(entry => entry.Pawn).ToList();
    var ranks = animals.ToDictionary(entry => entry.Pawn, entry => (entry.Rule < 0 ? Array.Empty<int>() : new[] { entry.Rule }, ruleCount));
    var signals = animals.ToDictionary(entry => entry.Pawn, entry => Core(entry.Pawn, list));
    sortBucket.Invoke(null, [sorted, ranks, signals, Enum.Parse(preferenceType, preference), true]);
    return string.Join(", ", sorted.Select(pawn => pawn.LabelShort));
}

void Orders(string name, (Pawn Pawn, int Rule)[] animals, int ruleCount, IReadOnlyList<IPawnSlaughterSignals> list, string preference, string expected)
{
    var got = Order(animals, ruleCount, list, preference);
    Check(preference == "YoungestFirst" ? order : total, name, got == expected, got);
}

if (atsOn && traitSources.Count == 1)
{
    var source = traitSources[0];
    float GetValue(Pawn pawn) => source.GetSignals(pawn);

    Check(traitRule, "the source is named «traits» for the log line", source.Name == "traits", source.Name);
    Check(traitRule, "an animal without traits gives 0", GetValue(new Pawn()) == 0f && GetValue(MakePawn("none")) == 0f, $"{GetValue(MakePawn("none"))}");
    Check(traitRule, "one bad trait gives −1", GetValue(MakePawn("a", badA)) == -1f, $"{GetValue(MakePawn("a", badA))}");
    Check(traitRule, "one good trait gives +1", GetValue(MakePawn("a", goodA)) == 1f, $"{GetValue(MakePawn("a", goodA))}");
    Check(traitRule, "a good trait and a bad one give 0 — level with the animal without traits", GetValue(MakePawn("a", goodA, badA)) == 0f,
        $"{GetValue(MakePawn("a", goodA, badA))}");
    Check(traitRule, "two good traits and a bad one give +1/3", IsNear(GetValue(MakePawn("a", goodA, goodB, badA)), 1f / 3),
        $"{GetValue(MakePawn("a", goodA, goodB, badA))}");
    Check(traitRule, "one good trait and four bad ones give −0.6", IsNear(GetValue(MakePawn("a", goodA, badA, badB, badC, badD)), -0.6f),
        $"{GetValue(MakePawn("a", goodA, badA, badB, badC, badD))}");
    Check(traitRule, "two bad traits and a good one give −1/3", IsNear(GetValue(MakePawn("a", goodA, badA, badB)), -1f / 3),
        $"{GetValue(MakePawn("a", goodA, badA, badB))}");
    Check(traitRule, "bad traits only give −1 and good ones only +1, whatever their number",
        GetValue(MakePawn("a", badA, badB, badC)) == -1f && GetValue(MakePawn("a", goodA, goodB)) == 1f);
    Check(traitRule, "a hediff of another mod is no trait: the animal with it alone gives 0", GetValue(MakePawn("a", foreign)) == 0f);
}

if (agOn && geneticTraitSources.Count == 1)
{
    var source = geneticTraitSources[0];
    float GetValue(Pawn pawn) => source.GetSignals(pawn);

    var health = AnimalGenetics.AnimalGenetics.Health;
    var meat = StatDefOf.MeatAmount;
    var wildness = StatDefOf.Wildness;
    var yieldGeneticTrait = AnimalGenetics.AnimalGenetics.GatherYield;
    // The genetic traits that give their own value: everything but the wildness, which the mod counts the other way round.
    var direct = Constants.AffectedStats.Where(geneticTrait => geneticTrait != wildness).ToList();
    Check(geneticTraitRule, "the genetic traits of the mod are eight; the wildness is the one the mod inverts, the yield one is its own",
        Constants.AffectedStats.Count == 8 && direct.Count == 7 && AgApi.IsGeneticTraitInverted(wildness) && direct.All(geneticTrait => !AgApi.IsGeneticTraitInverted(geneticTrait))
        && AgApi.IsYieldGeneticTrait(yieldGeneticTrait) && !AgApi.IsGeneticTraitInverted(null) && !AgApi.IsGeneticTraitInverted(yieldGeneticTrait),
        $"{string.Join(", ", Constants.AffectedStats.Select(geneticTrait => geneticTrait.defName))}");
    Check(geneticTraitRule, "the source is named «genetic traits» for the log line", source.Name == "genetic traits", source.Name);
    Check(geneticTraitRule, "the source's name and its class name carry the genetic trait and none of the former name «gene»",
        !HasGeneName(source.Name) && !HasGeneName(source.GetType().FullName!), $"{source.GetType().FullName}: {source.Name}");

    // One genetic trait away from the norm, the rest at it. The value is the mean of the deviations: a whole deviation of one
    // genetic trait of eight is an eighth.
    Check(geneticTraitRule, "an animal at the norm in every genetic trait gives 0", IsNear(GetValue(Named("norm", milkable, (meat, 1f))), 0f));

    void Bounds(string name, Func<StatDef, Pawn> make, float expected)
    {
        var wrong = direct.Where(geneticTrait => !IsNear(GetValue(make(geneticTrait)), expected)).Select(geneticTrait => $"{geneticTrait.defName} {GetValue(make(geneticTrait))}").ToArray();
        Check(geneticTraitRule, name, wrong.Length == 0, string.Join("; ", wrong));
    }

    Bounds("0 % of each of the seven direct genetic traits gives −1/8", geneticTrait => Named("a", milkable, (geneticTrait, 0f)), -1f / 8);
    Bounds("100 % of each direct genetic trait gives 0", geneticTrait => Named("a", milkable, (geneticTrait, 1f)), 0f);
    Bounds("200 % of each direct genetic trait gives +1/8", geneticTrait => Named("a", milkable, (geneticTrait, 2f)), 1f / 8);
    Bounds("above 200 % the deviation stays +1: 300 % gives 1/8", geneticTrait => Named("a", milkable, (geneticTrait, 3f)), 1f / 8);
    Bounds("under 0 % the deviation stays −1: −50 % gives −1/8", geneticTrait => Named("a", milkable, (geneticTrait, -0.5f)), -1f / 8);
    Bounds("between the bounds the deviation is linear: 130 % gives 0.3 / 8 = 0.0375", geneticTrait => Named("a", milkable, (geneticTrait, 1.3f)), 0.0375f);

    // The wildness is inverted: the source takes the value the mod itself counts by — 1 / max(value, 0.1), as its
    // MarketValueCalculator does — and the deviation from the norm by the common rule, cut to the range. One genetic trait
    // of eight: a whole deviation is an eighth of the source's value.
    void Wildness(string name, float value, float expected) =>
        Check(geneticTraitRule, name, IsNear(GetValue(Named("a", milkable, (wildness, value))), expected), $"{GetValue(Named("a", milkable, (wildness, value)))}");

    Wildness("the wildness is counted as the mod counts it, 1 / max(value, 0.1): 50 % gives 2, the deviation +1, in the mean +1/8", 0.5f, 1f / 8);
    Wildness("the wildness at the norm: 100 % gives 1, the deviation 0", 1f, 0f);
    Wildness("the wildness over the norm: 200 % gives 0.5, the deviation −0.5, in the mean −1/16", 2f, -1f / 16);
    Wildness("the wildness under the floor of the mod: 10 % gives 10, the deviation +1", 0.1f, 1f / 8);
    Wildness("the wildness at 0 % is under the floor too: the deviation +1", 0f, 1f / 8);
    Wildness("a negative value of a foreign save is under the floor too: −50 % gives the deviation +1", -0.5f, 1f / 8);
    Wildness("between the bounds the deviation is that of the mod's value: 80 % gives 1.25, the deviation +0.25, in the mean 0.03125", 0.8f, 0.03125f);
    Wildness("130 % gives 1 / 1.3, the deviation −0.230769, in the mean −0.028846", 1.3f, -0.0288462f);

    // The mean goes by the genetic traits the mod counts for the animal.
    Check(geneticTraitRule, "the yield genetic trait of a kind with nothing to gather is left out: 0 % gives 0",
        IsNear(GetValue(Named("a", plain, (yieldGeneticTrait, 0f))), 0f), $"{GetValue(Named("a", plain, (yieldGeneticTrait, 0f)))}");
    Check(geneticTraitRule, "of a kind with nothing to gather the mean is over seven genetic traits: meat 0 % gives −1/7",
        IsNear(GetValue(Named("a", plain, (meat, 0f))), -1f / 7), $"{GetValue(Named("a", plain, (meat, 0f)))}");
    Check(geneticTraitRule, "of an animal without a kind the yield genetic trait is left out too: meat 0 % gives −1/7",
        IsNear(GetValue(Named("a", null, (meat, 0f))), -1f / 7) && IsNear(GetValue(Named("a", null, (yieldGeneticTrait, 0f))), 0f),
        $"{GetValue(Named("a", null, (meat, 0f)))}");
    Check(geneticTraitRule, "of a gatherable kind the yield genetic trait counts: 0 % gives −1/8",
        IsNear(GetValue(Named("a", milkable, (yieldGeneticTrait, 0f))), -1f / 8), $"{GetValue(Named("a", milkable, (yieldGeneticTrait, 0f)))}");

    Constants.WildnessMode = false;
    Constants.Rebuild();
    Check(geneticTraitRule, "with the mod's wildness setting off the mean is over seven genetic traits: meat 0 % gives −1/7",
        IsNear(GetValue(Named("a", milkable, (meat, 0f))), -1f / 7), $"{GetValue(Named("a", milkable, (meat, 0f)))}");
    Check(geneticTraitRule, "with the mod's wildness setting off the wildness is not read: meat 0 % and wildness 0 % give −1/7",
        IsNear(GetValue(Named("a", milkable, (meat, 0f), (wildness, 0f))), -1f / 7), $"{GetValue(Named("a", milkable, (meat, 0f), (wildness, 0f)))}");
    Check(geneticTraitRule, "with the mod's wildness setting off a kind with nothing to gather leaves six genetic traits: meat 0 % gives −1/6",
        IsNear(GetValue(Named("a", plain, (meat, 0f))), -1f / 6), $"{GetValue(Named("a", plain, (meat, 0f)))}");
    Constants.WildnessMode = true;
    Constants.Rebuild();

    // An animal without a record of a genetic trait, and a record without a finite number.
    Check(geneticTraitRule, "an animal without a kind and without records gives 0", IsNear(GetValue(new Pawn()), 0f));
    Check(geneticTraitRule, "a value that is not a finite number gives no deviation: 0",
        IsNear(GetValue(Named("a", milkable, (meat, float.NaN))), 0f) && IsNear(GetValue(Named("a", milkable, (meat, float.PositiveInfinity))), 0f)
        && IsNear(GetValue(Named("a", milkable, (meat, float.NegativeInfinity))), 0f));
    Check(geneticTraitRule, "a value that is not a number is the norm in the mean with the others: meat NaN and health 0 % give −1/8",
        IsNear(GetValue(Named("a", milkable, (meat, float.NaN), (health, 0f))), -1f / 8), $"{GetValue(Named("a", milkable, (meat, float.NaN), (health, 0f)))}");

    // The mean, and no quantization: the contract gets it as it is.
    void Mean(string name, float expected, params (StatDef GeneticTrait, float Value)[] geneticTraits) =>
        Check(geneticTraitRule, name, IsNear(GetValue(Named("a", milkable, geneticTraits)), expected), $"{GetValue(Named("a", milkable, geneticTraits))}");

    Mean("two genetic traits at 80 % give −0.05", -0.05f, (health, 0.8f), (meat, 0.8f));
    Mean("health 130 %, wildness 50 % and meat 90 % give (0.3 + 1 − 0.1) / 8 = 0.15", 0.15f, (health, 1.3f), (wildness, 0.5f), (meat, 0.9f));
    Mean("health 200 % and meat 104 % give 0.13", 0.13f, (health, 2f), (meat, 1.04f));
    Mean("good and bad deviations cancel each other: health 200 % and meat 0 % give 0", 0f, (health, 2f), (meat, 0f));
    Mean("the inverted wildness cancels too: wildness 0 % (+1) and meat 0 % (−1) give 0", 0f, (wildness, 0f), (meat, 0f));
    Mean("the mean goes to the contract as it is, without quantization: meat −50 % gives −1/8 = −0.125", -0.125f, (meat, -0.5f));
    Mean("health 0 % and meat 130 % give (−1 + 0.3) / 8 = −0.0875", -0.0875f, (health, 0f), (meat, 1.3f));

    // The cull order of one rank with the signals the core counts from the real source. Build itself needs the vanilla
    // manager and is not run. The animals carry no trait of Animal Traits System: the source of the genetic traits alone.
    var genesOnly = ServiceRegistry.GetServices<IPawnSlaughterSignals>().OfType<GeneticTraitSlaughterSignals>().ToArray();
    float SignalOf(Pawn pawn) => Core(pawn, genesOnly).Signal;

    var worst = Aged(Named("worst", milkable, (meat, 0f)), 5.0f);
    var mild = Aged(Named("mild", milkable, (health, 0.7f)), 5.0f);
    var norm = Aged(Named("norm", milkable), 5.0f);
    var best = Aged(Named("best", milkable, (health, 2f)), 5.0f);
    Check(signalRule, "the core halves the value of one real source with the healthy animal's diseases (0): the worst −1/16, the mild −0.01875, the norm 0, the best 0.0625",
        IsNear(SignalOf(worst), -1f / 16) && IsNear(SignalOf(mild), -0.01875f) && IsNear(SignalOf(norm), 0f) && IsNear(SignalOf(best), 0.0625f),
        $"{SignalOf(worst)}; {SignalOf(mild)}; {SignalOf(norm)}; {SignalOf(best)}");
    Orders("of one rank the animal with the worst genetic traits is culled first, the best one last",
        [(best, -1), (worst, -1), (norm, -1), (mild, -1)], 0, genesOnly, "YoungestFirst", "worst, mild, norm, best");
    Orders("of one rank in a list with rules: the same by the signal",
        [(best, 2), (norm, 2), (worst, 2), (mild, 2)], 3, genesOnly, "YoungestFirst", "worst, mild, norm, best");

    // The rank decides before the signals: the lower the animal's priority, the earlier it goes, whatever its genetic traits.
    var lowRank = Aged(Named("lowRank", milkable, (health, 2f)), 5.0f);
    var highRank = Aged(Named("highRank", milkable, (meat, 0f)), 5.0f);
    Orders("the rank decides before the signals: the last rule's animal with the best genetic traits goes before the top rule's one with the worst",
        [(highRank, 0), (lowRank, 1)], 2, genesOnly, "YoungestFirst", "lowRank, highRank");
    Orders("the same from the other order of the list", [(lowRank, 1), (highRank, 0)], 2, genesOnly, "YoungestFirst", "lowRank, highRank");
    Orders("and in the total list", [(lowRank, 1), (highRank, 0)], 2, genesOnly, "OldestFirst", "lowRank, highRank");
    Check(rankRule, "an animal matching no rule ranks below every rule: it goes before the last rule's animal with worse genetic traits and before the top rule's one with the best",
        IsNear(SignalOf(highRank), -1f / 16) && Order([(highRank, -1), (lowRank, 1)], 2, genesOnly, "YoungestFirst") == "highRank, lowRank"
        && Order([(best, 0), (norm, -1)], 2, genesOnly, "YoungestFirst") == "norm, best");

    // Equal signals: the age decides, by the preference of the list.
    var young = Aged(Named("young", milkable), 3.0f);
    var old = Aged(Named("old", milkable), 9.0f);
    Orders("equal signals with the youngest first: the younger animal goes first", [(old, -1), (young, -1)], 0, genesOnly, "YoungestFirst", "young, old");
    Orders("equal signals in the total list: the elder animal goes first, whatever the list was given in", [(young, -1), (old, -1)], 0, genesOnly, "OldestFirst", "old, young");

    // The total list (the oldest first) still goes by the signals first.
    var oldBest = Aged(Named("oldBest", milkable, (health, 2f)), 9.0f);
    var youngWorst = Aged(Named("youngWorst", milkable, (meat, 0f)), 1.0f);
    Orders("in the total list the signals decide before the age: the young animal with the worst genetic traits goes before the old one with the best",
        [(oldBest, -1), (youngWorst, -1), (norm, -1)], 0, genesOnly, "OldestFirst", "youngWorst, norm, oldBest");
}

if (agOn && !atsOn)
{
    // The core with sources of the table: the weighted mean of their values and the diseases (0 for the healthy animal of
    // the table) under the equal default weights, and the parts the log line names — the sources first, the diseases last.
    var any = new Pawn();
    Shows("no sources: the signal is the diseases alone — 0 for the healthy animal", any, [], "0 | diseases 0.00");
    Shows("one source: its value halved by the healthy animal's diseases, the part names the source", any, [Fixed("traits", -1f)], "-0.5 | traits -1.00, diseases 0.00");
    Shows("a source without data gives 0 and stays in the mean", any, [Fixed("traits", -1f), Fixed("genetic traits", 0f)], "-0.3333 | traits -1.00, genetic traits 0.00, diseases 0.00");
    Shows("a trait −1 and genetic traits +1 give 0", any, [Fixed("traits", -1f), Fixed("genetic traits", 1f)], "0 | traits -1.00, genetic traits 1.00, diseases 0.00");
    Shows("a trait −1 and genetic traits +0.5 give −1/6", any, [Fixed("traits", -1f), Fixed("genetic traits", 0.5f)], "-0.1667 | traits -1.00, genetic traits 0.50, diseases 0.00");
    Shows("three sources are averaged together with the diseases: −1, 0 and +1 give 0", any, [Fixed("a", -1f), Fixed("b", 0f), Fixed("c", 1f)], "0 | a -1.00, b 0.00, c 1.00, diseases 0.00");
    Shows("three sources: +0.5, +0.5 and −1 give 0", any, [Fixed("a", 0.5f), Fixed("b", 0.5f), Fixed("c", -1f)], "0 | a 0.50, b 0.50, c -1.00, diseases 0.00");
    Shows("three thirds with the diseases give a quarter", any, [Fixed("a", 1f / 3), Fixed("b", 1f / 3), Fixed("c", 1f / 3)], "0.25 | a 0.33, b 0.33, c 0.33, diseases 0.00");
    Shows("the parts go in the order of the sources, the diseases last", any, [Fixed("z", 0.5f), Fixed("a", -0.5f)], "0 | z 0.50, a -0.50, diseases 0.00");
    Shows("a value over the range is cut to +1", any, [Fixed("a", 2f)], "0.5 | a 1.00, diseases 0.00");
    Shows("a value under the range is cut to −1", any, [Fixed("a", -3f)], "-0.5 | a -1.00, diseases 0.00");
    Shows("cut values are averaged as cut: 2 and −3 give 0", any, [Fixed("a", 2f), Fixed("b", -3f)], "0 | a 1.00, b -1.00, diseases 0.00");
    Shows("a value that is not a number is no data: NaN gives 0", any, [Fixed("a", float.NaN)], "0 | a 0.00, diseases 0.00");
    Shows("an infinity is no data too", any, [Fixed("a", float.PositiveInfinity), Fixed("b", float.NegativeInfinity)], "0 | a 0.00, b 0.00, diseases 0.00");
    Shows("a value that is not a number is the norm in the mean with the others", any, [Fixed("a", float.NaN), Fixed("b", -1f)], "-0.3333 | a 0.00, b -1.00, diseases 0.00");
    Shows("a negative zero is shown as the plain one", any, [Fixed("a", -0f)], "0 | a 0.00, diseases 0.00");
    Shows("without describing the animal carries the signal but no text", any, [Fixed("a", -1f)], "-0.5 | ", describe: false);
    Check(signalRule, "without describing the animal carries an empty text of the parts, not a missing one", Core(any, [Fixed("a", -1f)], describe: false).Parts == "", "the parts are null");
    Shows("a sick animal: the diseases are −1 in the signal and in the line, after the sources", MakePawn("sick", flu), [Fixed("a", 0.5f)], "-0.25 | a 0.50, diseases -1.00");

    // The weights of the measurements — the settings of the mod in place, the helper taking a weight by the measurement of
    // the source. The sources of the table name no measurement: at the default weight whatever the three say.
    var weights = new ASMSettings();
    weights.SetSignalWeight(SlaughterMeasurement.Diseases, 300);
    ASMMod.Settings = weights;
    Shows("the weight of the diseases at 300 %: a sick animal without sources is −1, the line names the multiplier ×3", MakePawn("sick", flu), [], "-1 | diseases -1.00 ×3");
    Shows("…a source at 0 against the diseases −1 at 300 %: −0.75", MakePawn("sick", flu), [Fixed("a", 0f)], "-0.75 | a 0.00, diseases -1.00 ×3");
    Check(weightsRule, "a source that named no measurement goes at the default weight: the weight of the diseases does not move it — −1 at 100 against 0 at 300 gives −0.25",
        Shown(any, [Fixed("a", -1f)]) == "-0.25 | a -1.00, diseases 0.00 ×3", Shown(any, [Fixed("a", -1f)]));
    weights.SetSignalWeight(SlaughterMeasurement.Diseases, 0);
    Shows("the weight of the diseases at 0: a sick animal is level with a healthy one — the trait alone counts, the line names ×0", MakePawn("sick", flu), [Fixed("a", -1f)], "-1 | a -1.00, diseases -1.00 ×0");
    Shows("…the diseases at 0 and a source at +1: the source alone", MakePawn("sick", flu), [Fixed("a", 1f)], "1 | a 1.00, diseases -1.00 ×0");
    weights.SetSignalWeight(SlaughterMeasurement.Diseases, 100);
    var badTraits = new Source("traits", _ => -1f, TraitSlaughterSignals.TraitsMeasurement);
    var normGenes = new Source("genetic traits", _ => 1f, GeneticTraitSlaughterSignals.GeneticTraitsMeasurement);
    weights.SetSignalWeight(TraitSlaughterSignals.TraitsMeasurement, 0);
    Shows("the weight of the traits at 0: a bad trait is left out, the healthy animal is 0", any, [badTraits], "0 | traits -1.00 ×0, diseases 0.00");
    weights.SetSignalWeight(TraitSlaughterSignals.TraitsMeasurement, 50);
    weights.SetSignalWeight(GeneticTraitSlaughterSignals.GeneticTraitsMeasurement, 200);
    Shows("the ratio of the weights and not their sum: the traits −1 at 50 %, the genetic traits +1 at 200 % and the diseases −1 at 100 % give 50/350 = 1/7", MakePawn("sick", flu), [badTraits, normGenes], "0.1429 | traits -1.00 ×0.5, genetic traits 1.00 ×2, diseases -1.00");
    weights.SetSignalWeight(TraitSlaughterSignals.TraitsMeasurement, 100);
    weights.SetSignalWeight(GeneticTraitSlaughterSignals.GeneticTraitsMeasurement, 400);
    weights.SetSignalWeight(SlaughterMeasurement.Diseases, 200);
    Shows("…the same weights doubled: the same signal", MakePawn("sick", flu), [badTraits, normGenes], "0.1429 | traits -1.00, genetic traits 1.00 ×4, diseases -1.00 ×2");
    weights.SetSignalWeight(TraitSlaughterSignals.TraitsMeasurement, 0);
    weights.SetSignalWeight(GeneticTraitSlaughterSignals.GeneticTraitsMeasurement, 0);
    weights.SetSignalWeight(SlaughterMeasurement.Diseases, 0);
    Shows("all the weights 0: the signal is 0 whatever the measurements say", MakePawn("sick", flu), [badTraits, normGenes], "0 | traits -1.00 ×0, genetic traits 1.00 ×0, diseases -1.00 ×0");
    ASMMod.Settings = null!;

    // A source that fails on the call is no data: 0 under the name of its type, in the mean with the others; the game's
    // log gets a line naming the type and the error (the stand-in logs every call: once per type is the game's own
    // ErrorOnce).
    var failing = new Source("fails", _ => throw new InvalidOperationException("the source is broken"));
    Log.Errors.Clear();
    Shows("a source that fails on the call is no data: 0 under the name of its type", any, [failing], "0 | Source 0.00, diseases 0.00");
    Shows("a failed source stays in the mean with the others", any, [Fixed("a", -1f), failing], "-0.3333 | a -1.00, Source 0.00, diseases 0.00");
    Shows("two failed sources are two measurements without data: −1, 0 and 0 with the diseases give −0.25", any, [Fixed("a", -1f), failing, failing], "-0.25 | a -1.00, Source 0.00, Source 0.00, diseases 0.00");
    Shows("a source whose name fails on the read is no data too, whatever value it would give", any, [new NameFails()], "0 | NameFails 0.00, diseases 0.00");
    Shows("a source whose measurement fails on the read is no data too: the dimension is read in the same try as the value", any, [new MeasurementFails()], "0 | MeasurementFails 0.00, diseases 0.00");
    Check(signalRule, "every failed call writes a line to the game's log: the type of the source and its error",
        Log.Errors.Count == 6 && Log.Errors.Count(line => line.Contains("Source") && line.Contains("the source is broken")) == 4
        && Log.Errors.Any(line => line.Contains("NameFails") && line.Contains("the name is broken"))
        && Log.Errors.Any(line => line.Contains("MeasurementFails") && line.Contains("the measurement is broken")),
        $"{Log.Errors.Count} line(s){(Log.Errors.Count == 0 ? "" : ": " + Log.Errors[0])}");
    Log.Errors.Clear();

    // The log line's text of the signal: the weighted mean, then the parts in brackets; the multiplier of a weight that
    // is not the default stands behind its measurement (GetSignals writes it into the parts).
    string Described(float value, string parts) =>
        (string)describeSignals.Invoke(null, [(value, parts)])!;

    Check(layout, "the log line of the cull choice: the signal, then the part of every measurement in brackets, the diseases last",
        Described(-0.5f, "traits -1.00, genetic traits 0.00, diseases 0.00") == "-0.50 (traits -1.00, genetic traits 0.00, diseases 0.00)"
        && Described(1f / 3, "traits 0.33, diseases 0.00") == "0.33 (traits 0.33, diseases 0.00)", $"{Described(-0.5f, "traits -1.00, genetic traits 0.00, diseases 0.00")}");
    Check(layout, "the multiplier of a weight stands behind its measurement",
        Described(-1f, "diseases -1.00 ×3") == "-1.00 (diseases -1.00 ×3)", $"{Described(-1f, "diseases -1.00 ×3")}");
}

if (agOn && atsOn && traitSources.Count == 1 && geneticTraitSources.Count == 1)
{
    Console.WriteLine("--- Animal Traits System and Animal Genetics on");
    IPawnSlaughterSignals[] traits = [traitSources[0]];
    var both = ServiceRegistry.GetServices<IPawnSlaughterSignals>().ToArray();

    // The traits alone as a source of the core, and the order by them.
    var oneBad = Aged(MakePawn("oneBad", badA), 5.0f);
    var good4bad = Aged(MakePawn("good4bad", goodA, badA, badB, badC, badD), 5.0f);
    var none = Aged(MakePawn("none"), 4.0f);
    var good1bad1 = Aged(MakePawn("good1bad1", goodA, badA), 6.0f);
    var twoGoodOneBad = Aged(MakePawn("twoGoodOneBad", goodA, goodB, badA), 5.0f);
    var oneGood = Aged(MakePawn("oneGood", goodA), 5.0f);
    Shows("by the real source of the traits: one bad trait −1 against the healthy animal's diseases — −0.5", oneBad, traits, "-0.5 | traits -1.00, diseases 0.00");
    Shows("one good and four bad −0.6 — −0.3", good4bad, traits, "-0.3 | traits -0.60, diseases 0.00");
    Shows("without traits 0", none, traits, "0 | traits 0.00, diseases 0.00");
    Shows("a good trait and a bad one 0", good1bad1, traits, "0 | traits 0.00, diseases 0.00");
    Shows("two good and one bad +1/3 — +1/6", twoGoodOneBad, traits, "0.1667 | traits 0.33, diseases 0.00");
    Shows("one good trait +1 — +0.5", oneGood, traits, "0.5 | traits 1.00, diseases 0.00");
    Orders("of one rank by the traits alone: one bad, one good and four bad, none — the younger of the two with 0 —, good and bad, two good and one bad, one good",
        [(oneGood, -1), (good1bad1, -1), (oneBad, -1), (twoGoodOneBad, -1), (good4bad, -1), (none, -1)], 0, traits, "YoungestFirst", "oneBad, good4bad, none, good1bad1, twoGoodOneBad, oneGood");
    Orders("one good and four bad (−0.6) are culled before the animal without traits (0), though that one is younger",
        [(none, -1), (good4bad, -1)], 0, traits, "YoungestFirst", "good4bad, none");
    Orders("with one trait the order is as before: the bad trait first, the good one last",
        [(oneGood, -1), (none, -1), (oneBad, -1)], 0, traits, "YoungestFirst", "oneBad, none, oneGood");

    // The diseases are a measurement of the signal (Specs/slaughter-list.md, «Значение болезней»): a sick animal with a
    // good trait is level with the healthy one without traits — 1 against −1 with the diseases 0 — and the age decides;
    // a sick animal without traits goes before the healthy one without traits by its smaller signal, whatever its age.
    var sickGood = Aged(AddTraits(MakePawn("sickGood", goodA), flu), 3.0f);
    var sickNone = Aged(AddTraits(MakePawn("sickNone"), flu), 9.0f);
    Shows("a sick animal with a good trait: 1 and −1 give 0 — level with the healthy animal without traits", sickGood, traits, "0 | traits 1.00, diseases -1.00");
    Shows("a sick animal without traits: −0.5", sickNone, traits, "-0.5 | traits 0.00, diseases -1.00");
    Orders("a sick animal with a good trait is level with the healthy one without traits: the younger one goes first",
        [(sickGood, -1), (none, -1)], 0, traits, "YoungestFirst", "sickGood, none");
    Orders("a sick animal without traits goes before the healthy one without traits, the elder one though it is: −0.5 against 0", [(none, -1), (sickNone, -1)], 0, traits, "YoungestFirst", "sickNone, none");

    // Both sources of the core: a trait sets the band, the genetic traits order the animals inside it.
    var badTraitWorstGenes = Aged(AddTraits(GenesAt("badTraitWorstGenes", false), badA), 5.0f);
    var noneWorstGenes = Aged(GenesAt("noneWorstGenes", false), 5.0f);
    var goodTraitWorstGenes = Aged(AddTraits(GenesAt("goodTraitWorstGenes", false), goodA), 4.0f);
    var badTraitBestGenes = Aged(AddTraits(GenesAt("badTraitBestGenes", true), badA), 6.0f);
    var noneBestGenes = Aged(GenesAt("noneBestGenes", true), 5.0f);
    var goodTraitBestGenes = Aged(AddTraits(GenesAt("goodTraitBestGenes", true), goodA), 5.0f);
    Shows("the core averages both real sources with the diseases: a bad trait and the worst genetic traits give −2/3", badTraitWorstGenes, both, "-0.6667 | traits -1.00, genetic traits -1.00, diseases 0.00");
    Shows("no traits and the worst genetic traits give −1/3", noneWorstGenes, both, "-0.3333 | traits 0.00, genetic traits -1.00, diseases 0.00");
    Shows("a good trait and the worst genetic traits give 0", goodTraitWorstGenes, both, "0 | traits 1.00, genetic traits -1.00, diseases 0.00");
    Shows("a bad trait and the best genetic traits give 0", badTraitBestGenes, both, "0 | traits -1.00, genetic traits 1.00, diseases 0.00");
    Shows("no traits and the best genetic traits give +1/3", noneBestGenes, both, "0.3333 | traits 0.00, genetic traits 1.00, diseases 0.00");
    Shows("a good trait and the best genetic traits give +2/3", goodTraitBestGenes, both, "0.6667 | traits 1.00, genetic traits 1.00, diseases 0.00");
    Orders("with both mods a trait sets the band and the genetic traits order the animals inside it: the worst of both, the worst genetic traits without traits, the two level at 0 by the age, the best genetic traits without traits, the best of both",
        [(goodTraitBestGenes, -1), (badTraitBestGenes, -1), (noneWorstGenes, -1), (goodTraitWorstGenes, -1), (noneBestGenes, -1), (badTraitWorstGenes, -1)], 0, both, "YoungestFirst",
        "badTraitWorstGenes, noneWorstGenes, goodTraitWorstGenes, badTraitBestGenes, noneBestGenes, goodTraitBestGenes");

    // Neither dimension outweighs the other: bad genetic traits with a good trait and good ones with a bad trait are level.
    var badGenesGoodTrait = Aged(AddTraits(GenesAt("badGenesGoodTrait", false), goodA), 6.0f);
    var goodGenesBadTrait = Aged(AddTraits(GenesAt("goodGenesBadTrait", true), badA), 4.0f);
    Check(signalRule, "bad genetic traits with a good trait and good ones with a bad trait are level: 0 and 0",
        Shown(badGenesGoodTrait, both) == "0 | traits 1.00, genetic traits -1.00, diseases 0.00" && Shown(goodGenesBadTrait, both) == "0 | traits -1.00, genetic traits 1.00, diseases 0.00",
        $"{Shown(badGenesGoodTrait, both)}; {Shown(goodGenesBadTrait, both)}");
    Orders("neither dimension outweighs the other: the two level animals are ordered by the age",
        [(badGenesGoodTrait, -1), (goodGenesBadTrait, -1)], 0, both, "YoungestFirst", "goodGenesBadTrait, badGenesGoodTrait");
    Orders("the same in the total list: the elder goes first", [(goodGenesBadTrait, -1), (badGenesGoodTrait, -1)], 0, both, "OldestFirst", "badGenesGoodTrait, goodGenesBadTrait");
}

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

// A source of the contract by a table: the value an animal is given, under the name the log line shows; the measurement it
// names — none by default: the default weight (SlaughterSignalWeightsHelper.GetWeight).
sealed class Source(string name, Func<Pawn, float> of, SlaughterMeasurement? measurement = null) : IPawnSlaughterSignals
{
    public string Name => name;

    public SlaughterMeasurement? Measurement => measurement;

    public float GetSignals(Pawn pawn) => of(pawn);
}

// A source whose measurement fails on the read; its value would be 0.5.
sealed class MeasurementFails : IPawnSlaughterSignals
{
    public string Name => "measurement fails";

    public SlaughterMeasurement? Measurement => throw new InvalidOperationException("the measurement is broken");

    public float GetSignals(Pawn pawn) => 0.5f;
}

// A source whose name fails on the read; its value would be 0.5.
sealed class NameFails : IPawnSlaughterSignals
{
    public string Name => throw new InvalidOperationException("the name is broken");

    public SlaughterMeasurement? Measurement => null;

    public float GetSignals(Pawn pawn) => 0.5f;
}

// The comps the table's gatherable kind is made of: the stand-in of the mod gathers from them.
class MilkableStub
{
}

class ShearableStub
{
}
