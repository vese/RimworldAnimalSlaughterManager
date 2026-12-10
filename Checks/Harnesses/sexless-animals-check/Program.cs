// The kinds without a sex and the kinds whose animals never get pregnant, run on the real mod assembly outside the
// game: what the mod reads of a kind (KindSex), the buckets and titles a kind's settings are split by, the slaughter
// list the engine builds for such kinds end to end — SlaughterListBuilder.Build against the stand-in's vanilla config
// and readiness check — the manager table's counts, the notices of the pregnancy rule and of a sexed scope, and what
// the add menu and the scope menu offer. Not here: the drawing of the table's rows and of the kind's window.
// The game's assembly is a stand-in (asm-stub).
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using ASM;
using RimWorld;
using Verse;

var failures = 0;
var checks = 0;

// What a check compares; null is a value a notice may give.
void Check(string name, object? actual, object? expected)
{
    checks++;
    var same = Equals(actual, expected);

    if (!same)
    {
        failures++;
    }

    // A notice of two parts shows its line break; null reads "null".
    string Show(object? value) => (value?.ToString() ?? "null").Replace("\n", "\\n");
    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {Show(actual)}{(same ? "" : $", expected [{Show(expected)}]")}");
}

// What the game logs in red must not appear where the game would show none: the check counts the lines.
void CheckNoErrors(string name)
{
    Check(name, Log.Errors.Count, 0);
    Log.Errors.Clear();
}

const BindingFlags StaticPrivate = BindingFlags.NonPublic | BindingFlags.Static;

// The two notices as the stand-in's translator gives a text: its key. Constants here, not ASMKeys' — the build before
// the kinds without a sex has no such members to compile against.
const string PregnancyImpossibleTip = "ASM.PregnancyImpossibleTip";
const string GenderScopeSexlessTip = "ASM.GenderScopeSexlessTip";

var mod = typeof(PregnancyPriorityRule).Assembly;
// The build before the kinds without a sex has neither: its run shows the engine as it was, the rest is skipped.
var kindSex = mod.GetType("ASM.KindSex");
var scopeOptions = typeof(ConditionSpecialRulesSource).GetMethod("GenderScopeOptions", StaticPrivate);

// The kinds of the tables. Vanilla's stages — a baby and a juvenile that cannot breed, an adult that can — unless
// said otherwise; the age a stage starts at plays no part in the engine.
ThingDef Kind(string name, bool hasGenders = true, Gender forceGender = Gender.None, params bool[] stages)
{
    var def = new ThingDef { defName = name, label = name.ToLowerInvariant() };
    def.race = new RaceProperties
    {
        hasGenders = hasGenders,
        forceGender = forceGender,
        lifeStageAges = [.. stages.Select(flag => new LifeStageAge { def = new LifeStageDef { reproductive = flag } })]
    };
    return def;
}

var cow = Kind("Cow", stages: [false, false, true]);
// Lumenlisk's: no sexes, the same three stages.
var lumen = Kind("Lumen", hasGenders: false, stages: [false, false, true]);
// Vanilla's insects: sexes, but no stage they can breed at.
var insect = Kind("Insect", stages: [false, false, false]);
// Vanilla's hive queen: the game generates every one as a female.
var queen = Kind("Queen", forceGender: Gender.Female, stages: [false, false, true]);
var stallion = Kind("Stallion", forceGender: Gender.Male, stages: [false, false, true]);
var noStages = Kind("NoStages", stages: []);
var rock = new ThingDef { defName = "Rock", label = "rock" };

if (kindSex == null)
{
    Console.WriteLine("the build before KindSex: what it reads of a kind, the buckets' titles and the scope menu are not asked");
}
else
{
    Console.WriteLine("what the mod reads of a kind");
    var isSexless = kindSex.GetMethod("IsSexless", BindingFlags.Public | BindingFlags.Static)!;
    var canGetPregnant = kindSex.GetMethod("CanGetPregnant", BindingFlags.Public | BindingFlags.Static)!;
    string Read(ThingDef? kind) => $"{(bool)isSexless.Invoke(null, [kind])!}/{(bool)canGetPregnant.Invoke(null, [kind])!}";

    Check("a sexed kind: has sexes, gets pregnant", Read(cow), "False/True");
    Check("a kind without a sex: no sexes, no pregnancy", Read(lumen), "True/False");
    Check("a kind with sexes but no stage to breed at", Read(insect), "False/False");
    Check("a kind the game generates as females only", Read(queen), "False/True");
    Check("a kind the game generates as males only", Read(stallion), "False/False");
    Check("a kind without a stage listed", Read(noStages), "False/False");
    Check("no kind: nothing to notice", Read(null), "False/True");
    Check("a def that is not an animal's", Read(rock), "False/True");
}

if (kindSex != null)
{
    Console.WriteLine("the buckets a kind's settings are split by");
    // By reflection too: the build before the kinds without a sex has neither method.
    var getBuckets = typeof(KindPrioritySettings).GetMethod("GetBuckets", BindingFlags.Public | BindingFlags.Static)!;
    var getTitle = typeof(KindPrioritySettings).GetMethod("GetTitle", BindingFlags.Public | BindingFlags.Static)!;
    string Buckets(ThingDef? kind) => string.Join(" ", ((IReadOnlyList<(bool Male, bool Adult)>)getBuckets.Invoke(null, [kind])!)
        .Select(bucket => $"{(bucket.Male ? "males" : "not males")}/{(bucket.Adult ? "adults" : "young")}: {getTitle.Invoke(null, [kind, bucket])}"));

    Check("a sexed kind: the four, titled by sex and age", Buckets(cow),
        "males/adults: ASM.AdultMales males/young: ASM.YoungMales not males/adults: ASM.AdultFemales not males/young: ASM.YoungFemales");
    Check("a kind without a sex: the two not-male ones, titled by age", Buckets(lumen),
        "not males/adults: ASM.Adults not males/young: ASM.Young");
    Check("without a kind — the global settings: the four", Buckets(null),
        "males/adults: ASM.AdultMales males/young: ASM.YoungMales not males/adults: ASM.AdultFemales not males/young: ASM.YoungFemales");
}

PawnRelationDefOf.Bond = new PawnRelationDef { defName = "Bond", label = "bond" };
HediffDefOf.Pregnant = new HediffDef { defName = "Pregnant", label = "pregnant" };
var bond = PawnRelationDefOf.Bond;
int nextId = 1;

// A colony animal of the kind: its sex, whether its stage can breed, its age in years, and how many bonds it has.
Pawn Animal(ThingDef kind, string name, Gender gender, bool reproductive, float years, int bonds = 0)
{
    var pawn = new Pawn { def = kind, LabelShort = name, gender = gender, thingIDNumber = nextId++ };
    pawn.ageTracker.AgeBiologicalTicks = (long)(years * GenDate.TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = reproductive;

    if (bonds > 0)
    {
        pawn.relations.Counts[bond] = bonds;
    }

    return pawn;
}

void MakePregnant(Pawn pawn) => pawn.health.hediffSet.hediffs.Add(new Hediff { def = HediffDefOf.Pregnant! });

// A kind without a sex: three adults and three young, named by their age in years.
List<Pawn> LumenHerd() =>
[
    Animal(lumen, "A5", Gender.None, true, 5f),
    Animal(lumen, "A3", Gender.None, true, 3f),
    Animal(lumen, "A1", Gender.None, true, 1f),
    Animal(lumen, "Y09", Gender.None, false, 0.9f),
    Animal(lumen, "Y05", Gender.None, false, 0.5f),
    Animal(lumen, "Y02", Gender.None, false, 0.2f),
];

// The herd and a sixth adult — a pregnancy another mod gave it.
List<Pawn> HerdWithPregnant()
{
    var herd = LumenHerd();
    var given = Animal(lumen, "P6", Gender.None, true, 6f);
    MakePregnant(given);
    herd.Add(given);
    return herd;
}

// Vanilla's config of the kind: the limits (-1 — none) and the two flags.
AutoSlaughterConfig Config(ThingDef animal, int total = -1, int males = -1, int malesYoung = -1, int females = -1, int femalesYoung = -1, bool bonded = false, bool pregnant = false) => new()
{
    animal = animal,
    maxTotal = total,
    maxMales = males,
    maxMalesYoung = malesYoung,
    maxFemales = females,
    maxFemalesYoung = femalesYoung,
    allowSlaughterBonded = bonded,
    allowSlaughterPregnant = pregnant
};

KindPrioritySettings Lists(SlaughterSettings settings, ThingDef kind) => settings.GetKindSettings(kind).prioritySettings;

ConditionProtectRule KeepBonded(int count) => new() { condition = new BondPriorityRule { has = true }, keepCount = count };

// The engine's list, by name, and — under verbose logging — its breakdown as one text.
(string Names, string Text) Build(List<Pawn> pawns, SlaughterSettings settings, bool log, params AutoSlaughterConfig[] configs)
{
    var manager = new AutoSlaughterManager { configs = [.. configs] };
    var selectionLog = new SlaughterSelectionLog(log);
    var writer = new StringWriter();
    var original = Console.Out;
    Console.SetOut(writer);
    List<Pawn> list;

    try
    {
        list = SlaughterListBuilder.Build(pawns, settings, manager, selectionLog);
        selectionLog.Write($"{list.Count} of {pawns.Count} animals");
    }
    finally
    {
        Console.SetOut(original);
    }

    return (string.Join(", ", list.Select(pawn => pawn.LabelShort)), writer.ToString().Replace("\r\n", "\n").TrimEnd('\n'));
}

string Run(List<Pawn> pawns, SlaughterSettings settings, params AutoSlaughterConfig[] configs) => Build(pawns, settings, false, configs).Names;

Console.WriteLine("the engine: a kind without a sex");
var herd = LumenHerd();
Check("two buckets — adults and young — cut by the females' limits", Run(herd, new SlaughterSettings(), Config(lumen, females: 1, femalesYoung: 1)), "A5, A3, Y09, Y05");
Check("the males' limits do not touch it", Run(herd, new SlaughterSettings(), Config(lumen, males: 0, malesYoung: 0)), "");
Check("the total limit counts its animals, the oldest first", Run(herd, new SlaughterSettings(), Config(lumen, total: 2)), "A5, A3, A1, Y09");
Check("a kind without limits is not cut", Run(herd, new SlaughterSettings(), Config(lumen)), "");

herd = LumenHerd();
herd[1].relations.Counts[bond] = 1;
var settings = new SlaughterSettings();
Lists(settings, lumen).Add(male: false, adult: true, new BondPriorityRule { has = true });
Check("the not-male adults list ranks its adults: the bonded one is kept", Run(herd, settings, Config(lumen, females: 1, bonded: true)), "A5, A1");
settings = new SlaughterSettings();
Lists(settings, lumen).Add(male: true, adult: true, new BondPriorityRule { has = true });
Check("the males' lists do not rank them", Run(herd, settings, Config(lumen, females: 1, bonded: true)), "A5, A3");

herd = LumenHerd();
herd[3].relations.Counts[bond] = 1;
settings = new SlaughterSettings();
Lists(settings, lumen).Add(male: false, adult: false, new BondPriorityRule { has = true });
Check("the not-male young list ranks its young", Run(herd, settings, Config(lumen, femalesYoung: 1, bonded: true)), "Y05, Y02");
Check("and leaves the adults alone", Run(herd, settings, Config(lumen, females: 1, bonded: true)), "A5, A3");

settings = new SlaughterSettings();
settings.GetKindSettings(lumen).preferenceSettings.Set(male: false, adult: true, SlaughterPreference.YoungestFirst);
Check("the not-male adults' age direction orders its adults", Run(LumenHerd(), settings, Config(lumen, females: 1)), "A1, A3");
settings = new SlaughterSettings();
settings.GetKindSettings(lumen).preferenceSettings.Set(male: true, adult: true, SlaughterPreference.YoungestFirst);
Check("the males' age direction does not", Run(LumenHerd(), settings, Config(lumen, females: 1)), "A5, A3");

// The protection rules keep A3, the bonded adult: it takes a slot of its bucket and of the total limit.
herd = LumenHerd();
herd[1].relations.Counts[bond] = 1;
settings = new SlaughterSettings();
settings.GetKindSettings(lumen).specialRules.protectRules.Add([KeepBonded(1)]);
Check("a protected animal takes a slot of its bucket's limit", Run(herd, settings, Config(lumen, females: 2)), "A5");
Check("and one of the total limit", Run(herd, settings, Config(lumen, total: 2)), "A5, A1, Y09, Y05");

// The game reads a kind's fixedGender before the race's hasGenders: a kind without sexes may still get animals of
// a sex. Such animals are in none of the kind's buckets and count toward the total limit only.
herd = LumenHerd();
herd.Add(Animal(lumen, "M4", Gender.Male, true, 4f));
herd.Add(Animal(lumen, "m07", Gender.Male, false, 0.7f));
herd.Add(Animal(lumen, "F6", Gender.Female, true, 6f));
herd.Add(Animal(lumen, "f04", Gender.Female, false, 0.4f));
Check("animals the kind has a sex for are outside its buckets", Run(herd, new SlaughterSettings(), Config(lumen, females: 0, femalesYoung: 0)), "A5, A3, A1, Y09, Y05, Y02");
Check("the males' limits do not reach the males", Run(herd, new SlaughterSettings(), Config(lumen, males: 0, malesYoung: 0)), "");
Check("they count toward the total limit only", Run(herd, new SlaughterSettings(), Config(lumen, total: 1)), "F6, A5, M4, A3, A1, Y09, m07, Y05, f04");
var breakdown = Build(herd, new SlaughterSettings(), true, Config(lumen, total: 1)).Text;
Check("and the breakdown names no bucket for them", breakdown.Contains("M4 — rank") && !breakdown.Contains("M4 ("), true);

herd = LumenHerd();
var givenFemale = Animal(lumen, "F6", Gender.Female, true, 6f);
MakePregnant(givenFemale);
herd.Add(givenFemale);
Check("a pregnancy given to such a female is none of the kind's pregnant setting: Never spares her no more than the others", Run(herd, new SlaughterSettings(), Config(lumen, total: 1)), "F6, A5, A3, A1, Y09, Y05");

Console.WriteLine("the engine: a pregnancy another mod gave an animal of a kind without a sex");
Check("Always — the pregnant one closes its bucket, culled last", Run(HerdWithPregnant(), new SlaughterSettings(), Config(lumen, females: 0, pregnant: true)), "A5, A3, A1, P6");
settings = new SlaughterSettings();
settings.pregnantSlaughter.Set(lumen, PregnantSlaughterMode.Defer);
Check("Defer — it is spared", Run(HerdWithPregnant(), settings, Config(lumen, females: 0)), "A5, A3, A1");
Check("and the breakdown says it was deferred", Build(HerdWithPregnant(), settings, true, Config(lumen, females: 0)).Text.Contains("pregnant deferred: P6"), true);
Check("Never — it is no candidate", Run(HerdWithPregnant(), new SlaughterSettings(), Config(lumen, females: 0)), "A5, A3, A1");
Check("a fertilized egg it carries counts the same: Always", Run(HerdWithEggLayer(), new SlaughterSettings(), Config(lumen, females: 0, pregnant: true)), "A5, A3, A1, E6");

Console.WriteLine("the breakdown of a kind without a sex");
breakdown = Build(herd, new SlaughterSettings(), true, Config(lumen, total: 1, females: 2, femalesYoung: 3)).Text;
Check("the kind's line names its two limits", breakdown.Contains("lumen: total limit 1, sexless 2 / young 3;"), true);
Check("the animals of the total list name their buckets", breakdown.Contains("A3 (sexless) —") && breakdown.Contains("Y09 (sexless young) —"), true);
breakdown = Build(LumenHerd(), new SlaughterSettings(), true, Config(lumen, females: 1, femalesYoung: 1)).Text;
Check("each bucket has its line", breakdown.Contains("sexless: limit 1 (0 protected) — 3 candidates, culled 2: A5, A3;") && breakdown.Contains("sexless young: limit 1 (0 protected) — 3 candidates, culled 2: Y09, Y05;"), true);
Check("the males' lines are not written", breakdown.Contains("males"), false);

Console.WriteLine("the engine: a sexed kind");
List<Pawn> Cows() =>
[
    Animal(cow, "M9", Gender.Male, true, 9f),
    Animal(cow, "M2", Gender.Male, true, 2f),
    Animal(cow, "m1", Gender.Male, false, 1f),
    Animal(cow, "F7", Gender.Female, true, 7f),
    Animal(cow, "F4", Gender.Female, true, 4f),
    Animal(cow, "f05", Gender.Female, false, 0.5f),
];

Check("four buckets, cut in vanilla's order", Run(Cows(), new SlaughterSettings(), Config(cow, males: 1, females: 1, femalesYoung: 0)), "F7, f05, M9");
settings = new SlaughterSettings();
settings.GetKindSettings(cow).specialRules.protectRules.Add([KeepBonded(1)]);
var cows = Cows();
var stray = Animal(cow, "N3", Gender.None, true, 3f, bonds: 1);
cows.Add(stray);
Check("a protected animal outside every bucket takes a slot of the total limit", Run(cows, settings, Config(cow, total: 2)), "M9, F7, F4, M2, m1");
stray = Animal(cow, "N3", Gender.None, true, 3f);
cows = Cows();
cows.Add(stray);
Check("an animal outside every bucket counts toward the total limit only", Run(cows, new SlaughterSettings(), Config(cow, males: 0, total: 2)), "M9, M2, F7, F4, N3");
Check("and toward no bucket", Run(cows, new SlaughterSettings(), Config(cow, males: 0, females: 0, malesYoung: 0, femalesYoung: 0)), "F7, F4, f05, M9, M2, m1");
Check("the breakdown of a sexed kind names its limits as before", Build(Cows(), new SlaughterSettings(), true, Config(cow, males: 1)).Text.Contains("cow: total limit none, females none / young none, males 1 / young none;"), true);

if (mod.GetType("ASM.SlaughterTable")?.GetMethod("CountKind", BindingFlags.Public | BindingFlags.Static) is { } countKind)
{
    Console.WriteLine("the manager table's counts");
    var map = new Map();
    var comp = new ASM_MapComp(map);
    var pregnant = Animal(cow, "F4", Gender.Female, true, 4f);
    MakePregnant(pregnant);
    map.mapPawns.SpawnedColonyAnimals.AddRange([.. Cows()[..4], pregnant, Animal(cow, "f05", Gender.Female, false, 0.5f)]);
    Check("a sexed kind", Counts(map, cow, comp), "total 5: males 2, males young 1, females 1, females young 1; pregnant 1, bonded 0");

    var map2 = new Map();
    var comp2 = new ASM_MapComp(map2);
    map2.mapPawns.SpawnedColonyAnimals.AddRange([.. HerdWithPregnant(), Animal(lumen, "M4", Gender.Male, true, 4f, bonds: 1)]);
    Check("a kind without a sex: its adults and young are counted with the females", Counts(map2, lumen, comp2), "total 6: males 0, males young 0, females 3, females young 3; pregnant 1, bonded 1");

    var map3 = new Map();
    var comp3 = new ASM_MapComp(map3);
    var femaleOfTheKind = Animal(lumen, "F6", Gender.Female, true, 6f);
    MakePregnant(femaleOfTheKind);
    map3.mapPawns.SpawnedColonyAnimals.AddRange([.. LumenHerd()[..4], Animal(lumen, "M4", Gender.Male, true, 4f), femaleOfTheKind]);
    Check("animals the kind has a sex for are in the total only", Counts(map3, lumen, comp3), "total 6: males 0, males young 0, females 3, females young 1; pregnant 0, bonded 0");
}

Console.WriteLine("the notices of the rules");
Check("the pregnancy rule of a kind that can get pregnant", new PregnancyPriorityRule().GetKindWarning(cow), null);
Check("of a kind without a sex", new PregnancyPriorityRule().GetKindWarning(lumen), PregnancyImpossibleTip);
Check("of a kind with sexes but no stage to breed at — «not pregnant» too", new PregnancyPriorityRule { has = false }.GetKindWarning(insect), PregnancyImpossibleTip);
Check("of a kind the game generates as males only", new PregnancyPriorityRule().GetKindWarning(stallion), PregnancyImpossibleTip);
Check("of a kind the game generates as females", new PregnancyPriorityRule().GetKindWarning(queen), null);

var rule = new ConditionProtectRule { condition = new BondPriorityRule() };
Check("a sexed scope of a sexed kind", rule.GetKindWarning(cow), null);
rule.genderScope = GenderScope.Female;
Check("of a kind without a sex: the scope is noticed", rule.GetKindWarning(lumen), GenderScopeSexlessTip);
rule.genderScope = GenderScope.Male;
Check("the other sexed scope too", rule.GetKindWarning(lumen), GenderScopeSexlessTip);
rule.genderScope = GenderScope.Any;
Check("the scope «any» of a kind without a sex", rule.GetKindWarning(lumen), null);
var both = new ConditionCullRule { condition = new PregnancyPriorityRule(), genderScope = GenderScope.Male };
Check("the scope's notice comes first, then the condition's", both.GetKindWarning(lumen), GenderScopeSexlessTip + "\n\n" + PregnancyImpossibleTip);
Check("of a sexed kind that cannot get pregnant — the condition's alone", both.GetKindWarning(insect), PregnancyImpossibleTip);
Check("of a sexed kind that can — nothing", both.GetKindWarning(cow), null);

Console.WriteLine("the add menu");
var added = new List<BasePriorityRule>();
// The menu a list's add button opens: what the source adds to it.
List<FloatMenuOption> Menu(ThingDef kind, bool male, bool adult)
{
    var options = new List<FloatMenuOption>();
    new PregnancyRuleOptionsSource().AddRuleOptions(options, male, adult, kind, added.Add);
    return options;
}

string ShowMenu(List<FloatMenuOption> options) => string.Join(", ", options.Select(option => $"{option.GetType().Name}: {option.Label}"));

Check("the adults list of a kind that can get pregnant: a plain option", ShowMenu(Menu(cow, male: false, adult: true)), "FloatMenuOption: ASM.CondPregnantHas");
Check("of a kind without a sex: a gray one", ShowMenu(Menu(lumen, male: false, adult: true)), "GrayFloatMenuOption: ASM.CondPregnantHas");
Check("of a kind with sexes but no stage to breed at: gray too", ShowMenu(Menu(insect, male: false, adult: true)), "GrayFloatMenuOption: ASM.CondPregnantHas");
Check("the males' and the young lists do not offer it", ShowMenu(Menu(lumen, male: true, adult: true)) + "|" + ShowMenu(Menu(lumen, male: false, adult: false)), "|");
Menu(lumen, male: false, adult: true)[0].action!.Invoke();
Check("the gray option still adds the rule", $"{added.Count} {added[0].Label}", $"1 {ASMKeys.CondPregnantHas}");

if (scopeOptions == null)
{
    Console.WriteLine("the build before the kinds without a sex has no scope menu of its own");
}
else
{
    Console.WriteLine("the scope menu");
    var chosen = GenderScope.Any;
    List<FloatMenuOption> Scopes(ThingDef kind) =>
        [.. (List<FloatMenuOption>)scopeOptions.Invoke(null, [kind, (Action<GenderScope>)(scope => chosen = scope)])!];

    Check("a sexed kind: three plain options", ShowMenu(Scopes(cow)), "FloatMenuOption: ASM.GenderAny, FloatMenuOption: ASM.GenderMale, FloatMenuOption: ASM.GenderFemale");
    var gray = Scopes(lumen);
    Check("a kind without a sex: the two sexed ones are gray", ShowMenu(gray), "FloatMenuOption: ASM.GenderAny, GrayFloatMenuOption: ASM.GenderMale, GrayFloatMenuOption: ASM.GenderFemale");
    gray[2].action!.Invoke();
    Check("a gray one still sets the scope", chosen, GenderScope.Female);
}

if (kindSex != null)
{
    Console.WriteLine("the problems of a kind's lists");
    settings = new SlaughterSettings();
    Lists(settings, lumen).Add(male: false, adult: true, new BondPriorityRule());
    Lists(settings, lumen).Add(male: false, adult: true, new BondPriorityRule());
    Check("named as the kind's window names the bucket",
        typeof(KindPrioritySettings).GetMethod("GetProblemsCountsMessage", BindingFlags.Public | BindingFlags.Instance, null, [typeof(ThingDef)], null)!.Invoke(Lists(settings, lumen), [lumen]),
        "ASM.Adults (2)");
    Check("and by sex without a kind", Lists(settings, lumen).GetProblemsCountsMessage(), "ASM.AdultFemales (2)");
}

CheckNoErrors("nothing in the game's error log");
Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

// The herd with a sixth adult carrying a fertilized egg: an egg layer of the kind's, as birds have one.
List<Pawn> HerdWithEggLayer()
{
    var herd = LumenHerd();
    var layer = Animal(lumen, "E6", Gender.None, true, 6f);
    layer.comps.Add(new CompEggLayer
    {
        Props = { eggUnfertilizedDef = new ThingDef { defName = "EggLumenUnfertilized", label = "egg" }, eggFertilizedDef = new ThingDef { defName = "EggLumenFertilized", label = "egg" } }
    });
    layer.comps.OfType<CompEggLayer>().First().Fertilize();
    herd.Add(layer);
    return herd;
}

string Counts(Map map, ThingDef kind, ASM_MapComp comp)
{
    object?[] args = [map, kind, Config(kind), comp, 0, 0, 0, 0, 0, 0, 0];
    mod.GetType("ASM.SlaughterTable")!.GetMethod("CountKind", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, args);
    return $"total {args[4]}: males {args[5]}, males young {args[6]}, females {args[7]}, females young {args[8]}; pregnant {args[9]}, bonded {args[10]}";
}
