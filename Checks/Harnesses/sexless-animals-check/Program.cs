// The kinds without a sex and the kinds whose animals never get pregnant, run on the real mod assembly outside the
// game: what the mod reads of a kind (KindSexHelper), the buckets and titles a kind's settings are split by, the slaughter
// list the engine builds for such kinds end to end — SlaughterListBuilder.Build against the stand-in's vanilla config
// and readiness check — the manager table's counts, the notices of the pregnancy rule and of the pregnancy condition,
// the sexes a rule can take for the kind, whether the kind's special rules have a sex control, a rule fitted to the
// kind — on its own, by For and WithConditions, in the lists, the kind's settings, a preset and a save — what the add
// menus offer (the pregnancy only to a kind that can have it), a rule's answer whether it can work for the kind
// (WorksForKind) and what it keeps out of presets and of a pasted copy, while a save keeps such a rule. Then the two
// buckets a kind without a sex has of its own (RuleBucket): the buckets and the animal's one, what ranks and orders
// its animals, its directions and the kinds that follow the globals, the presets, their file and folders, a file of
// main — the females' lists and directions its own — the save, a save of main carried the same way whatever order
// the post-load passes come in, the lists the kind has no bucket for dropped with a line in the log — the problems of
// its lists, when the mod's list stands in for the game's, what the manager table's tip says of the kind, and the
// game's own list — why a limit of a kind without sexes needs the mod's.
// Last, the whole assembly read as a file: no key of ASMKeys leaves a method untranslated but by the carriers named.
// Not here: the drawing of the table's rows and of the kind's window, the General tab's confirmation.
// The game's assembly is a stand-in (asm-stub); its own slaughter list is read of the decompiled source (VanillaDir) —
// a run without the source fails.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:VanillaDir=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using HarmonyLib;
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

// The three notices as the stand-in's translator gives a text: its key. Constants here, not ASMKeys' — the build
// before the kinds without a sex has no such members to compile against.
const string PregnancyImpossibleTip = "ASM.PregnancyImpossibleTip";
const string PregnancyScopeTip = "ASM.CondPregnantScopeTip";

var mod = typeof(PregnancyPriorityRule).Assembly;
// The build before the kinds without a sex has neither: its run shows the engine as it was, the rest is skipped.
var kindSex = mod.GetType("ASM.KindSexHelper");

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

// The two kinds of the save round trip are registered: the dictionary of a kind's settings keeps them by def name.
var cow = GenDefDatabase.Register(Kind("Cow", stages: [false, false, true]));
// Lumenlisk's: no sexes, the same three stages.
var lumen = GenDefDatabase.Register(Kind("Lumen", hasGenders: false, stages: [false, false, true]));
// Vanilla's insects: sexes, but no stage they can breed at.
var insect = Kind("Insect", stages: [false, false, false]);
// A kind of a zero gestation period: sexes, a stage to breed at and no egg layer — the game births in the same tick.
var zeroGestation = Kind("ZeroGestation", stages: [false, false, true]);
zeroGestation.race.gestationPeriodDays = 0f;
// Vanilla's hive queen: the game generates every one as a female.
var queen = Kind("Queen", forceGender: Gender.Female, stages: [false, false, true]);
var stallion = Kind("Stallion", forceGender: Gender.Male, stages: [false, false, true]);
var noStages = Kind("NoStages", stages: []);
var rock = new ThingDef { defName = "Rock", label = "rock" };

if (kindSex == null)
{
    Console.WriteLine("the build before KindSexHelper: what it reads of a kind, the buckets' titles and the scope menu are not asked");
}
else
{
    Console.WriteLine("what the mod reads of a kind");
    var isSexless = kindSex.GetMethod("IsSexless", BindingFlags.Public | BindingFlags.Static)!;
    var canGetPregnant = kindSex.GetMethod("CanGetPregnant", BindingFlags.Public | BindingFlags.Static)!;
    string Read(ThingDef? kind) => $"{(bool)isSexless.Invoke(null, [kind])!}/{(bool)canGetPregnant.Invoke(null, [kind])!}";

    Check("a sexed kind: has sexes, gets pregnant", Read(cow), "False/True");
    Check("a kind without a sex: no sexes, no pregnancy", Read(lumen), "True/False");
    Check("a kind with a zero gestation period: has sexes, gets pregnant", Read(zeroGestation), "False/True");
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
    string Show(ThingDef? kind, RuleBucket bucket) => $"{bucket}: {KindPrioritySettings.GetTitle(kind, bucket)}";
    string Buckets(ThingDef? kind) => string.Join(" ", KindPrioritySettings.GetBuckets(kind).Select(bucket => Show(kind, bucket)));

    Check("a sexed kind: the four, titled by sex and age", Buckets(cow),
        "AdultMale: ASM.AdultMales YoungMale: ASM.YoungMales AdultFemale: ASM.AdultFemales YoungFemale: ASM.YoungFemales");
    Check("a kind without a sex: its own two, titled by age", Buckets(lumen), "AdultSexless: ASM.Adults YoungSexless: ASM.Young");
    Check("without a kind — the global settings: all six", Buckets(null),
        "AdultMale: ASM.AdultMales YoungMale: ASM.YoungMales AdultFemale: ASM.AdultFemales YoungFemale: ASM.YoungFemales " +
        "AdultSexless: ASM.AdultSexless YoungSexless: ASM.YoungSexless");

    // The four of a kind with sexes, by the keys the settings were split by before the kinds without a sex got buckets of their own.
    Check("the four by the keys the settings always had", $"{RuleBuckets.GetBucket(true, true)} {RuleBuckets.GetBucket(true, false)} {RuleBuckets.GetBucket(false, true)} {RuleBuckets.GetBucket(false, false)}",
        "AdultMale YoungMale AdultFemale YoungFemale");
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
// The four lists of the males and females, with their counts: of a kind without a sex they are not the kind's.
string Foreign(SlaughterSettings settings, ThingDef kind) =>
    string.Join(" ", KindPrioritySettings.keys.Select(bucket => $"{bucket}={Lists(settings, kind).Get(bucket).Count}"));
const string none = "AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0";

ConditionProtectRule KeepBonded(int count) => new() { condition = new BondCondition { has = true }, keepCount = count };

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

Console.WriteLine("the bucket an animal's directions come by");
string? BucketOf(ThingDef kind, Pawn pawn) => RuleBuckets.GetBucket(kind, pawn)?.ToString();

Check("an animal of a sexed kind: the bucket of its sex and age",
    $"{BucketOf(cow, Animal(cow, "M9", Gender.Male, true, 9f))} {BucketOf(cow, Animal(cow, "m1", Gender.Male, false, 1f))} " +
    $"{BucketOf(cow, Animal(cow, "F7", Gender.Female, true, 7f))} {BucketOf(cow, Animal(cow, "f05", Gender.Female, false, 0.5f))}",
    "AdultMale YoungMale AdultFemale YoungFemale");
Check("an animal of no sex of such a kind goes by the females' bucket, as every animal did before", BucketOf(cow, Animal(cow, "N3", Gender.None, true, 3f)), "AdultFemale");
Check("an animal of a kind without a sex: the kind's own bucket",
    $"{BucketOf(lumen, Animal(lumen, "A5", Gender.None, true, 5f))} {BucketOf(lumen, Animal(lumen, "Y05", Gender.None, false, 0.5f))}", "AdultSexless YoungSexless");
Check("one the kind has a sex for after all: no bucket",
    $"{BucketOf(lumen, Animal(lumen, "M4", Gender.Male, true, 4f)) ?? "null"} {BucketOf(lumen, Animal(lumen, "f04", Gender.Female, false, 0.4f)) ?? "null"}", "null null");

Console.WriteLine("the engine: a kind without a sex");
var herd = LumenHerd();
Check("two buckets — adults and young — cut by the females' limits", Run(herd, new SlaughterSettings(), Config(lumen, females: 1, femalesYoung: 1)), "A5, A3, Y09, Y05");
Check("the males' limits do not touch it", Run(herd, new SlaughterSettings(), Config(lumen, males: 0, malesYoung: 0)), "");
Check("the total limit counts its animals, the oldest first", Run(herd, new SlaughterSettings(), Config(lumen, total: 2)), "A5, A3, A1, Y09");
Check("a kind without limits is not cut", Run(herd, new SlaughterSettings(), Config(lumen)), "");

// «Строка правила по порогу возраста» (ASM-0145): the lists of the kind's own rank by the age threshold — the matched animals
// are kept first. The border is exact: the animal of exactly five years is «not less than 5».
var ageHerd = LumenHerd();
var ageSettings = new SlaughterSettings();
Lists(ageSettings, lumen).Add(RuleBucket.AdultSexless, new AgeThresholdPriorityRule { years = 4 });
Check("the age threshold in the adults-without-sex list: «not less than 4 years» keeps the animal of five years", Run(ageHerd, ageSettings, Config(lumen, females: 1)), "A3, A1");
ageSettings = new SlaughterSettings();
Lists(ageSettings, lumen).Add(RuleBucket.AdultSexless, new AgeThresholdPriorityRule { years = 5 });
Check("the age threshold: exactly at the threshold is «not less than» — the animal of five years is kept", Run(ageHerd, ageSettings, Config(lumen, females: 1)), "A3, A1");
ageSettings = new SlaughterSettings();
Lists(ageSettings, lumen).Add(RuleBucket.AdultSexless, new AgeThresholdPriorityRule { atLeast = false, years = 2 });
Check("the age threshold: «under 2 years» keeps the animal of one year", Run(ageHerd, ageSettings, Config(lumen, females: 1)), "A5, A3");
ageSettings = new SlaughterSettings();
Lists(ageSettings, lumen).Add(RuleBucket.YoungSexless, new AgeThresholdPriorityRule { years = 1 });
Check("the age threshold in the young-without-sex list: no young animal reaches one year — the rule matches nobody, the order is the age's", Run(ageHerd, ageSettings, Config(lumen, femalesYoung: 1)), "Y09, Y05");
ageSettings = new SlaughterSettings();
Lists(ageSettings, lumen).Add(RuleBucket.YoungSexless, new AgeThresholdPriorityRule { atLeast = false, years = 1 });
Check("the age threshold: «under 1 year» — every young animal matches, the order among them is the age's", Run(ageHerd, ageSettings, Config(lumen, femalesYoung: 1)), "Y09, Y05");
ageSettings = new SlaughterSettings();
Lists(ageSettings, lumen).Add(RuleBucket.AdultFemale, new AgeThresholdPriorityRule { years = 4 });
Check("the females' list is not the kind's and does not rank them", Run(ageHerd, ageSettings, Config(lumen, females: 1)), "A5, A3");
// The rule's own question to the animal: the border is exact in ticks — exactly 2 years is «not less than 2», a tick under it is «under 2»;
// no pawn is no match; the top of the field is taken too.
var ageExactly = Animal(cow, "exactly two", Gender.Female, true, 2f);
var ageTickUnder = Animal(cow, "a tick under two", Gender.Female, true, 2f);
ageTickUnder.ageTracker.AgeBiologicalTicks -= 1;
var ageAncient = Animal(cow, "ancient", Gender.Female, true, 1f);
ageAncient.ageTracker.AgeBiologicalTicks = 5000L * 3600000L; // in ticks: the factory's float years do not carry 5000 exactly
Check("the age threshold rule: «not less than 2 years» — the animal of exactly two years and not the one a tick under it; «under 2 years» — the other way round; 5000 years; no pawn",
    $"{new AgeThresholdPriorityRule { years = 2 }.Matches(ageExactly)} {new AgeThresholdPriorityRule { years = 2 }.Matches(ageTickUnder)} {new AgeThresholdPriorityRule { atLeast = false, years = 2 }.Matches(ageExactly)} {new AgeThresholdPriorityRule { atLeast = false, years = 2 }.Matches(ageTickUnder)} {new AgeThresholdPriorityRule { years = 5000 }.Matches(ageAncient)} {new AgeThresholdPriorityRule().Matches(null)}",
    "True False False True True False");
string AgeRuleState(BasePriorityRule ofAge) => $"{((AgeThresholdPriorityRule)ofAge).atLeast} {((AgeThresholdPriorityRule)ofAge).years} {((AgeThresholdPriorityRule)ofAge).Label}";
BasePriorityRule ClickedAge()
{
    var rule = new AgeThresholdPriorityRule { years = 3, atLeast = true };
    rule.ChangeVariant();

    return rule;
}
Check("the age threshold rule: a click on the label switches the direction and keeps the threshold; a copy keeps both; a duplicate is the same side and threshold",
    $"{AgeRuleState(ClickedAge())} {AgeRuleState(new AgeThresholdPriorityRule { atLeast = false, years = 3 }.Clone())} {new AgeThresholdPriorityRule { years = 2 }.IsDuplicate(new AgeThresholdPriorityRule { years = 2 })} {new AgeThresholdPriorityRule { years = 2 }.IsDuplicate(new AgeThresholdPriorityRule { atLeast = false, years = 2 })} {new AgeThresholdPriorityRule { years = 2 }.IsDuplicate(new AgeThresholdPriorityRule { years = 3 })} {new AgeThresholdPriorityRule().IsDuplicate(new BondPriorityRule())}",
    "False 3 ASM.CondAgeUnder[3] False 3 ASM.CondAgeUnder[3] True False False False");
// The rule's field (Specs/kind-settings.md, «Строка правила по порогу возраста»): the text of the field as the mod's whole-number
// helper reads it; the change of the settings is raised by a new number alone.
int AgeChangesBy(BasePriorityRule ofAge, string text)
{
    var version = SettingsChangeTracker.Version;
    ((AgeThresholdPriorityRule)ofAge).ApplyThresholdText(text);

    return SettingsChangeTracker.Version - version;
}
var agedField = new AgeThresholdPriorityRule();
Check("the age threshold rule: the field — «3» gives 3 and the label names it, an emptied field gives 1, «99999» gives 5000, «0» gives 1, «05» gives 5",
    $"{agedField.ApplyThresholdText("3")} {agedField.years} {agedField.Label} | {agedField.ApplyThresholdText("")} {agedField.years} | {agedField.ApplyThresholdText("99999")} {agedField.years} | {agedField.ApplyThresholdText("0")} {agedField.years} | {agedField.ApplyThresholdText("05")} {agedField.years}",
    "True 3 ASM.CondAgeAtLeast[3] | True 1 | True 5000 | True 1 | True 5");
Check("the age threshold rule: a fraction, a sign and a letter are not taken — the threshold stays; the current value is no change",
    $"{agedField.ApplyThresholdText("1,5")} {agedField.ApplyThresholdText("-1")} {agedField.ApplyThresholdText("a")} {agedField.years} | {agedField.ApplyThresholdText("5")} {agedField.years}", "False False False 5 | False 5");
Check("the age threshold rule: the field raises the change of the settings on a new number alone — an emptied field and a number beyond the field raise one; the same value, a sign and a letter none",
    $"{AgeChangesBy(agedField, "4")} {AgeChangesBy(agedField, "4")} {AgeChangesBy(agedField, "")} {AgeChangesBy(agedField, "")} {AgeChangesBy(agedField, "99999")} {AgeChangesBy(agedField, "99999")} {AgeChangesBy(agedField, "x")} {AgeChangesBy(agedField, "-1")}", "1 0 1 0 1 0 0 0");
// The rule among the other rules of the list: with the bond rule under it, the animal of five years is kept by the limit of
// two (the animal of three years alone goes) and kept alone by the limit of one — last in the list, after the bonded one.
// What the bond rule adds on its own, the limit of two does not tell apart: the same keep comes from the age rule alone.
var ageHerdBonded = LumenHerd();
ageHerdBonded[2].relations.Counts[bond] = 1;
var ageMixed = new SlaughterSettings();
Lists(ageMixed, lumen).Add(RuleBucket.AdultSexless, new AgeThresholdPriorityRule { years = 4 });
Lists(ageMixed, lumen).Add(RuleBucket.AdultSexless, new BondPriorityRule { has = true });
Check("the age threshold rule among the other rules of the list: with the bond rule in the list, the limit 2 keeps the animal of five years — the animal of three years alone goes", Run(ageHerdBonded, ageMixed, Config(lumen, females: 2, bonded: true)), "A3");
Check("the age threshold rule among the other rules of the list: the limit 1 keeps the animal of five years alone — the last in the list, after the bonded one", Run(ageHerdBonded, ageMixed, Config(lumen, females: 1, bonded: true)), "A3, A1");

// A save with a threshold beyond the field (Specs/save-compatibility.md, «Правило по порогу возраста»): both fields are read
// back as the save has them, and the rule's own post-load pass — the one the game gives every object read through
// Scribe_Deep — brings the threshold to the nearest bound.
var agedRuleSave = new SlaughterSettings();
Lists(agedRuleSave, lumen).Add(RuleBucket.AdultSexless, new AgeThresholdPriorityRule { years = 0 });
Lists(agedRuleSave, lumen).Add(RuleBucket.AdultSexless, new AgeThresholdPriorityRule { atLeast = false, years = 99999 });
var agedRuleTree = ScribeTree.Save(agedRuleSave.ExposeData);
string agedRuleSteps = "-";
AgeThresholdPriorityRule[] AgedRules(XmlElement tree)
{
    var loaded = new SlaughterSettings();
    ScribeTree.Load(tree, loaded.ExposeData);
    var rules = Lists(loaded, lumen).Get(RuleBucket.AdultSexless).OfType<AgeThresholdPriorityRule>().ToArray();
    var asRead = string.Join(",", rules.Select(rule => $"{rule.atLeast}:{rule.years}"));
    ScribeTree.PostLoadInit(loaded.ExposeData);
    foreach (var rule in rules)
    {
        ScribeTree.PostLoadInit(rule.ExposeData);
    }

    agedRuleSteps = $"as read {asRead}, after the passes {string.Join(",", rules.Select(rule => $"{rule.atLeast}:{rule.years}"))}";
    return rules;
}
var agedRules = AgedRules(agedRuleTree);
Check("the age threshold rule: a save round — both fields are written and read back; a threshold beyond the field is as read before the rule's own post-load pass and comes to the nearest bound in it",
    $"{agedRuleTree.OuterXml.Contains("atLeast")} {agedRuleTree.OuterXml.Contains("years")} | {agedRuleSteps} | {agedRules.Length}",
    "True True | as read True:0,False:99999, after the passes True:1,False:5000 | 2");

// The two lists of the kind's own rank its animals; the males' and females' lists are not its buckets and never do.
herd = LumenHerd();
herd[1].relations.Counts[bond] = 1;
var settings = new SlaughterSettings();
Lists(settings, lumen).Add(RuleBucket.AdultSexless, new BondPriorityRule { has = true });
Check("the adults-without-sex list ranks its adults: the bonded one is kept", Run(herd, settings, Config(lumen, females: 1, bonded: true)), "A5, A1");
Check("and leaves the young alone", Run(herd, settings, Config(lumen, femalesYoung: 1, bonded: true)), "Y09, Y05");
settings = new SlaughterSettings();
Lists(settings, lumen).Add(RuleBucket.AdultFemale, new BondPriorityRule { has = true });
Check("the females' list is not the kind's and does not rank them", Run(herd, settings, Config(lumen, females: 1, bonded: true)), "A5, A3");
settings = new SlaughterSettings();
Lists(settings, lumen).Add(RuleBucket.AdultMale, new BondPriorityRule { has = true });
Check("nor does the males'", Run(herd, settings, Config(lumen, females: 1, bonded: true)), "A5, A3");

herd = LumenHerd();
herd[3].relations.Counts[bond] = 1;
settings = new SlaughterSettings();
Lists(settings, lumen).Add(RuleBucket.YoungSexless, new BondPriorityRule { has = true });
Check("the young-without-sex list ranks its young", Run(herd, settings, Config(lumen, femalesYoung: 1, bonded: true)), "Y05, Y02");
Check("and leaves the adults alone", Run(herd, settings, Config(lumen, females: 1, bonded: true)), "A5, A3");
settings = new SlaughterSettings();
Lists(settings, lumen).Add(RuleBucket.YoungFemale, new BondPriorityRule { has = true });
Check("the females' young list does not", Run(herd, settings, Config(lumen, femalesYoung: 1, bonded: true)), "Y09, Y05");

settings = new SlaughterSettings();
settings.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
Check("the adults-without-sex age direction orders its adults", Run(LumenHerd(), settings, Config(lumen, females: 1)), "A1, A3");
Check("and only them", Run(LumenHerd(), settings, Config(lumen, femalesYoung: 1)), "Y09, Y05");
settings = new SlaughterSettings();
settings.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
Check("the females' direction does not reach them", Run(LumenHerd(), settings, Config(lumen, females: 1)), "A5, A3");
settings = new SlaughterSettings();
settings.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultMale, SlaughterPreference.YoungestFirst);
Check("nor the males'", Run(LumenHerd(), settings, Config(lumen, females: 1)), "A5, A3");
settings = new SlaughterSettings();
settings.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.YoungSexless, SlaughterPreference.YoungestFirst);
Check("the young-without-sex direction orders its young", Run(LumenHerd(), settings, Config(lumen, femalesYoung: 1)), "Y02, Y05");

// A kind without a direction of its own takes the global ones — by its own buckets.
settings = new SlaughterSettings();
settings.globalSettings.preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
Check("the kind follows the global direction of its bucket", Run(LumenHerd(), settings, Config(lumen, females: 1)), "A1, A3");
settings = new SlaughterSettings();
settings.globalSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
Check("a global direction of a bucket the kind has no list by does not reach it", Run(LumenHerd(), settings, Config(lumen, females: 1)), "A5, A3");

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

// The protection rules' candidates come by the direction of each animal's own bucket (GetKeepPriority).
herd = LumenHerd();
herd[0].relations.Counts[bond] = 1;
herd[1].relations.Counts[bond] = 1;
settings = new SlaughterSettings();
settings.GetKindSettings(lumen).specialRules.protectRules.Add([KeepBonded(1)]);
Check("a kind without a sex, oldest first: the protection keeps the younger of two bonded", Run(herd, settings, Config(lumen, females: 2, bonded: true)), "A5");
settings.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
Check("youngest first — the older is kept, the others go youngest first", Run(herd, settings, Config(lumen, females: 1, bonded: true)), "A1, A3");
cows = Cows();
cows[0].relations.Counts[bond] = 1;
cows[1].relations.Counts[bond] = 1;
settings = new SlaughterSettings();
settings.GetKindSettings(cow).specialRules.protectRules.Add([KeepBonded(1)]);
settings.GetKindSettings(cow).preferenceSettings.Set(RuleBucket.AdultMale, SlaughterPreference.YoungestFirst);
Check("a sexed kind: by the bucket of the animal's sex", Run(cows, settings, Config(cow, males: 1, bonded: true)), "M2");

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

// A scope the kind's animals cannot be in is no notice of its own: the rule takes one they can (FitScope), and the
// row carries the condition's notice alone.
var rule = new ConditionProtectRule { condition = new BondCondition(), genderScope = GenderScope.Male };
Check("a sexed scope of a sexed kind", rule.GetKindWarning(cow), null);
Check("of a kind without a sex: no notice of the scope, and the bond has none of its own", rule.GetKindWarning(lumen), null);
var both = new ConditionCullRule { condition = new PregnancyCondition(), genderScope = GenderScope.Male };
Check("a pregnancy rule of a kind without a sex: the pregnancy's notice alone", both.GetKindWarning(lumen), PregnancyImpossibleTip);
Check("of a sexed kind that cannot get pregnant — the same", both.GetKindWarning(insect), PregnancyImpossibleTip);
Check("of a sexed kind that can — nothing", both.GetKindWarning(cow), null);

Console.WriteLine("the sexes a rule can take and the tip of its scope buttons, by the kind");
string Sexes(IReadOnlyList<GenderScope> sexes) => string.Join(",", sexes);
var bondRule = new ConditionProtectRule { condition = new BondCondition(), genderScope = GenderScope.Male };
Check("a kind without a sex: a rule of the bond is offered Any alone", Sexes(bondRule.GenderScopesFor(lumen)), "Any");
Check("a pregnancy rule keeps the one sex it can take", Sexes(new ConditionProtectRule { condition = new PregnancyCondition() }.GenderScopesFor(lumen)), "Female");
Check("a sexed kind: the condition's every sex", Sexes(new ConditionProtectRule { condition = new BondCondition() }.GenderScopesFor(cow)), "Any,Male,Female");
Check("a kind without a sex: a rule of the age threshold is offered Any alone, as the bond's", Sexes(new ConditionProtectRule { condition = new AgeThresholdCondition() }.GenderScopesFor(lumen)), "Any");
Check("a sexed kind: the age threshold's every sex", Sexes(new ConditionProtectRule { condition = new AgeThresholdCondition() }.GenderScopesFor(cow)), "Any,Male,Female");
Check("a rule of the age threshold carries no notice of the kind — a kind without a sex, a sexed one and no kind", $"{new ConditionProtectRule { condition = new AgeThresholdCondition() }.GetKindWarning(lumen)}|{new ConditionProtectRule { condition = new AgeThresholdCondition { years = 5000 } }.GetKindWarning(cow)}|{new ConditionProtectRule { condition = new AgeThresholdCondition() }.GetKindWarning(null)}", "||");
Check("a rule of the age threshold by the priority lists carries no notice either, and works for every kind", $"{new AgeThresholdPriorityRule().GetKindWarning(lumen)}|{new AgeThresholdPriorityRule { years = 5000 }.GetKindWarning(cow)}|{new AgeThresholdPriorityRule().WorksForKind(lumen)} {new AgeThresholdPriorityRule().WorksForKind(cow)} {new AgeThresholdPriorityRule().WorksForKind(null)}", "||True True True");
Check("no kind: as for a sexed kind", Sexes(new ConditionProtectRule { condition = new BondCondition() }.GenderScopesFor(null)), "Any,Male,Female");
Check("a pregnancy rule carries the tip of its own single sex", new ConditionProtectRule { condition = new PregnancyCondition() }.ScopeTip, PregnancyScopeTip);
Check("the bond has none of its own", bondRule.ScopeTip, null);
Check("a kind without a sex: a rule of the condition without a trait is offered Any alone", Sexes(new ConditionProtectRule { condition = new UnconditionalCondition() }.GenderScopesFor(lumen)), "Any");

Console.WriteLine("the sex column of the special rules is not drawn for a kind without a sex");
// What a row has at its right end is the source's own: asked of it without drawing anything.
var scopeSource = mod.GetType("ASM.ConditionSpecialRulesSource", true)!;
var hasSexControl = scopeSource.GetMethod("HasSexControl", BindingFlags.NonPublic | BindingFlags.Static)!;
var controlsWidth = scopeSource.GetMethod("ScopeControlsWidth", BindingFlags.NonPublic | BindingFlags.Static)!;
string Control(ThingDef? kind) => (bool)hasSexControl.Invoke(null, [kind])! ? "sex" : "no";
Check("a kind without a sex has no sex control", Control(lumen), "no");
Check("a kind with sexes has one", Control(cow), "sex");
Check("no kind — as a kind with sexes", Control(null), "sex");
// The width in buttons-with-a-gap: the keep count, the age button and the sex button.
string Width(bool protect, ThingDef? kind)
{
    var width = (float)controlsWidth.Invoke(null, [protect, kind])!;
    return $"{width / (UIConstants.ButtonMinWidth + UIConstants.GapX):0.##}";
}
Check("protection of a kind with sexes: keep, age, sex", Width(true, cow), "3");
Check("protection of a kind without a sex: keep and age", Width(true, lumen), "2");
Check("force-cull of a kind with sexes: age and sex", Width(false, cow), "2");
Check("force-cull of a kind without a sex: age alone", Width(false, lumen), "1");

Console.WriteLine("a rule fitted to a kind without a sex");
var maleBond = new ConditionProtectRule { condition = new BondCondition(), genderScope = GenderScope.Male };
Check("a male rule takes Any — and says it changed", $"{maleBond.FitScope(lumen)}: {maleBond.genderScope}", "True: Any");
Check("a rule already fitted changes no more", maleBond.FitScope(lumen), false);
var femaleBond = new ConditionCullRule { condition = new BondCondition(), genderScope = GenderScope.Female };
Check("a female rule takes Any too", $"{femaleBond.FitScope(lumen)}: {femaleBond.genderScope}", "True: Any");
var sexedMale = new ConditionProtectRule { condition = new BondCondition(), genderScope = GenderScope.Male };
Check("a rule of a sexed kind stays as it is", $"{sexedMale.FitScope(cow)}: {sexedMale.genderScope}", "False: Male");
var withoutKind = new ConditionProtectRule { condition = new BondCondition(), genderScope = GenderScope.Male };
Check("fitted without a kind — as before this branch", $"{withoutKind.FitScope()}: {withoutKind.genderScope}", "False: Male");
var malePregnancy = new ConditionCullRule { condition = new PregnancyCondition(), genderScope = GenderScope.Male };
Check("a pregnancy rule cannot take Any: it takes its own female sex", $"{malePregnancy.FitScope(lumen)}: {malePregnancy.genderScope}", "True: Female");
var femalePregnancy = new ConditionCullRule { condition = new PregnancyCondition(), ageScope = AgeScope.Adult, genderScope = GenderScope.Female };
Check("a pregnancy rule of the adult females already fits: nothing changes", $"{femalePregnancy.FitScope(lumen)}: {femalePregnancy.genderScope}", "False: Female");
var youngMale = new ConditionProtectRule { condition = new BondCondition(), ageScope = AgeScope.Young, genderScope = GenderScope.Male };
Check("the age group is not touched", $"{youngMale.FitScope(lumen)}: {youngMale.ageScope}/{youngMale.genderScope}", "True: Young/Any");
var anyUnconditional = new ConditionProtectRule { condition = new UnconditionalCondition(), genderScope = GenderScope.Any };
Check("a rule of the condition without a trait takes Any too", $"{anyUnconditional.FitScope(lumen)}: {anyUnconditional.genderScope}", "False: Any");

Console.WriteLine("the add menu");
var added = new List<BasePriorityRule>();
// The menu a list's add button opens: what the source adds to it for the list's bucket.
List<FloatMenuOption> Menu(ThingDef kind, RuleBucket bucket)
{
    var options = new List<FloatMenuOption>();
    new PregnancyRuleOptionsSource().AddRuleOptions(options, bucket, kind, added.Add);
    return options;
}

string ShowMenu(List<FloatMenuOption> options) => string.Join(", ", options.Select(option => $"{option.GetType().Name}: {option.Label}"));

Check("the adult females' list of a kind that can get pregnant: the option", ShowMenu(Menu(cow, RuleBucket.AdultFemale)), "FloatMenuOption: ASM.CondGeneralPregnancy");
Check("of a kind without a sex: no entry at all, gray or plain", ShowMenu(Menu(lumen, RuleBucket.AdultSexless)), "");
Check("nor in the females' list of it", ShowMenu(Menu(lumen, RuleBucket.AdultFemale)), "");
Check("of a kind with sexes but no stage to breed at: no entry either", ShowMenu(Menu(insect, RuleBucket.AdultFemale)), "");
Check("no kind: the option", ShowMenu(Menu(null!, RuleBucket.AdultFemale)), "FloatMenuOption: ASM.CondGeneralPregnancy");
Check("the young lists and the males' do not offer it", ShowMenu(Menu(cow, RuleBucket.YoungFemale)) + "|" + ShowMenu(Menu(cow, RuleBucket.AdultMale)) + "|" + ShowMenu(Menu(cow, RuleBucket.YoungMale)), "||");
Menu(cow, RuleBucket.AdultFemale)[0].action!.Invoke();
Check("the option adds the rule", $"{added.Count} {added[0].GetType().Name} {((PregnancyPriorityRule)added[0]).has}", "1 PregnancyPriorityRule True");

// The menu of the kind's own lists, as the list's add button opens it.
ServiceRegistry.Add<IRuleOptionsSource>(new PregnancyRuleOptionsSource());
List<FloatMenuOption> Opened(ThingDef kind, RuleBucket bucket)
{
    Find.WindowStack.Windows.Clear();
    Lists(settings, kind).OpenAddRuleMenu(bucket, kind);
    return ((FloatMenu)Find.WindowStack.Windows[^1]).Options;
}

settings = new SlaughterSettings();
Check("the adult females' list of a kind that can get pregnant offers the rule", ShowMenu(Opened(cow, RuleBucket.AdultFemale)), "FloatMenuOption: ASM.CondGeneralPregnancy");
Check("the adults-without-sex list of a kind without a sex does not", ShowMenu(Opened(lumen, RuleBucket.AdultSexless)), "");
Check("nor its females' list", ShowMenu(Opened(lumen, RuleBucket.AdultFemale)), "");
Check("the young-without-sex list does not", ShowMenu(Opened(lumen, RuleBucket.YoungSexless)), "");
Check("the list of the males does not", ShowMenu(Opened(lumen, RuleBucket.AdultMale)), "");
// «Пункт «Порог возраста» меню добавления» (ASM-0145): the option is offered to a kind without a sex, in both of its lists, and adds the rule there.
ServiceRegistry.Add<IRuleOptionsSource>(new AgeThresholdRuleOptionsSource());
Check("the age threshold: the adults-without-sex list of a kind without a sex offers the rule", ShowMenu(Opened(lumen, RuleBucket.AdultSexless).Where(option => option.Label == ASMKeys.CondGeneralAgeThreshold).ToList()), "FloatMenuOption: ASM.CondGeneralAgeThreshold");
Check("the age threshold: the young-without-sex list too", ShowMenu(Opened(lumen, RuleBucket.YoungSexless).Where(option => option.Label == ASMKeys.CondGeneralAgeThreshold).ToList()), "FloatMenuOption: ASM.CondGeneralAgeThreshold");
var ageAdded = new List<BasePriorityRule>();
var ageOptions = new List<FloatMenuOption>();
new AgeThresholdRuleOptionsSource().AddRuleOptions(ageOptions, RuleBucket.AdultSexless, lumen, ageAdded.Add);
ageOptions[0].action!.Invoke();
Check("the age threshold: the option adds the rule — «not less than 1 year»", $"{ageAdded.Count} {ageAdded[0].GetType().Name} {((AgeThresholdPriorityRule)ageAdded[0]).atLeast} {((AgeThresholdPriorityRule)ageAdded[0]).years}", "1 AgeThresholdPriorityRule True 1");
Find.WindowStack.Windows.Clear();
Opened(cow, RuleBucket.AdultFemale)[0].action!.Invoke();
Check("and the option adds the rule to that very list",
    $"{Lists(settings, cow).Get(RuleBucket.AdultFemale).Count} {Lists(settings, cow).Get(RuleBucket.AdultMale).Count} {Lists(settings, cow).Get(RuleBucket.YoungFemale).Count}", "1 0 0");

// The source is told the list's bucket itself, not the two flags the bucket was named by before: a source that
// answers with the bucket shows which one the menu of every list hands over. No type names the sex a bucket is by.
ServiceRegistry.Add<IRuleOptionsSource>(new BucketTeller());
string? BucketAsked(RuleBucket bucket) => Opened(cow, bucket).Select(option => option.Label.ToString()).First(label => Enum.TryParse<RuleBucket>(label, out _));
Check("the source is given the bucket of the list: all six by name", string.Join(" ", KindPrioritySettings.GetBuckets(null).Select(BucketAsked)), "AdultMale YoungMale AdultFemale YoungFemale AdultSexless YoungSexless");
Check("which buckets are of a kind without sexes", string.Join(" ", KindPrioritySettings.GetBuckets(null).Select(bucket => RuleBuckets.IsSexless(bucket) ? 1 : 0)), "0 0 0 0 1 1");
Check("the sex a bucket is by is no longer a type of the mod", typeof(RuleBucket).Assembly.GetType("ASM.BucketSex") is null, true);
Find.WindowStack.Windows.Clear();

// The calls by the two flags a bucket was named by before RuleBucket stay for the harnesses of the levels below:
// each is the call of the bucket it names.
var flags = new KindPrioritySettings();
flags.Add(true, true, new BondPriorityRule());
Check("the two-flag calls read the bucket they name", $"{flags.Get(true, true).Count} {flags.Get(RuleBucket.AdultMale).Count} {flags.Validate(true, true).Count} {flags.ToPreset((true, true)).Count} {flags.ToPreset((true, false)).Count}", "1 1 1 1 0");
flags.FromPreset([new BondRulePreset()], (false, true));
Check("…fill it", $"{flags.Get(false, true).Count} {flags.Get(RuleBucket.AdultFemale).Count}", "1 1");
flags.Clear(true, true);
Check("…and empty it", $"{flags.Get(true, true).Count} {flags.Get(RuleBucket.AdultMale).Count}", "0 0");
flags.OpenAddRuleMenu(false, true, cow);
Check("…and open the add menu of it", $"{Find.WindowStack.Windows.Count} {((FloatMenu)Find.WindowStack.Windows[^1]).Options.Count > 0}", "1 True");
Find.WindowStack.Windows.Clear();

// The list's step after its data is read, whatever pass brings it: a list left null becomes empty, a dead entry goes.
var readList = new PriorityRuleSet { rules = null! };
readList.AfterLoad();
Check("AfterLoad: a list left null becomes empty", $"{readList.rules.Count} {readList.HasRules}", "0 False");
readList.rules.AddRange([null!, new BondPriorityRule()]);
readList.AfterLoad();
Check("AfterLoad: a dead entry goes, a living one stays", $"{readList.rules.Count} {readList.rules[0].GetType().Name}", "1 BondPriorityRule");

Console.WriteLine("the conditions menu");
// The menu's entries for the kind, and what a chosen one adds.
var noMenu = new List<FloatMenuOption>();
SpecialListCondition? chosen = null;
new PregnancyConditionOptionsSource().AddConditionOptions(noMenu, lumen, condition => chosen = condition);
Check("a kind without a sex, which cannot get pregnant: no entry at all, gray or plain", ShowMenu(noMenu), "");
noMenu.Clear();
new PregnancyConditionOptionsSource().AddConditionOptions(noMenu, insect, condition => chosen = condition);
Check("a kind with sexes but no stage to breed at: no entry either", ShowMenu(noMenu), "");
Check("nothing came through those menus", chosen is null, true);
var plainMenu = new List<FloatMenuOption>();
new PregnancyConditionOptionsSource().AddConditionOptions(plainMenu, cow, condition => chosen = condition);
Check("a kind that can get pregnant: the option", ShowMenu(plainMenu), "FloatMenuOption: ASM.CondGeneralPregnancy");
plainMenu[0].action!.Invoke();
Check("the option adds the condition", $"{chosen!.GetType().Name} {chosen.Label}", "PregnancyCondition ASM.CondPregnantHas");
plainMenu.Clear();
new PregnancyConditionOptionsSource().AddConditionOptions(plainMenu, null!, condition => { });
Check("no kind: the option", ShowMenu(plainMenu), "FloatMenuOption: ASM.CondGeneralPregnancy");
// The condition without a trait is offered to every kind: a kind without a sex gets its entry too.
var unconditionalMenu = new List<FloatMenuOption>();
SpecialListCondition? chosenUnconditional = null;
new UnconditionalConditionOptionsSource().AddConditionOptions(unconditionalMenu, lumen, condition => chosenUnconditional = condition);
Check("the condition without a trait: a kind without a sex — the option", ShowMenu(unconditionalMenu), "FloatMenuOption: ASM.CondGeneralUnconditional");
unconditionalMenu.Clear();
new UnconditionalConditionOptionsSource().AddConditionOptions(unconditionalMenu, cow, condition => chosenUnconditional = condition);
Check("the condition without a trait: a kind with sexes — the option", ShowMenu(unconditionalMenu), "FloatMenuOption: ASM.CondGeneralUnconditional");
unconditionalMenu[0].action!.Invoke();
Check("the condition without a trait: the option adds the condition", $"{chosenUnconditional!.GetType().Name} {chosenUnconditional.Label}", "UnconditionalCondition ASM.CondGeneralUnconditional");
// «Условие по порогу возраста» (ASM-0145): the condition is offered to a kind without a sex too; the rule of protection with it keeps the first N of the herd's animals that are not less than the threshold, in the order the kind gave them.
var ageMenu = new List<FloatMenuOption>();
SpecialListCondition? chosenAge = null;
new AgeThresholdConditionOptionsSource().AddConditionOptions(ageMenu, lumen, condition => chosenAge = condition);
Check("the age threshold condition: a kind without a sex — the option", ShowMenu(ageMenu), "FloatMenuOption: ASM.CondGeneralAgeThreshold");
ageMenu[0].action!.Invoke();
Check("the age threshold condition: the option adds the condition — «not less than 1 year»", $"{chosenAge!.GetType().Name} {chosenAge.Label}", "AgeThresholdCondition ASM.CondAgeAtLeast[1]");
string AgeNames(IEnumerable<Pawn> kept) => string.Join(", ", kept.Select(pawn => pawn.LabelShort));
var ageProtect = new ConditionProtectRule { condition = new AgeThresholdCondition { years = 4 }, keepCount = 1 };
Check("the age threshold condition in a protection rule of a kind without a sex: «Оставлять» 1 keeps the first animal not less than 4 years — the one of five years", AgeNames(ageProtect.SelectProtected(LumenHerd())), "A5");
ageProtect.keepCount = 5;
Check("the age threshold condition: «Оставлять» 5 — every animal of five years and more, in the order of the kind", AgeNames(ageProtect.SelectProtected(LumenHerd())), "A5");
ageProtect.condition = new AgeThresholdCondition { atLeast = false, years = 2 };
Check("the age threshold condition: «under 2 years» — the adult of one year and the three young ones", AgeNames(ageProtect.SelectProtected(LumenHerd())), "A1, Y09, Y05, Y02");
ageProtect.keepCount = 2;
Check("the age threshold condition: «Оставлять» 2 of them — the first two", AgeNames(ageProtect.SelectProtected(LumenHerd())), "A1, Y09");

Console.WriteLine("the pregnancy condition's notice of a kind");
Check("«pregnant» cannot be: the notice", new PregnancyCondition().GetKindWarning(lumen), PregnancyImpossibleTip);
Check("«not pregnant» matches every animal: the same notice", new PregnancyCondition { has = false }.GetKindWarning(lumen), PregnancyImpossibleTip);
Check("a kind that can get pregnant: nothing", new PregnancyCondition().GetKindWarning(cow), null);
Check("a kind with sexes but no stage to breed at: the notice too", new PregnancyCondition { has = false }.GetKindWarning(insect), PregnancyImpossibleTip);

Console.WriteLine("the condition without a trait of a kind, its rule of a preset and of a save");
Check("a kind without a sex: no notice — the condition works for every kind", new UnconditionalCondition().GetKindWarning(lumen), null);
Check("a kind with sexes: nothing", new UnconditionalCondition().GetKindWarning(cow), null);
Check("no kind: nothing", new UnconditionalCondition().GetKindWarning(null), null);
var unconditionalPreset = new SpecialListPreset { List = SpecialListKind.Protect, Rules = [new ConditionProtectRulePreset { Condition = new UnconditionalConditionPreset() }] };
var unconditionalList = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
unconditionalList.FromPreset(unconditionalPreset, lumen);
Check("from a list preset: a kind without a sex gets the rule with «Любой»", $"{unconditionalList.rules.Count} {((ConditionSpecialRule)unconditionalList.rules[0]).genderScope}", "1 Any");
unconditionalList.FromPreset(unconditionalPreset, cow);
Check("a kind with sexes gets the rule", string.Join(", ", unconditionalList.rules.Select(rule => rule.GetType().Name)), "ConditionProtectRule");
var unconditionalSaved = new SpecialRulesSettings();
unconditionalSaved.protectRules.Add([(ConditionProtectRule)ConditionSpecialRule.For(SpecialListKind.Protect, new UnconditionalCondition())]);
var unconditionalLoaded = new SpecialRulesSettings();
ScribeTree.Load(ScribeTree.Save(unconditionalSaved.ExposeData), unconditionalLoaded.ExposeData);
ScribeTree.PostLoadInit(unconditionalLoaded.ExposeData);
var unconditionalFromSave = unconditionalLoaded.protectRules.rules.OfType<ConditionSpecialRule>().Single();
Check("from a save: the rule of a kind without a sex stays, without a notice", $"{unconditionalFromSave.condition!.GetType().Name} | {unconditionalFromSave.WorksForKind(lumen)} | {unconditionalFromSave.genderScope}", "UnconditionalCondition | True | Any");
var maleUnconditionalSet = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
maleUnconditionalSet.Add([new ConditionProtectRule { condition = new UnconditionalCondition(), genderScope = GenderScope.Male }]);
var maleLogged = Log.Messages.Count;
maleUnconditionalSet.FitScopes(lumen);
Check("from a save with «Самцами»: a kind without a sex takes «Любой», with a line in the log", $"{((ConditionSpecialRule)maleUnconditionalSet.rules[0]).genderScope} | {Log.Messages.Count - maleLogged} | {Log.Messages.Skip(maleLogged).Any(message => message.Contains("Male -> Any"))}", "Any | 1 | True");

Console.WriteLine("a rule's answer whether it can work for the kind");
Check("the pregnancy rule: a kind that can get pregnant", new PregnancyPriorityRule { has = false }.WorksForKind(cow), true);
Check("a kind without a sex: no", new PregnancyPriorityRule().WorksForKind(lumen), false);
Check("a kind with sexes but no stage to breed at: no", new PregnancyPriorityRule().WorksForKind(insect), false);
Check("no kind: yes — there is no kind to answer for", new PregnancyPriorityRule().WorksForKind(null), true);
Check("the bond rule: every kind", $"{new BondPriorityRule().WorksForKind(lumen)} {new BondPriorityRule().WorksForKind(insect)}", "True True");
var pregnancySpecial = new ConditionProtectRule { condition = new PregnancyCondition() };
Check("a special rule answers as its condition", $"{pregnancySpecial.WorksForKind(cow)} {pregnancySpecial.WorksForKind(lumen)} {pregnancySpecial.WorksForKind(null)}", "True False True");
Check("a special rule of the bond: a kind without a sex", new ConditionProtectRule { condition = new BondCondition() }.WorksForKind(lumen), true);
Check("a special rule whose condition did not read: yes — the rule is dropped for that instead", new ConditionProtectRule().WorksForKind(lumen), true);
Check("the notice follows the answer", $"{pregnancySpecial.GetKindWarning(insect)}|{pregnancySpecial.GetKindWarning(cow) is null}", $"{PregnancyImpossibleTip}|True");

Console.WriteLine("the rules and the settings of a kind without a sex, fitted on every way in");
Check("a new protection rule takes Any at once", ConditionSpecialRule.For(SpecialListKind.Protect, new BondCondition()).genderScope, GenderScope.Any);
Check("a new rule of the pregnancy takes its female sex", ConditionSpecialRule.For(SpecialListKind.ForceCull, new PregnancyCondition()).genderScope, GenderScope.Female);
var withBond = new ConditionProtectRule { condition = new BondCondition(), genderScope = GenderScope.Male, keepCount = 2 };
var taken = withBond.WithConditions([new BondCondition(), new PregnancyCondition()], lumen).ToList();
Check("replaced conditions: every copy fitted to the kind", string.Join(" | ", taken.Select(copy => $"{copy.genderScope} keep={((ConditionProtectRule)copy).keepCount}")), "Any keep=2 | Female keep=2");
Check("the rule itself is left as it was", $"{withBond.genderScope} keep={withBond.keepCount}", "Male keep=2");

var set = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
set.Add([new ConditionProtectRule { condition = new BondCondition(), genderScope = GenderScope.Male }, new ConditionProtectRule { condition = new PregnancyCondition(), genderScope = GenderScope.Male }]);
set.FitScopes(lumen);
Check("the list fits every rule of it", string.Join(" | ", set.rules.Select(ofIt => ((ConditionSpecialRule)ofIt).genderScope)), "Any | Female");

var fittedKind = new KindSettings();
fittedKind.specialRules.protectRules.Add([new ConditionProtectRule { condition = new BondCondition(), genderScope = GenderScope.Male }]);
fittedKind.FitScopes(lumen);
Check("the kind's settings fit their rules", ((ConditionSpecialRule)fittedKind.specialRules.protectRules[0]).genderScope, GenderScope.Any);

// The same rule of a preset reaches the kind's lists only where the kind can have a pregnancy.
var pregnancyPreset = new KindPreset
{
    Priorities = new PrioritySettingsPreset(),
    ProtectRules = [new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = true }, AgeScope = AgeScope.Adult, GenderScope = GenderScope.Male, KeepCount = 3 }],
    ForceCullRules = [new ConditionCullRulePreset { Condition = new PregnancyConditionPreset { Has = false }, AgeScope = AgeScope.Both, GenderScope = GenderScope.Male }],
};
pregnancyPreset.Priorities.SetBucket(RuleBucket.AdultFemale, [new PregnancyRulePreset { Has = true }]);
pregnancyPreset.Priorities.SetBucket(RuleBucket.AdultSexless, [new PregnancyRulePreset { Has = true }]);
var fromPreset = new KindSettings();
fromPreset.FromPreset(pregnancyPreset, cow);
var presetRule = (ConditionProtectRule)fromPreset.specialRules.protectRules[0];
Check("of a kind that can get pregnant: the rule takes the sex it can", $"{presetRule.genderScope} keep={presetRule.keepCount}", "Female keep=3");
Check("…its force-cull twin too, its age and sex fitted", $"{fromPreset.specialRules.forceCullRules.Count} {((ConditionCullRule)fromPreset.specialRules.forceCullRules[0]).genderScope}", "1 Female");
Check("…and its priority rule is in the adult females' list", fromPreset.prioritySettings.Get(RuleBucket.AdultFemale).Count, 1);
string Brought(KindSettings of) => $"{of.specialRules.protectRules.Count} {of.specialRules.forceCullRules.Count} {of.prioritySettings.Get(RuleBucket.AdultFemale).Count} {of.prioritySettings.Get(RuleBucket.AdultSexless).Count}";
fromPreset.FromPreset(pregnancyPreset, lumen);
Check("of a kind without a sex the preset brings none of the three", Brought(fromPreset), "0 0 0 0");
fromPreset.FromPreset(pregnancyPreset, insect);
Check("nor to a kind with sexes but no stage to breed at", Brought(fromPreset), "0 0 0 0");
fromPreset.FromPreset(pregnancyPreset);
Check("without a kind: the special rules and the females' rule stay, the sexless list's one does not belong there", Brought(fromPreset), "1 1 1 0");

Console.WriteLine("a preset's and a copy's pregnancy rule reaches a list only of a kind that can get pregnant");
var lists = new KindPrioritySettings();
List<BasePriorityRulePreset> WithPregnancy() => [new BondRulePreset(), new PregnancyRulePreset { Has = true }, new PregnancyRulePreset { Has = false }];
string Names(IEnumerable<BasePriorityRule> ofList) => string.Join(" ", ofList.Select(r => r.GetType().Name));
const string everyRule = "BondPriorityRule PregnancyPriorityRule PregnancyPriorityRule";
lists.FromPreset(WithPregnancy(), RuleBucket.AdultFemale, cow);
Check("a list preset of a kind that can: every rule", Names(lists.Get(RuleBucket.AdultFemale)), everyRule);
lists.FromPreset(WithPregnancy(), RuleBucket.AdultFemale, insect);
Check("of a kind with sexes but no stage to breed at: the bond alone", Names(lists.Get(RuleBucket.AdultFemale)), "BondPriorityRule");
lists.FromPreset(WithPregnancy(), RuleBucket.AdultSexless, lumen);
Check("of a kind without a sex, its own list: the bond alone", Names(lists.Get(RuleBucket.AdultSexless)), "BondPriorityRule");
lists.FromPreset(WithPregnancy(), RuleBucket.AdultFemale);
Check("no kind: every rule", Names(lists.Get(RuleBucket.AdultFemale)), everyRule);
// The same list preset in a list the rule does not belong in: left out there even for a kind that can get
// pregnant, and without a kind — of the bucket a rule is asked apart from the kind.
lists.FromPreset(WithPregnancy(), RuleBucket.AdultMale, cow);
Check("in the adult males' list of a kind that can get pregnant: the bond alone", Names(lists.Get(RuleBucket.AdultMale)), "BondPriorityRule");
lists.FromPreset(WithPregnancy(), RuleBucket.YoungFemale, cow);
Check("in the young females' list of a kind that can get pregnant: the bond alone", Names(lists.Get(RuleBucket.YoungFemale)), "BondPriorityRule");
lists.FromPreset(WithPregnancy(), RuleBucket.AdultMale);
Check("in the adult males' list without a kind: the bond alone", Names(lists.Get(RuleBucket.AdultMale)), "BondPriorityRule");
// A list preset of the one rule that does not belong here alone leaves the list empty: the list is replaced all the
// same — the outcome a paste of such a buffer shares.
lists.FromPreset([new PregnancyRulePreset { Has = true }], RuleBucket.AdultMale, cow);
Check("a list preset of the pregnancy rule alone in the adult males' list of a kind that can get pregnant: the list is empty", lists.Get(RuleBucket.AdultMale).Count, 0);
lists.FromPreset([new PregnancyRulePreset { Has = true }], RuleBucket.AdultMale);
Check("in the adult males' list without a kind: empty too", lists.Get(RuleBucket.AdultMale).Count, 0);
// The rule's own answer about the six buckets, in the settings' order — what the menu and a preset both ask.
string Belongs(BasePriorityRule rule) => string.Join(" ", KindPrioritySettings.GetBuckets(null).Select(bucket => rule.IsSuitableFor(bucket) ? 1 : 0));
Check("the pregnancy rule belongs in the adult females' list alone", Belongs(new PregnancyPriorityRule { has = false }), "0 0 1 0 0 0");
Check("the bond rule — in every list", Belongs(new BondPriorityRule()), "1 1 1 1 1 1");
// The kind's own preset — every bucket of the kind — comes through the same door.
var whole = new PrioritySettingsPreset();
whole.SetBucket(RuleBucket.AdultFemale, WithPregnancy());
whole.SetBucket(RuleBucket.AdultSexless, WithPregnancy());
var ofKind = new KindPrioritySettings();
ofKind.FromPreset(whole, cow);
Check("the kind's settings from their preset, a kind that can", Names(ofKind.Get(RuleBucket.AdultFemale)), everyRule);
ofKind = new KindPrioritySettings();
ofKind.FromPreset(whole, lumen);
Check("…a kind without a sex: the bond alone", Names(ofKind.Get(RuleBucket.AdultSexless)), "BondPriorityRule");
ofKind = new KindPrioritySettings();
ofKind.FromPreset(whole);
Check("…no kind: the bond alone — the pregnancy rule does not belong in the sexless list", Names(ofKind.Get(RuleBucket.AdultSexless)), "BondPriorityRule");
// Another list copied and pasted: a copy of what the kind can use.
var pasted = new KindPrioritySettings();
var copied = new List<BasePriorityRule> { new BondPriorityRule(), new PregnancyPriorityRule(), new PregnancyPriorityRule { has = false } };
pasted.Paste(RuleBucket.AdultFemale, copied, cow);
Check("pasted to a kind that can: every rule", Names(pasted.Get(RuleBucket.AdultFemale)), everyRule);
Check("as copies, not the very rules", ReferenceEquals(pasted.Get(RuleBucket.AdultFemale)[0], copied[0]), false);
pasted.Paste(RuleBucket.AdultFemale, copied, insect);
Check("to a kind with sexes but no stage to breed at: the bond alone", Names(pasted.Get(RuleBucket.AdultFemale)), "BondPriorityRule");
pasted.Paste(RuleBucket.AdultSexless, copied, lumen);
Check("to a kind without a sex: the bond alone", Names(pasted.Get(RuleBucket.AdultSexless)), "BondPriorityRule");
Check("the copy itself is not touched", copied.Count, 3);
pasted.Paste(RuleBucket.AdultFemale, copied);
Check("no kind: every rule", Names(pasted.Get(RuleBucket.AdultFemale)), everyRule);
// The same copy pasted into a list the pregnancy rule does not belong in (ASM-0060): left out there by the rule's
// own answer about the bucket — the answer the menu and a preset are given —, whatever the kind and without one;
// the bond rule, which belongs in every list, comes as a copy.
pasted.Paste(RuleBucket.AdultMale, copied, cow);
Check("pasted to the adult males' list of a kind that can get pregnant: the bond alone", Names(pasted.Get(RuleBucket.AdultMale)), "BondPriorityRule");
pasted.Paste(RuleBucket.YoungFemale, copied, cow);
Check("…to the young females' list of a kind that can get pregnant: the bond alone", Names(pasted.Get(RuleBucket.YoungFemale)), "BondPriorityRule");
pasted.Paste(RuleBucket.AdultMale, copied, insect);
Check("…to the adult males' list of a kind with sexes but no stage to breed at: the bond alone", Names(pasted.Get(RuleBucket.AdultMale)), "BondPriorityRule");
pasted.Paste(RuleBucket.YoungSexless, copied, lumen);
Check("…to the young sexless list of a kind without a sex: the bond alone", Names(pasted.Get(RuleBucket.YoungSexless)), "BondPriorityRule");
pasted.Paste(RuleBucket.AdultMale, copied);
Check("…to the adult males' list without a kind: the bond alone", Names(pasted.Get(RuleBucket.AdultMale)), "BondPriorityRule");
pasted.Paste(RuleBucket.YoungFemale, copied);
Check("…to the young females' list without a kind: the bond alone", Names(pasted.Get(RuleBucket.YoungFemale)), "BondPriorityRule");
Check("as a copy, not the very rule", ReferenceEquals(pasted.Get(RuleBucket.YoungFemale)[0], copied[0]), false);
Check("the other lists are not touched by a paste into one", Names(pasted.Get(RuleBucket.AdultFemale)), everyRule);
// A buffer nothing of which belongs in the list: the paste replaces the list all the same — with nothing. The
// list had a rule of its own before it; the buffer is not emptied by the paste, so the button stays as it was.
var pregnancyAlone = new List<BasePriorityRule> { new PregnancyPriorityRule { has = true } };
Check("the adult males' list has a rule of its own before the paste", pasted.Get(RuleBucket.AdultMale).Count, 1);
pasted.Paste(RuleBucket.AdultMale, pregnancyAlone, cow);
Check("a buffer of the pregnancy rule alone pasted to the adult males' list of a kind that can get pregnant leaves the list empty", pasted.Get(RuleBucket.AdultMale).Count, 0);
Check("the buffer of one rule is not touched by the paste", pregnancyAlone.Count, 1);
pasted.Paste(RuleBucket.AdultMale, pregnancyAlone);
Check("…without a kind: the list is empty too", pasted.Get(RuleBucket.AdultMale).Count, 0);
// The list window's own apply: its browser reads the file and hands the list to the settings — asked of the browser
// as the game's window, with a list file written the way the mod writes them. The file form needs the converters the
// game registers at startup: the registrations are run as the game would run them.
RuntimeHelpers.RunClassConstructor(typeof(PresetsRegistration).TypeHandle);
RuntimeHelpers.RunClassConstructor(typeof(KindPrioritySettingsRegistration).TypeHandle);
var listFile = new V2PriorityListPresetConverter().ToFile(new PriorityListPreset { Rules = WithPregnancy() }, PresetScope.PriorityList, PriorityPresetBuckets.GetBucket(RuleBucket.AdultSexless));
var listPath = Path.Combine(Path.GetTempPath(), $"asm-with-pregnancy-{Guid.NewGuid():N}.xml");
File.WriteAllText(listPath, PresetSerializer.Serialize(listFile));
var listEntry = new PresetEntry { name = "with pregnancy", path = listPath, scope = PresetScope.PriorityList, bucket = PriorityPresetBuckets.GetBucket(RuleBucket.AdultSexless) };
Check("the file reads back with every rule", PresetRepository.ReadPriorityList(listEntry, lumen, RuleBucket.AdultSexless)?.Rules.Count, 3);
settings = new SlaughterSettings();
var browser = mod.GetType("ASM.Dialog_KindPrioritiesListPresetBrowser", true)!;
var apply = browser.GetMethod("Apply", BindingFlags.Instance | BindingFlags.NonPublic)!;

// The window is built without its constructor — the stand-in's Window lacks what a browser's one sets — and given by
// hand the three fields Apply reads.
string AppliedIn(ThingDef kind, RuleBucket bucket)
{
    var window = RuntimeHelpers.GetUninitializedObject(browser);
    browser.GetField("kind", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(window, kind);
    browser.GetField("bucket", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(window, bucket);
    browser.GetField("prioritySettings", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(window, Lists(settings, kind));

    return $"{apply.Invoke(window, [listEntry])} {Names(Lists(settings, kind).Get(bucket))}";
}

Check("applied in the window of a kind that can get pregnant: every rule", AppliedIn(cow, RuleBucket.AdultFemale), $"True {everyRule}");
Check("in the window of a kind without a sex: the bond alone", AppliedIn(lumen, RuleBucket.AdultSexless), "True BondPriorityRule");
Check("in the window of a kind with sexes but no stage to breed at: the bond alone", AppliedIn(insect, RuleBucket.AdultFemale), "True BondPriorityRule");
// The same file — a list preset of another bucket — applied in the window of a list the rule does not belong in,
// to a kind that can get pregnant: the bucket alone leaves the rule out.
Check("in the window of the adult males' list, a kind that can get pregnant: the bond alone", AppliedIn(cow, RuleBucket.AdultMale), "True BondPriorityRule");
Check("in the window of the young females' list: the bond alone", AppliedIn(cow, RuleBucket.YoungFemale), "True BondPriorityRule");
Check("the file still reads back with every rule", PresetRepository.ReadPriorityList(listEntry, cow, RuleBucket.AdultMale)?.Rules.Count, 3);
// The special list.
var special = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
var specialPreset = new SpecialListPreset
{
    List = SpecialListKind.Protect,
    Rules =
    [
        new ConditionProtectRulePreset { Condition = new BondConditionPreset(), GenderScope = GenderScope.Male, KeepCount = 1 },
        new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = true }, GenderScope = GenderScope.Female, KeepCount = 1 }
    ]
};
string BroughtSpecial() => $"{special.Count} {string.Join(",", special.rules.Select(r => r.GetType().Name))}";
special.FromPreset(specialPreset, cow);
Check("a special-list preset of a kind that can: both rules", BroughtSpecial(), "2 ConditionProtectRule,ConditionProtectRule");
special.FromPreset(specialPreset, lumen);
Check("of a kind without a sex: the bond alone, and its sex fitted", BroughtSpecial() + $" {((ConditionProtectRule)special[0]).genderScope}", "1 ConditionProtectRule Any");
special.FromPreset(specialPreset, insect);
Check("of a kind with sexes but no stage to breed at: the bond alone", BroughtSpecial(), "1 ConditionProtectRule");
special.FromPreset(specialPreset);
Check("no kind: both", BroughtSpecial(), "2 ConditionProtectRule,ConditionProtectRule");
var otherList = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
Check("a preset of the other list still does not apply", otherList.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [new ConditionCullRulePreset { Condition = new BondConditionPreset() }] }, cow), false);

Console.WriteLine("a save of a kind without a sex");
var saved = new SlaughterSettings();
saved.GetKindSettings(lumen).specialRules.protectRules.Add([new ConditionProtectRule { condition = new BondCondition(), ageScope = AgeScope.Adult, genderScope = GenderScope.Female, keepCount = 1 }]);
// A pregnancy rule that came into the lists before the menus stopped offering it: the save keeps it.
saved.GetKindSettings(lumen).specialRules.protectRules.Add([new ConditionProtectRule { condition = new PregnancyCondition() }]);
saved.GetKindSettings(lumen).prioritySettings.Add(RuleBucket.AdultSexless, new PregnancyPriorityRule());
saved.GetKindSettings(cow).specialRules.protectRules.Add([new ConditionProtectRule { condition = new BondCondition(), genderScope = GenderScope.Male, keepCount = 2 }]);
var tree = ScribeTree.Save(saved.ExposeData);
var loaded = new SlaughterSettings();
ScribeTree.Load(tree, loaded.ExposeData);
ScribeTree.PostLoadInit(loaded.ExposeData);
var lumenRule = (ConditionProtectRule)loaded.GetKindSettings(lumen).specialRules.protectRules[0];
Check("a female rule takes Any after the load", lumenRule.genderScope, GenderScope.Any);
Check("its age group and count came back", $"{lumenRule.ageScope} keep={lumenRule.keepCount}", "Adult keep=1");
var cowRule = (ConditionProtectRule)loaded.GetKindSettings(cow).specialRules.protectRules[0];
Check("a rule of a sexed kind is not touched", $"{cowRule.genderScope} keep={cowRule.keepCount}", "Male keep=2");
// The save is not a preset: what the menus no longer offer stays, with its notice.
var savedPregnancy = (ConditionProtectRule)loaded.GetKindSettings(lumen).specialRules.protectRules[1];
Check("a pregnancy rule of the save stays in the protection list of a kind without a sex — with its notice", $"{loaded.GetKindSettings(lumen).specialRules.protectRules.Count} {savedPregnancy.genderScope} {savedPregnancy.GetKindWarning(lumen)}", $"2 Female {PregnancyImpossibleTip}");
var savedPriority = loaded.GetKindSettings(lumen).prioritySettings.Get(RuleBucket.AdultSexless);
Check("…and in its list of rules", $"{savedPriority.Count} {savedPriority[0].GetKindWarning(lumen)}", $"1 {PregnancyImpossibleTip}");

Console.WriteLine("the two directions of a kind without a sex: who follows the globals");
var globals = new GlobalPreferenceSettings();
var directions = new KindPreferenceSettings();
Check("every direction of its buckets equal to the globals': the kind follows them", directions.Matches(globals, lumen), true);
directions.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
Check("a direction of its own in one of its two: it follows no more", directions.Matches(globals, lumen), false);
directions.Set(RuleBucket.AdultSexless, SlaughterPreference.OldestFirst);
directions.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
Check("a direction in a bucket the kind does not have changes nothing", directions.Matches(globals, lumen), true);
Check("the same settings of a sexed kind follow nothing", directions.Matches(globals, cow), false);
Check("and without a kind every bucket is asked", directions.Matches(globals), false);
settings = new SlaughterSettings();
settings.GetKindSettings(lumen).preferenceSettings.Reset(directions);
settings.GetKindSettings(cow).preferenceSettings.Reset(directions);
Check("so the kind without a sex keeps following the globals, the sexed one has settings of its own",
    $"{settings.KindHasCustomPreferenceSettings(lumen)} {settings.KindHasCustomPreferenceSettings(cow)}", "False True");
settings = new SlaughterSettings();
Check("vanilla limits alone are no customization of the mod: the game's own list stays", settings.AnyCustomization, false);
settings.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
Check("a direction of the kind's own is", settings.AnyCustomization, true);
settings = new SlaughterSettings();
settings.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.YoungSexless, SlaughterPreference.YoungestFirst);
Check("one of the young too", settings.AnyCustomization, true);
settings = new SlaughterSettings();
settings.globalSettings.preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
Check("a global one as well", settings.AnyCustomization, true);

// The mod's list stands in for the game's by a limit of a kind without sexes alone: no setting of the mod's is needed,
// and the game's own list cannot work such a limit — it takes the kind's animals under the total limit alone.
AutoSlaughterManager ManagerOf(params AutoSlaughterConfig[] configs) => new() { configs = [.. configs] };
var noSettings = new SlaughterSettings();
Check("nothing of the mod's set and no config: the game's list stays", SlaughterListBuilder.ReplacesGameList(noSettings, ManagerOf()), false);
Check("a sexed kind with limits is no reason", SlaughterListBuilder.ReplacesGameList(noSettings, ManagerOf(Config(cow, females: 3, femalesYoung: 2))), false);
Check("a kind without sexes with the adults' limit: the mod's list stands in", SlaughterListBuilder.ReplacesGameList(noSettings, ManagerOf(Config(lumen, females: 3))), true);
Check("with the young one as well", SlaughterListBuilder.ReplacesGameList(noSettings, ManagerOf(Config(lumen, femalesYoung: 2))), true);
Check("with only the total limit: the game's list is enough", SlaughterListBuilder.ReplacesGameList(noSettings, ManagerOf(Config(lumen, total: 5))), false);
Check("a limit in the males' fields is not the kind's own", SlaughterListBuilder.ReplacesGameList(noSettings, ManagerOf(Config(lumen, males: 2, malesYoung: 1))), false);
Check("among other kinds' configs", SlaughterListBuilder.ReplacesGameList(noSettings, ManagerOf(Config(cow, total: 4), Config(lumen, femalesYoung: 1))), true);
Check("a null config among others", SlaughterListBuilder.ReplacesGameList(noSettings, ManagerOf(Config(cow, total: 4), null)), false);
Check("a config without a kind", SlaughterListBuilder.HasSexlessLimits(new AutoSlaughterConfig()), false);
var oneSetting = new SlaughterSettings();
oneSetting.globalSettings.preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
Check("a setting of the mod's alone, no config", SlaughterListBuilder.ReplacesGameList(oneSetting, ManagerOf()), true);

// The patch asks that very gate: the checks above are of no worth while it still asks of the mod's settings alone.
var patchSource = File.ReadAllText(Path.Combine(Meta("AsmDir"), "..", "..", "Source", "AnimalSlaughterManager", "Slaughter", "Patches", "Patch_AutoSlaughter.cs"));
Check("the patch asks ReplacesGameList, and no setting of the mod's by itself",
    patchSource.Contains("if (comp == null || !SlaughterListBuilder.ReplacesGameList(comp.settings, __instance))") && !patchSource.Contains("AnyCustomization"), true);

// Another mod replaces the same list: Zoology (1.7, its barns) puts a postfix of the same getter that writes a list of
// its own, and its patches come back after a change of its settings — then after the mod's were applied. Without an
// order the postfix applied last runs last, and the mod's list is thrown away. The real Harmony patches the stand-in's
// getter with the mod's patch — its class, as PatchAll applies it, so that Harmony itself reads the order attribute —
// and with a stand-in of the other mod's postfix under its owner; both orders of applying are played, and the other
// mod's patches put back after the mod's, as its settings do. The patches are taken off at the end.
{
    Console.WriteLine("another mod replaces the same list");
    const string otherOwner = "com.abobashark.zoology.bionic";
    const string modOwner = "vesilya.animalslaughtermanager";
    var getter = typeof(AutoSlaughterManager).GetProperty(nameof(AutoSlaughterManager.AnimalsToSlaughter))!.GetMethod!;
    var modHarmony = new Harmony(modOwner);
    var otherHarmony = new Harmony(otherOwner);
    var modPatch = modHarmony.CreateClassProcessor(typeof(Patch_AutoSlaughter_List));
    var otherPatch = otherHarmony.CreateClassProcessor(typeof(OtherModListPatch));
    string ListNames(List<Pawn>? list) => string.Join(",", list?.Select(pawn => pawn.LabelShort) ?? []);
    // What the other mod's postfix was given by the postfixes before it: the game's list while the mod's postfix has not
    // run yet, the mod's list when it ran first. The order is read off the run, not off Harmony's table of patches.
    string Given() => OtherModListPatch.Received ?? "null";

    // Three colony animals of a sexed kind: two males over a limit of one — one of them bonded and kept by a
    // protection rule of the mod's — and a female.
    var kept = Animal(cow, "B4", Gender.Male, true, 4f, bonds: 1);
    var culled = Animal(cow, "C3", Gender.Male, true, 3f);
    var female = Animal(cow, "F4", Gender.Female, true, 4f);

    // The mod's settings — in the game the mod's constructor makes them; the patch's list is built under the mod's
    // logging setting.
    ASMMod.Settings ??= new ASMSettings();

    // A map with the mod's component and the game's list of one animal; the mod's list stands in for the game's
    // only when asked: with a protection rule of the mod's it does (the bonded male is kept, the other one is culled),
    // without any setting of the mod's it does not.
    (AutoSlaughterManager Manager, ASM_MapComp Comp) Scene(bool modReplaces)
    {
        var map = new Map();
        var comp = new ASM_MapComp(map);
        map.components.Add(comp);
        map.mapPawns.SpawnedColonyAnimals.AddRange([kept, culled, female]);

        if (modReplaces)
        {
            comp.settings.GetKindSettings(cow).specialRules.protectRules.Add([KeepBonded(1)]);
        }

        var manager = new AutoSlaughterManager { map = map, configs = [Config(cow, males: 1)] };
        manager.animalsToSlaughterCached.Add(female);
        return (manager, comp);
    }

    // The attribute names the other mod's owner — the id Zoology patches under, and no other.
    var after = typeof(Patch_AutoSlaughter_List).GetCustomAttributes<HarmonyAfter>(inherit: false).SelectMany(attribute => attribute.info.after ?? []).ToArray();
    Check("the patch is ordered after the other mod's patches by their owner", string.Join(" ", after), otherOwner);
    var otherOrders = typeof(OtherModListPatch).GetCustomAttributes<HarmonyAfter>(inherit: false).Count()
        + typeof(OtherModListPatch).GetCustomAttributes<HarmonyBefore>(inherit: false).Count()
        + typeof(OtherModListPatch).GetCustomAttributes<HarmonyPriority>(inherit: false).Count();
    Check("the stand-in of the other mod's postfix carries no order of its own", otherOrders, 0);

    // No patch of the other mod's on the getter (1.6: Zoology has no barns there).
    var (alone, aloneComp) = Scene(modReplaces: true);
    var (untouched, _) = Scene(modReplaces: false);
    modPatch.Patch();
    Check("no other patch on the getter, the mod's list standing in: the mod's list", ListNames(alone.AnimalsToSlaughter), "C3");
    Check("no other patch on the getter, the mod's list standing in: the list the mod built itself", ReferenceEquals(alone.AnimalsToSlaughter, aloneComp.markedForSlaughterPawns), true);
    Check("no other patch on the getter, the game's list left alone: the game's list", ListNames(untouched.AnimalsToSlaughter), "F4");
    modHarmony.Unpatch(getter, HarmonyPatchType.Postfix, modOwner);

    // The mod's patch applied first — the other mod's after it: without the order its postfix, applied last, would run
    // last and its list would stay.
    var (modFirst, modFirstComp) = Scene(modReplaces: true);
    var (modFirstUntouched, _) = Scene(modReplaces: false);
    modPatch.Patch();
    otherPatch.Patch();
    var modFirstList = modFirst.AnimalsToSlaughter;
    Check("the mod's patch applied first: the other's postfix runs before the mod's — it is given the game's list", Given(), "F4");
    Check("the mod's patch applied first, the mod's list standing in: the mod's list", ListNames(modFirstList), "C3");
    Check("the mod's patch applied first, the mod's list standing in: the list the mod built itself", ReferenceEquals(modFirstList, modFirstComp.markedForSlaughterPawns), true);
    Check("the mod's patch applied first, the game's list left alone: the other mod's list", ListNames(modFirstUntouched.AnimalsToSlaughter), "B4,C3");
    modHarmony.Unpatch(getter, HarmonyPatchType.Postfix, modOwner);
    otherHarmony.Unpatch(getter, HarmonyPatchType.Postfix, otherOwner);

    // The other mod's patch applied first.
    var (otherFirst, otherFirstComp) = Scene(modReplaces: true);
    var (otherFirstUntouched, _) = Scene(modReplaces: false);
    otherPatch.Patch();
    modPatch.Patch();
    var otherFirstList = otherFirst.AnimalsToSlaughter;
    Check("the other's patch applied first: the other's postfix runs before the mod's — it is given the game's list", Given(), "F4");
    Check("the other's patch applied first, the mod's list standing in: the mod's list", ListNames(otherFirstList), "C3");
    Check("the other's patch applied first, the mod's list standing in: the list the mod built itself", ReferenceEquals(otherFirstList, otherFirstComp.markedForSlaughterPawns), true);
    Check("the other's patch applied first, the game's list left alone: the other mod's list", ListNames(otherFirstUntouched.AnimalsToSlaughter), "B4,C3");

    // The other mod takes its patches off and puts them back — a setting of its own changed — after the mod's: without
    // the order its postfix, applied last, would run last.
    var (again, againComp) = Scene(modReplaces: true);
    var (againUntouched, _) = Scene(modReplaces: false);
    otherHarmony.Unpatch(getter, HarmonyPatchType.Postfix, otherOwner);
    otherPatch.Patch();
    var againList = again.AnimalsToSlaughter;
    Check("the other's patches put back after the mod's: the other's postfix still runs before the mod's — it is given the game's list", Given(), "F4");
    Check("the other's patches put back after the mod's, the mod's list standing in: the mod's list", ListNames(againList), "C3");
    Check("the other's patches put back after the mod's, the mod's list standing in: the list the mod built itself", ReferenceEquals(againList, againComp.markedForSlaughterPawns), true);
    var againUntouchedList = againUntouched.AnimalsToSlaughter;
    Check("the other's patches put back after the mod's, the game's list left alone: the other mod's list", ListNames(againUntouchedList), "B4,C3");
    Check("the game's list left alone: the other mod's list itself, not a copy", ReferenceEquals(againUntouchedList, OtherModListPatch.LastList), true);

    // Both patches off: the getter is the game's again.
    modHarmony.Unpatch(getter, HarmonyPatchType.Postfix, modOwner);
    otherHarmony.Unpatch(getter, HarmonyPatchType.Postfix, otherOwner);
    Check("both patches taken off: the getter gives the game's list again", ListNames(otherFirst.AnimalsToSlaughter), "F4");
}

// A direction set is that bucket's alone, and a copy carries all six.
string Apart(BasePreferenceSettings of)
{
    var read = new List<string>();

    foreach (var set in KindPrioritySettings.GetBuckets(null))
    {
        of.Reset();
        of.Set(set, SlaughterPreference.YoungestFirst);
        read.Add(string.Join("", KindPrioritySettings.GetBuckets(null).Select(bucket => of.Get(bucket) == SlaughterPreference.YoungestFirst ? "1" : "0")));
    }

    of.Reset();
    return string.Join(" ", read);
}
const string apart = "100000 010000 001000 000100 000010 000001";
Check("in the kind's settings", Apart(settings.GetKindSettings(lumen).preferenceSettings), apart);
Check("and in the global ones", Apart(settings.globalSettings.preferenceSettings), apart);
settings.globalSettings.preferenceSettings.Set(RuleBucket.YoungSexless, SlaughterPreference.YoungestFirst);
Check("a new kind takes the six global directions",
    $"{new KindSettings(settings.globalSettings).preferenceSettings.Get(RuleBucket.YoungSexless)}/{new KindSettings(settings.globalSettings).preferenceSettings.Get(RuleBucket.AdultSexless)}",
    "YoungestFirst/OldestFirst");
Check("in the list window of such a kind the other buckets keep the names of their sex",
    $"{KindPrioritySettings.GetTitle(lumen, RuleBucket.AdultMale)} {KindPrioritySettings.GetTitle(lumen, RuleBucket.YoungFemale)}", "ASM.AdultMales ASM.YoungFemales");
Check("a sexed kind's preset carries no direction without a sex",
    $"{settings.GetKindSettings(cow).preferenceSettings.ToPreset(cow).SexlessPref} {settings.GetKindSettings(cow).preferenceSettings.ToPreset(cow).SexlessYoungPref}", "OldestFirst OldestFirst");
settings.GetKindSettings(cow).preferenceSettings.Set(RuleBucket.YoungSexless, SlaughterPreference.YoungestFirst);
Check("nor does the kind's preset as a whole",
    $"{settings.GetKindSettings(cow).ToPreset(cow).Preferences.SexlessPref} {settings.GetKindSettings(cow).ToPreset(cow).Preferences.SexlessYoungPref}", "OldestFirst OldestFirst");
settings.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultMale, SlaughterPreference.YoungestFirst);
settings.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.YoungSexless, SlaughterPreference.YoungestFirst);
Check("one of a kind without a sex carries its two, and no direction of the males",
    $"{settings.GetKindSettings(lumen).ToPreset(lumen).Preferences.MalePref} {settings.GetKindSettings(lumen).ToPreset(lumen).Preferences.SexlessYoungPref}", "OldestFirst YoungestFirst");

Console.WriteLine("the presets of a kind without a sex");
// The six lists in the settings' order: males, young males, females, young females, without a sex, young without it.
string Six(KindPreset model) =>
    $"{model.Priorities.PriorityRulesAdultMale.Count}{model.Priorities.PriorityRulesYoungMale.Count}{model.Priorities.PriorityRulesAdultFemale.Count}" +
    $"{model.Priorities.PriorityRulesYoungFemale.Count}{model.Priorities.PriorityRulesAdultSexless.Count}{model.Priorities.PriorityRulesYoungSexless.Count}";

settings = new SlaughterSettings();
var own = settings.GetKindSettings(lumen);
own.prioritySettings.Add(RuleBucket.AdultSexless, new BondPriorityRule());
own.prioritySettings.Add(RuleBucket.AdultSexless, new BondPriorityRule { has = false });
own.prioritySettings.Add(RuleBucket.YoungSexless, new BondPriorityRule());
own.preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
var preset = own.ToPreset(lumen);
Check("the kind's preset carries its two lists alone", Six(preset), "000021");
Check("and its two directions", $"{preset.Preferences.SexlessPref} {preset.Preferences.SexlessYoungPref}", "YoungestFirst OldestFirst");

settings = new SlaughterSettings();
Lists(settings, cow).Add(RuleBucket.AdultMale, new BondPriorityRule());
Lists(settings, cow).Add(RuleBucket.AdultSexless, new BondPriorityRule());
var sexed = settings.GetKindSettings(cow).ToPreset(cow);
Check("a sexed kind's preset carries its four alone", Six(sexed), "100000");
Check("nor a list that is not the kind's", $"{sexed.Priorities.PriorityRulesAdultSexless.Count}{sexed.Priorities.PriorityRulesYoungSexless.Count}", "00");

// A preset with something in every list: what each kind takes of it.
var mixed = new KindPreset
{
    Preferences = new PreferenceSettingsPreset
    {
        MalePref = SlaughterPreference.YoungestFirst,
        FemaleYoungPref = SlaughterPreference.YoungestFirst,
        SexlessPref = SlaughterPreference.YoungestFirst,
        SexlessYoungPref = SlaughterPreference.OldestFirst
    },
    Priorities = new PrioritySettingsPreset
    {
        PriorityRulesAdultMale = [new BondRulePreset()],
        PriorityRulesAdultSexless = [new BondRulePreset(), new BondRulePreset()],
        PriorityRulesYoungSexless = [new BondRulePreset()]
    }
};
var target = new SlaughterSettings();
target.GetKindSettings(lumen).FromPreset(mixed, lumen);
Check("to a kind without a sex: its two lists", Six(target.GetKindSettings(lumen).ToPreset(lumen)), "000021");
Check("and no male or female list of the kind is filled", Foreign(target, lumen), none);
Check("its two directions, and none of the males and females",
    $"{target.GetKindSettings(lumen).preferenceSettings.Get(RuleBucket.AdultSexless)}/{target.GetKindSettings(lumen).preferenceSettings.Get(RuleBucket.YoungSexless)} " +
    $"{target.GetKindSettings(lumen).preferenceSettings.Get(RuleBucket.AdultMale)}/{target.GetKindSettings(lumen).preferenceSettings.Get(RuleBucket.YoungFemale)}",
    "YoungestFirst/OldestFirst OldestFirst/OldestFirst");
target = new SlaughterSettings();
Lists(target, cow).Add(RuleBucket.AdultFemale, new BondPriorityRule());
target.GetKindSettings(cow).FromPreset(mixed, cow);
Check("to a sexed kind: its four lists, the kind's own replaced", Six(target.GetKindSettings(cow).ToPreset(cow)), "100000");
Check("its four directions, and none without a sex",
    $"{target.GetKindSettings(cow).preferenceSettings.Get(RuleBucket.AdultMale)}/{target.GetKindSettings(cow).preferenceSettings.Get(RuleBucket.YoungFemale)} " +
    $"{target.GetKindSettings(cow).preferenceSettings.Get(RuleBucket.AdultSexless)}/{target.GetKindSettings(cow).preferenceSettings.Get(RuleBucket.YoungSexless)}",
    "YoungestFirst/YoungestFirst OldestFirst/OldestFirst");
target = new SlaughterSettings();
Lists(target, lumen).Add(RuleBucket.AdultSexless, new BondPriorityRule());
target.GetKindSettings(lumen).FromPreset(sexed, lumen);
Check("a preset saved from a sexed kind leaves the lists without a sex empty — as every preset replaces the kind's settings",
    Six(target.GetKindSettings(lumen).ToPreset(lumen)), "000000");

Console.WriteLine("the file of a kind's preset");
// The registrations the game runs from the mod's static constructors: the preset converters from theirs, the rule
// converter by hand — the core's own registration opens the game's menus.
RuntimeHelpers.RunClassConstructor(typeof(PresetsRegistration).TypeHandle);
RuleConverters.Add<IV2PriorityRuleConverter>(new V2BondRuleConverter());
var converter = new V2KindPresetConverter();
string Content(KindPreset model) => converter.ToFile(model, PresetScope.Kind).Content;
KindPreset Back(string content) => converter.ToModel(new PresetFile
{
    Version = PresetFormat.CurrentVersion, Scope = PresetScope.Kind, Type = V2KindPreset.FileTypeName, Content = content
})!;
var ownFile = Content(preset);
Check("of a kind without a sex: its two lists are written", ownFile.Contains("<PriorityRulesAdultSexless>") && ownFile.Contains("<PriorityRulesYoungSexless>"), true);
Check("and its two directions always", ownFile.Contains("SexlessPref=\"YoungestFirst\"") && ownFile.Contains("SexlessYoungPref=\"OldestFirst\""), true);
var sexedFile = Content(sexed);
Check("of a sexed kind: no list without a sex", sexedFile.Contains("PriorityRulesAdultSexless") || sexedFile.Contains("PriorityRulesYoungSexless"), false);
Check("its two directions all the same", sexedFile.Contains("SexlessPref=\"OldestFirst\"") && sexedFile.Contains("SexlessYoungPref=\"OldestFirst\""), true);
Check("the one reads back", Six(Back(ownFile)), "000021");
Check("and the other", Six(Back(sexedFile)), "100000");
Check("the directions come back with them", $"{Back(ownFile).Preferences.SexlessPref}/{Back(ownFile).Preferences.SexlessYoungPref}", "YoungestFirst/OldestFirst");
// A file written before the lists and the directions without a sex existed.
var before = Regex.Replace(Regex.Replace(ownFile, "<PriorityRules(Adult|Young)Sexless>.*?</PriorityRules\\1Sexless>", "", RegexOptions.Singleline), " Sexless(Young)?Pref=\"\\w+\"", "");
Check("a file without them reads: the lists are empty", Six(Back(before)), "000000");
Check("the directions are the default ones", $"{Back(before).Preferences.SexlessPref} {Back(before).Preferences.SexlessYoungPref}", "OldestFirst OldestFirst");

Console.WriteLine("a preset of main — written before a kind without a sex had buckets of its own");
// Main kept such a kind's lists and directions in the females' ones, as its saves did; every file of main is of version 1.
// The version-1 converters bring such a kind's slice to its own buckets, told by the animal the slice names.
const string ofMainFile = """
    <SlaughterPreset>
      <Kind animal="Lumen">
        <femalePref>YoungestFirst</femalePref>
        <malePref>YoungestFirst</malePref>
        <PrioAdultMale><Cond type="Bond" has="true" /></PrioAdultMale>
        <PrioAdultFemale><Cond type="Bond" has="true" /><Cond type="Bond" has="false" /></PrioAdultFemale>
        <PrioYoungFemale><Cond type="Bond" has="true" /></PrioYoungFemale>
      </Kind>
      <Kind animal="Cow">
        <femaleYoungPref>YoungestFirst</femaleYoungPref>
        <PrioAdultFemale><Cond type="Bond" has="true" /></PrioAdultFemale>
      </Kind>
      <Kind animal="Gone">
        <femalePref>YoungestFirst</femalePref>
        <PrioAdultFemale><Cond type="Bond" has="true" /></PrioAdultFemale>
      </Kind>
    </SlaughterPreset>
    """;
var allOfMain = new V1AllKindsPresetConverter().ToModel(new PresetFile { Version = 1, Scope = PresetScope.All, Content = ofMainFile })!;
Check("the slice of a kind without a sex comes to its own buckets", $"{allOfMain.Kinds.Count} {Six(allOfMain.Kinds[0])} {allOfMain.Kinds[0].Preferences.SexlessPref}/{allOfMain.Kinds[0].Preferences.FemalePref}/{allOfMain.Kinds[0].Preferences.MalePref}", "3 000021 YoungestFirst/OldestFirst/OldestFirst");
Check("the slice of a kind with sexes as it was read", $"{Six(allOfMain.Kinds[1])} {allOfMain.Kinds[1].Preferences.FemaleYoungPref}/{allOfMain.Kinds[1].Preferences.SexlessYoungPref}", "001000 YoungestFirst/OldestFirst");
Check("the slice of a kind the game no longer has as it was read", $"{Six(allOfMain.Kinds[2])} {allOfMain.Kinds[2].Preferences.FemalePref}/{allOfMain.Kinds[2].Preferences.SexlessPref}", "001000 YoungestFirst/OldestFirst");
target = new SlaughterSettings();
target.GetKindSettings(lumen).FromPreset(allOfMain.Kinds[0], lumen);
target.GetKindSettings(cow).FromPreset(allOfMain.Kinds[1], cow);
Check("to a kind without a sex: the females' lists are its own", Six(target.GetKindSettings(lumen).ToPreset(lumen)), "000021");
Check("and no male or female list of the kind is filled", Foreign(target, lumen), none);
Check("the females' directions its own too, those back at the default",
    $"{target.GetKindSettings(lumen).preferenceSettings.Get(RuleBucket.AdultSexless)}/{target.GetKindSettings(lumen).preferenceSettings.Get(RuleBucket.YoungSexless)} " +
    $"{target.GetKindSettings(lumen).preferenceSettings.Get(RuleBucket.AdultFemale)}/{target.GetKindSettings(lumen).preferenceSettings.Get(RuleBucket.YoungFemale)}",
    "YoungestFirst/OldestFirst OldestFirst/OldestFirst");
Check("to a kind with sexes: as before",
    $"{Six(target.GetKindSettings(cow).ToPreset(cow))} {target.GetKindSettings(cow).preferenceSettings.Get(RuleBucket.AdultFemale)}/{target.GetKindSettings(cow).preferenceSettings.Get(RuleBucket.YoungFemale)}/{target.GetKindSettings(cow).preferenceSettings.Get(RuleBucket.YoungSexless)}",
    "001000 OldestFirst/YoungestFirst/OldestFirst");
var kindOfMain = new V1KindPresetConverter().ToModel(new PresetFile { Version = 1, Scope = PresetScope.Kind, Content = ofMainFile }, lumen)!;
target = new SlaughterSettings();
target.GetKindSettings(lumen).FromPreset(kindOfMain, lumen);
Check("a kind's file of main: the same", Six(target.GetKindSettings(lumen).ToPreset(lumen)), "000021");
target = new SlaughterSettings();
target.GetKindSettings(lumen).FromPreset(allOfMain.Kinds[1], lumen);
Check("a file of main of a kind with sexes gives a kind without a sex no list — a preset fills the kind's own buckets alone", Six(target.GetKindSettings(lumen).ToPreset(lumen)), "000000");
// The list window reads a list out of a file of a wider scope: the kind's bucket takes the females' one of its age.
var ofMainPath = Path.Combine(Path.GetTempPath(), $"asm-of-main-{Guid.NewGuid():N}.xml");
File.WriteAllText(ofMainPath, ofMainFile);
var ofMainEntry = new PresetEntry { name = "of main", path = ofMainPath, scope = PresetScope.All };
Check("a list read out of it for the kind's adults-without-sex bucket", PresetRepository.ReadPriorityList(ofMainEntry, lumen, RuleBucket.AdultSexless)?.Rules.Count, 2);
Check("and for the young ones", PresetRepository.ReadPriorityList(ofMainEntry, lumen, RuleBucket.YoungSexless)?.Rules.Count, 1);
Check("for a kind with sexes: the bucket's own list", PresetRepository.ReadPriorityList(ofMainEntry, cow, RuleBucket.AdultFemale)?.Rules.Count, 1);
File.Delete(ofMainPath);

Console.WriteLine("the folders of the list presets");
Check("the two buckets have folders of their own", $"{PriorityPresetBuckets.GetBucket(RuleBucket.AdultSexless)} {PriorityPresetBuckets.GetBucket(RuleBucket.YoungSexless)}", "AdultSexless YoungSexless");
Check("and the four keep theirs",
    $"{PriorityPresetBuckets.GetBucket(RuleBucket.AdultMale)} {PriorityPresetBuckets.GetBucket(RuleBucket.YoungMale)} {PriorityPresetBuckets.GetBucket(RuleBucket.AdultFemale)} {PriorityPresetBuckets.GetBucket(RuleBucket.YoungFemale)}",
    "AdultMale YoungMale AdultFemale YoungFemale");
Check("a folder names its bucket", $"{PriorityPresetBuckets.GetKey("AdultSexless")} {PriorityPresetBuckets.GetKey("YoungSexless")} {PriorityPresetBuckets.GetKey("AdultFemale")}", "AdultSexless YoungSexless AdultFemale");
Check("a folder of no bucket: nothing", PriorityPresetBuckets.GetKey("Nope")?.ToString() ?? "null", "null");

Console.WriteLine("a save of a kind without a sex: its own lists and directions");
saved = new SlaughterSettings();
Lists(saved, lumen).Add(RuleBucket.AdultSexless, new BondPriorityRule());
Lists(saved, lumen).Add(RuleBucket.AdultSexless, new BondPriorityRule());
Lists(saved, lumen).Add(RuleBucket.YoungSexless, new BondPriorityRule());
saved.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
saved.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.YoungSexless, SlaughterPreference.YoungestFirst);
saved.globalSettings.preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
saved.globalSettings.preferenceSettings.Set(RuleBucket.YoungSexless, SlaughterPreference.YoungestFirst);
tree = ScribeTree.Save(saved.ExposeData);
Check("the save names its two lists", tree.OuterXml.Contains("<priorityAdultSexless>") && tree.OuterXml.Contains("<priorityYoungSexless>"), true);
loaded = new SlaughterSettings();
ScribeTree.Load(tree, loaded.ExposeData);
ScribeTree.PostLoadInit(loaded.ExposeData);
Check("the lists come back", $"{Lists(loaded, lumen).Get(RuleBucket.AdultSexless).Count} {Lists(loaded, lumen).Get(RuleBucket.YoungSexless).Count}", "2 1");
Check("and the directions",
    $"{loaded.GetKindSettings(lumen).preferenceSettings.Get(RuleBucket.AdultSexless)}/{loaded.GetKindSettings(lumen).preferenceSettings.Get(RuleBucket.YoungSexless)} " +
    $"{loaded.globalSettings.preferenceSettings.Get(RuleBucket.AdultSexless)}/{loaded.globalSettings.preferenceSettings.Get(RuleBucket.YoungSexless)}", "YoungestFirst/YoungestFirst YoungestFirst/YoungestFirst");
Check("the save names the keys of the two directions — the kind's and the global ones",
    $"{tree.SelectNodes("//sexlessPref")!.Count} {tree.SelectNodes("//sexlessYoungPref")!.Count} {tree.SelectNodes("//globalSexlessPref")!.Count} {tree.SelectNodes("//globalSexlessYoungPref")!.Count} " +
    $"{tree.SelectNodes("//sexlessPref")![0]!.InnerText} {tree.SelectNodes("//sexlessYoungPref")![0]!.InnerText} {tree.SelectNodes("//globalSexlessYoungPref")![0]!.InnerText}",
    "1 1 1 1 YoungestFirst YoungestFirst YoungestFirst");

// What this build writes, it always writes: every list of a kind — empty ones too — and the two directions without a
// sex of every settings, the default ones too. A save without them is one of an earlier build.
saved = new SlaughterSettings();
Lists(saved, cow).Add(RuleBucket.AdultFemale, new BondPriorityRule());
tree = ScribeTree.Save(saved.ExposeData);
Check("every list of a kind is named, the empty ones too", tree.SelectNodes("//priorityAdultSexless | //priorityYoungSexless")!.Count, 2);
Check("the two directions without a sex of the kind, the default ones too",
    $"{tree.SelectNodes("//sexlessPref")![0]!.InnerText} {tree.SelectNodes("//sexlessYoungPref")![0]!.InnerText}", "OldestFirst OldestFirst");
Check("and of the map", $"{tree.SelectNodes("//globalSexlessPref")![0]!.InnerText} {tree.SelectNodes("//globalSexlessYoungPref")![0]!.InnerText}", "OldestFirst OldestFirst");

Console.WriteLine("a save of main: the kind's lists and directions kept in the females' ones");
// Main had no buckets of a kind without a sex: the kind's lists lay in the females' nodes and its directions in the
// females' keys, and the save has no node of the kind's own. The post-load passes of the settings themselves do not run
// here — their order is the game's to choose — so the root's pass alone must bring everything into place.
saved = new SlaughterSettings();
Lists(saved, lumen).Add(RuleBucket.AdultFemale, new BondPriorityRule());
Lists(saved, lumen).Add(RuleBucket.AdultFemale, new BondPriorityRule { has = false });
// A rule whose def is gone is not the kind's to carry: it goes before the lists are moved.
Lists(saved, lumen).Add(RuleBucket.AdultFemale, new DiseasePriorityRule { disease = null! });
Lists(saved, lumen).Add(RuleBucket.YoungFemale, new BondPriorityRule());
Lists(saved, lumen).Add(RuleBucket.AdultMale, new BondPriorityRule());
saved.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
saved.globalSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
Lists(saved, cow).Add(RuleBucket.AdultFemale, new BondPriorityRule());
tree = ScribeTree.Save(saved.ExposeData);
var ofMainSave = (XmlElement)tree.CloneNode(true);
const string ofMainNodes = "//priorityAdultSexless | //priorityYoungSexless | //sexlessPref | //sexlessYoungPref | //globalSexlessPref | //globalSexlessYoungPref";
foreach (XmlNode node in ofMainSave.SelectNodes(ofMainNodes)!.Cast<XmlNode>().ToList())
{
    node.ParentNode!.RemoveChild(node);
}

int logged = Log.Messages.Count;
loaded = new SlaughterSettings();
ScribeTree.Load(ofMainSave, loaded.ExposeData);

ScribeTree.PostLoadInit(loaded.ExposeData);
string Every(ThingDef kind) => string.Join(" ", KindPrioritySettings.GetBuckets(null).Select(bucket => $"{bucket}={Lists(loaded, kind).Get(bucket).Count}"));
const string empty = "AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0 AdultSexless=0 YoungSexless=0";
string Directions(BasePreferenceSettings of) => $"{of.Get(RuleBucket.AdultSexless)}/{of.Get(RuleBucket.YoungSexless)} {of.Get(RuleBucket.AdultFemale)}/{of.Get(RuleBucket.YoungFemale)}";
Check("loads: the kind's lists are its own, the females' and the males' empty", Every(lumen), "AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0 AdultSexless=2 YoungSexless=1");
Check("the rules as they were", string.Join(",", Lists(loaded, lumen).Get(RuleBucket.AdultSexless).Select(rule => ((BondPriorityRule)rule).has)), "True,False");
Check("the kind's directions taken from the females', those back at the default", Directions(loaded.GetKindSettings(lumen).preferenceSettings), "YoungestFirst/OldestFirst OldestFirst/OldestFirst");
Check("the map's copied, the females' kept for the kinds with sexes", Directions(loaded.globalSettings.preferenceSettings), "YoungestFirst/OldestFirst YoungestFirst/OldestFirst");
Check("a kind with sexes is as it was", $"{Every(cow)} {Directions(loaded.GetKindSettings(cow).preferenceSettings)}", "AdultMale=0 YoungMale=0 AdultFemale=1 YoungFemale=0 AdultSexless=0 YoungSexless=0 OldestFirst/OldestFirst YoungestFirst/OldestFirst");
const string beforeLists = "— the save was written before a kind without sexes had lists of its own.";;
const string beforeKinds = "— the save was written before the kinds without sexes had directions of their own.";
const string beforeDirections = "— the save was written before a kind without sexes had directions of its own.";
var fiveLines =
    $"[ASM] The map's age direction of the ASM.Adults without a sex taken from the females' {beforeKinds} | " +
    $"[ASM] Lumen: 2 priority rules of the ASM.AdultFemales list are now the kind's own {beforeLists} | " +
    $"[ASM] Lumen: 1 priority rule of the ASM.YoungFemales list is now the kind's own {beforeLists} | " +
    "[ASM] Lumen: 1 priority rule of the ASM.AdultMales list dropped after loading — the kind has no sexes. | " +
    $"[ASM] Lumen: the age direction of the ASM.Adults taken from the females' {beforeDirections}";
Check("five lines in the log", string.Join(" | ", Log.Messages.Skip(logged)), fiveLines);
herd = LumenHerd();
herd[1].relations.Counts[bond] = 1;
Check("the engine goes by the carried list and direction: the bonded one kept, the others youngest first", Run(herd, loaded, Config(lumen, females: 1, bonded: true)), "A1, A5");
cows = Cows();
cows[3].relations.Counts[bond] = 1;
Check("a kind with sexes: by its own lists, as before", Run(cows, loaded, Config(cow, females: 1, bonded: true)), "F4");
logged = Log.Messages.Count;
ScribeTree.PostLoadInit(loaded.ExposeData);
Check("the pass once more: nothing left to move or drop", Log.Messages.Count - logged, 0);
Check("and nothing changed", Every(lumen), "AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0 AdultSexless=2 YoungSexless=1");
Check("and the directions stay", $"{Directions(loaded.GetKindSettings(lumen).preferenceSettings)} {Directions(loaded.globalSettings.preferenceSettings)}",
    "YoungestFirst/OldestFirst OldestFirst/OldestFirst YoungestFirst/OldestFirst YoungestFirst/OldestFirst");
logged = Log.Messages.Count;
var moved = loaded;
loaded = new SlaughterSettings();
ScribeTree.Load(ScribeTree.Save(moved.ExposeData), loaded.ExposeData);
ScribeTree.PostLoadInit(loaded.ExposeData);
Check("saved again, the lists are in the kind's own nodes and read back", Every(lumen), "AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0 AdultSexless=2 YoungSexless=1");
Check("without a word", Log.Messages.Count - logged, 0);
Check("the directions with them, the kind's and the map's", $"{Directions(loaded.GetKindSettings(lumen).preferenceSettings)} {Directions(loaded.globalSettings.preferenceSettings)}",
    "YoungestFirst/OldestFirst OldestFirst/OldestFirst YoungestFirst/OldestFirst YoungestFirst/OldestFirst");

// The other order — the settings' own post-load passes before the root's: the same in the end.
logged = Log.Messages.Count;
loaded = new SlaughterSettings();
ScribeTree.Load(ofMainSave, loaded.ExposeData);
ScribeTree.PostLoadInit(loaded.GetKindSettings(lumen).ExposeData);
Check("the kind's own pass first leaves the lists where the save has them", Every(lumen), "AdultMale=1 YoungMale=0 AdultFemale=2 YoungFemale=1 AdultSexless=0 YoungSexless=0");
ScribeTree.PostLoadInit(loaded.ExposeData);
Check("the root's pass then carries them just the same", Every(lumen), "AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0 AdultSexless=2 YoungSexless=1");
Check("and the log is the same", string.Join(" | ", Log.Messages.Skip(logged)), fiveLines);
Check("the directions too", $"{Directions(loaded.GetKindSettings(lumen).preferenceSettings)} {Directions(loaded.globalSettings.preferenceSettings)}",
    "YoungestFirst/OldestFirst OldestFirst/OldestFirst YoungestFirst/OldestFirst YoungestFirst/OldestFirst");

// A kind without a sex that has no rules in a save of main, only a direction of its own: nothing is moved, and its
// lists — null from the missing nodes — are lists.
saved = new SlaughterSettings();
saved.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
tree = ScribeTree.Save(saved.ExposeData);
foreach (XmlNode node in tree.SelectNodes(ofMainNodes)!.Cast<XmlNode>().ToList())
{
    node.ParentNode!.RemoveChild(node);
}
logged = Log.Messages.Count;
loaded = new SlaughterSettings();
ScribeTree.Load(tree, loaded.ExposeData);
ScribeTree.PostLoadInit(loaded.ExposeData);
Check("a kind with no rules in a save of main: its lists are empty lists", Every(lumen), empty);
Check("its direction is carried, and that is all the log says",
    $"{Directions(loaded.GetKindSettings(lumen).preferenceSettings)} | {string.Join(" | ", Log.Messages.Skip(logged))}",
    $"YoungestFirst/OldestFirst OldestFirst/OldestFirst | [ASM] Lumen: the age direction of the ASM.Adults taken from the females' {beforeDirections}");

// A save of the build between main and this one wrote a direction only when it was not the default: with one of the two
// nodes in the save it is not taken for main's — the directions are left as they are.
saved = new SlaughterSettings();
saved.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
saved.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
tree = ScribeTree.Save(saved.ExposeData);

foreach (XmlNode node in tree.SelectNodes("//sexlessYoungPref")!.Cast<XmlNode>().ToList())
{
    node.ParentNode!.RemoveChild(node);
}

logged = Log.Messages.Count;
loaded = new SlaughterSettings();
ScribeTree.Load(tree, loaded.ExposeData);
ScribeTree.PostLoadInit(loaded.ExposeData);
Check("a save with one of the two nodes is not main's: the kind's directions stay, the females' too", Directions(loaded.GetKindSettings(lumen).preferenceSettings), "YoungestFirst/OldestFirst YoungestFirst/OldestFirst");
Check("and nothing is written of it", Log.Messages.Count - logged, 0);

// Main's oldest format: flat condition lists under their old names, no version yet. The stand-in keeps a value whose
// node is missing where the game reads the default, so the version is written out as the game would read it: 0. The
// kind has no special rules in it either: their nodes are missing, their lists are null.
var oldest = new XmlDocument();
oldest.LoadXml("""
    <save>
      <globalFemalePref>YoungestFirst</globalFemalePref>
      <kindSettings>
        <li>
          <key>Lumen</key>
          <value>
            <dataVersion>0</dataVersion>
            <femalePref>YoungestFirst</femalePref>
            <prioAdultMale><li><type>Bond</type><has>true</has></li></prioAdultMale>
            <prioAdultFemale><li><type>Bond</type><has>true</has></li><li><type>Bond</type><has>false</has></li></prioAdultFemale>
            <prioYoungFemale><li><type>Bond</type><has>true</has></li></prioYoungFemale>
          </value>
        </li>
      </kindSettings>
    </save>
    """);
logged = Log.Messages.Count;
loaded = new SlaughterSettings();
ScribeTree.Load((XmlElement)oldest.SelectSingleNode("/save")!, loaded.ExposeData);
ScribeTree.PostLoadInit(loaded.ExposeData);
Check("the oldest format: the lists are carried the same", Every(lumen), "AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0 AdultSexless=2 YoungSexless=1");
Check("the rules as they were", string.Join(",", Lists(loaded, lumen).Get(RuleBucket.AdultSexless).Select(rule => ((BondPriorityRule)rule).has)), "True,False");
Check("the directions", $"{Directions(loaded.GetKindSettings(lumen).preferenceSettings)} {Directions(loaded.globalSettings.preferenceSettings)}",
    "YoungestFirst/OldestFirst OldestFirst/OldestFirst YoungestFirst/OldestFirst YoungestFirst/OldestFirst");
Check("the kind's special rules, missing from the save, are empty lists", $"{loaded.GetKindSettings(lumen).specialRules.protectRules.Count} {loaded.GetKindSettings(lumen).specialRules.forceCullRules.Count}", "0 0");
Check("and the log says the same", string.Join(" | ", Log.Messages.Skip(logged)), fiveLines);

// A save that has the kind's own nodes and rules in buckets the kind has none for: written by the build between this
// one and main, or for a kind that has changed since. They are not the kind's and go, with a line in the log for each.
saved = new SlaughterSettings();
Lists(saved, lumen).Add(RuleBucket.AdultFemale, new BondPriorityRule());
Lists(saved, lumen).Add(RuleBucket.AdultFemale, new BondPriorityRule());
Lists(saved, lumen).Add(RuleBucket.YoungFemale, new BondPriorityRule());
Lists(saved, cow).Add(RuleBucket.AdultSexless, new BondPriorityRule());
saved.globalSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
saved.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
tree = ScribeTree.Save(saved.ExposeData);
logged = Log.Messages.Count;
loaded = new SlaughterSettings();
ScribeTree.Load(tree, loaded.ExposeData);
ScribeTree.PostLoadInit(loaded.ExposeData);
Check("the lists the kind has no bucket for are dropped after loading", $"{Every(lumen)} | {Every(cow)}", $"{empty} | {empty}");
Check("a line in the log for each, and no direction carried", string.Join(" | ", Log.Messages.Skip(logged)),
    "[ASM] Lumen: 2 priority rules of the ASM.AdultFemales list dropped after loading — the kind has no sexes. | " +
    "[ASM] Lumen: 1 priority rule of the ASM.YoungFemales list dropped after loading — the kind has no sexes. | " +
    "[ASM] Cow: 1 priority rule of the ASM.AdultSexless list dropped after loading — the kind has sexes.");
Check("the directions without a sex of such a save are its own, the default", $"{Directions(loaded.GetKindSettings(lumen).preferenceSettings)} {Directions(loaded.globalSettings.preferenceSettings)}",
    "OldestFirst/OldestFirst YoungestFirst/OldestFirst OldestFirst/OldestFirst YoungestFirst/OldestFirst");

Console.WriteLine("the problems of a kind's lists");
settings = new SlaughterSettings();
Lists(settings, lumen).Add(RuleBucket.AdultSexless, new BondPriorityRule());
Lists(settings, lumen).Add(RuleBucket.AdultSexless, new BondPriorityRule());
Check("named as the kind's window names the bucket", Lists(settings, lumen).GetProblemsCountsMessage(lumen), "ASM.Adults (2)");
Check("and by bucket without a kind", Lists(settings, lumen).GetProblemsCountsMessage(), "ASM.AdultSexless (2)");
Check("counted for the kind", Lists(settings, lumen).CountProblems(lumen), 2);
Lists(settings, lumen).Add(RuleBucket.AdultFemale, new BondPriorityRule());
Lists(settings, lumen).Add(RuleBucket.AdultFemale, new BondPriorityRule());
Check("a list the kind has no bucket for is neither named", Lists(settings, lumen).GetProblemsCountsMessage(lumen), "ASM.Adults (2)");
Check("nor counted for the kind", Lists(settings, lumen).CountProblems(lumen), 2);
Check("but is without a kind", $"{Lists(settings, lumen).CountProblems()} {Lists(settings, lumen).GetProblemsCountsMessage()}", "4 ASM.AdultFemales (2), ASM.AdultSexless (2)");

Console.WriteLine("what the manager table says of such a kind");
// The mod's root is two levels over the folder of the assembly under test, as run-all16 passes it.
string Meta(string key) => Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == key)?.Value ?? "";
string Tip(string language, string key) => XDocument.Load(Path.Combine(Meta("AsmDir"), "..", "..", "Languages", language, "Keyed", "ASM.xml")).Descendants(key).Single().Value;
var russian = Tip("Russian", "ASM.SexlessKindTip");
Check("the Russian tip of the kind's name says where its animals are counted", russian.Contains("«Взрослые самки» и «Молодые самки»"), true);
Check("and that the kind's limits always hold — a limit of theirs turns the mod's list on", russian.Contains("Лимиты вида действуют всегда") && russian.Contains("список забоя составляет мод"), true);
var english = Tip("English", "ASM.SexlessKindTip");
Check("the English one: the same",
    english.Contains("\"Female adult\" and \"Female young\"") && english.Contains("always apply") && english.Contains("the mod builds the slaughter list"), true);
Check("the dash of the males' columns says where they are counted", Tip("Russian", "ASM.SexlessColumnsTip").Contains("колонках самок"), true);
Check("the two new titles", $"{Tip("Russian", "ASM.AdultSexless")} {Tip("Russian", "ASM.YoungSexless")} | {Tip("English", "ASM.AdultSexless")} {Tip("English", "ASM.YoungSexless")}",
    "Взрослые без пола Молодые без пола | Adults without sex Young without sex");
Check("the confirmation of a global change asks by the groups of the kind", Tip("Russian", "ASM.ConfirmGlobalChange").Contains("во всех своих группах"), true);

Console.WriteLine("the game's own list: an animal of no sex is taken under the total limit alone");
// The stand-in has no such code: read of the decompiled source. A run without the source does not pass: the first check fails.
var vanillaFile = Path.Combine(Meta("VanillaDir"), "Verse", "AutoSlaughterManager.cs");
Check("the game's source of the list is found (RIMWORLD_DECOMPILED of .env)", File.Exists(vanillaFile), true);

if (File.Exists(vanillaFile))
{
    var source = File.ReadAllText(vanillaFile);
    var loop = source[source.IndexOf("foreach (Pawn spawnedColonyAnimal in map.mapPawns.SpawnedColonyAnimals)", StringComparison.Ordinal)..];
    loop = Regex.Replace(loop[..loop.IndexOf("tmpAnimals.SortByDescending", StringComparison.Ordinal)], @"\s+", " ");
    Check("an animal of no sex goes to the total list alone: the females' limits do not reach it",
        loop.Contains("else if (spawnedColonyAnimal.gender == Gender.Female)") && loop.Contains("else { tmpAnimals.Add(spawnedColonyAnimal); }"), true);
}

CheckNoErrors("nothing in the game's error log");
// The methods a key leaves untranslated on purpose, each with where it goes — as the scan names them. Every one is a
// helper or a table that translates at its own end: the editor of the age directions takes the help key and
// translates it (GeneralSettingsTab, KindSlaughterPrioritiesTab); the names of the buckets are a dictionary of keys
// (KindPrioritySettings..cctor); the header buttons and the direction pairs are tuples of a key and an action or a
// value (…Tab..ctor, SpecialSettingsTab.get_HeaderButtons, PreferenceSettingsEditor..cctor, SlaughterTableHeader
// ..cctor); the copy and the remove button take their tip's key (ReorderableList); the three keys of a section's
// title, help and preset title are returned as keys. A new name here is a key shown raw unless it is such a carrier.
var carriersListed = string.Join("\n",
    "GeneralSettingsTab..ctor -> PreferenceSettingsEditor..ctor",
    "KindPrioritySettings..cctor -> a generic type.set_Item",
    "KindSlaughterPrioritiesTab..ctor -> PreferenceSettingsEditor..ctor",
    "KindSlaughterPrioritiesTab..ctor -> a generic type..ctor",
    "KindSlaughterPrioritiesTab.DrawRuleRow -> ReorderableList.RemoveButton",
    "PreferenceSettingsEditor..cctor -> a generic type..ctor",
    "SlaughterMeasurement..cctor -> SlaughterMeasurement..ctor",
    "SlaughterTableHeader..cctor -> a generic type..ctor",
    "SpecialRulesListSection`1.DrawRow -> ReorderableList.CopyButton",
    "SpecialRulesListSection`1.DrawRow -> ReorderableList.RemoveButton",
    "SpecialRulesListSection`1.get_HelpKey -> returned",
    "SpecialRulesListSection`1.get_PresetsTitleKey -> returned",
    "SpecialRulesListSection`1.get_TitleKey -> returned",
    "SpecialSettingsTab.get_HeaderButtons -> a generic type..ctor");

Console.WriteLine("a key of the mod never leaves it untranslated");
// Every key is a const, so a key the mod forgot to translate is a literal in some method's IL. The stand-in's
// translator hands the key back as its text, so no run outside the game can tell one from the other. The assembly is
// read as a file then, nothing of it loaded: each literal is followed through its method's code — along every branch
// it may take — until an instruction takes it off the stack. That must be the game's Translate. Anything else carries
// the key on untranslated: the carriers are few, helpers and tables that translate at their own end, and are named
// below — a new one is a bug until it is named.
var byCode = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (OpCode)(f.GetValue(null) ?? default(OpCode))).ToDictionary(op => unchecked((ushort)op.Value));
using var assembly = new PEReader(File.OpenRead(mod.Location));
var metadata = assembly.GetMetadataReader();
var keys = new HashSet<string>(typeof(ASMKeys).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (string)(f.GetRawConstantValue() ?? "")));

// The member a call's token names, as the scan needs it: by name, how many values it takes off the stack, whether it
// gives one back. A call to a method of a generic type or method names a specification: the method is inside it.
(string Name, int Pops, bool Gives) Callee(int token)
{
    // A signature's head: how many values the method takes — its object included — and whether it gives one back; the
    // return type's first byte alone says void.
    (int Takes, bool Gives) Read(BlobHandle signature)
    {
        var blob = metadata.GetBlobReader(signature);
        int header = blob.ReadByte();
        int takes = (header & 0x20) == 0 ? 0 : 1;

        if ((header & 0x10) != 0)
        {
            // A generic method's signature counts its own type parameters before the values it takes.
            blob.ReadCompressedInteger();
        }

        return (takes + blob.ReadCompressedInteger(), blob.ReadByte() != 1);
    }

    var handle = MetadataTokens.EntityHandle(token);

    if (handle.Kind == HandleKind.MethodSpecification)
    {
        handle = metadata.GetMethodSpecification((MethodSpecificationHandle)handle).Method;
    }

    if (handle.Kind == HandleKind.MethodDefinition)
    {
        var definition = metadata.GetMethodDefinition((MethodDefinitionHandle)handle);
        var (takes, gives) = Read(definition.Signature);
        var owner = metadata.GetString(metadata.GetTypeDefinition(definition.GetDeclaringType()).Name);

        return ($"{owner}.{metadata.GetString(definition.Name)}", takes, gives);
    }

    if (handle.Kind == HandleKind.MemberReference)
    {
        var reference = metadata.GetMemberReference((MemberReferenceHandle)handle);
        var (takes, gives) = Read(reference.Signature);
        var owner = reference.Parent.Kind switch
        {
            HandleKind.TypeReference => TypeFullName((TypeReferenceHandle)reference.Parent),
            HandleKind.TypeDefinition => metadata.GetString(metadata.GetTypeDefinition((TypeDefinitionHandle)reference.Parent).Name),
            _ => "a generic type",
        };

        return ($"{owner}.{metadata.GetString(reference.Name)}", takes, gives);
    }

    return ("?", -1, false);
}

string TypeFullName(TypeReferenceHandle handle)
{
    var reference = metadata.GetTypeReference(handle);

    return $"{metadata.GetString(reference.Namespace)}.{metadata.GetString(reference.Name)}";
}

// Where the literal the instruction loads goes: the member that takes it off the stack, "stored" or "returned".
string? GoesTo(List<(int Offset, OpCode Op, int Operand, int[] Targets)> code, Dictionary<int, int> byOffset, int at)
{
    var above = 0;
    var seen = new HashSet<int>();
    var next = new Stack<int>();
    next.Push(at + 1);
    string? lost = null;

    // A branch to where no instruction starts: the code was read wrong, and the scan says so.
    void Push(int where)
    {
        if (byOffset.TryGetValue(where, out int k))
        {
            next.Push(k);
        }
        else
        {
            lost = "a branch to no instruction";
        }
    }

    while (next.TryPop(out int i))
    {
        if (lost != null)
        {
            return lost;
        }

        if (i == code.Count)
        {
            return "off the end";
        }

        if (!seen.Add(i))
        {
            continue;
        }

        var (offset, op, operand, targets) = code[i];
        var call = op == OpCodes.Call || op == OpCodes.Callvirt || op == OpCodes.Newobj;
        (string Name, int Pops, bool Gives) callee = ("", 0, false);

        if (call)
        {
            callee = Callee(operand);
        }
        else if (op == OpCodes.Ret)
        {
            // A value still on the stack at the return is the method's own: with the literal it is the literal.
            return above == 0 ? "returned" : null;
        }
        else if (op.FlowControl == FlowControl.Throw || op == OpCodes.Leave || op == OpCodes.Leave_S || op == OpCodes.Endfinally)
        {
            continue;
        }

        int pops = call ? callee.Pops : op.StackBehaviourPop switch
        {
            StackBehaviour.Pop0 => 0,
            StackBehaviour.Pop1 or StackBehaviour.Popi or StackBehaviour.Popref => 1,
            StackBehaviour.Pop1_pop1 or StackBehaviour.Popi_pop1 or StackBehaviour.Popi_popi or StackBehaviour.Popi_popi8 or StackBehaviour.Popi_popr4 or StackBehaviour.Popi_popr8
                or StackBehaviour.Popref_pop1 or StackBehaviour.Popref_popi or StackBehaviour.Popref_popi_popi or StackBehaviour.Popref_popi_popi8 => 2,
            StackBehaviour.Popi_popi_popi or StackBehaviour.Popref_popi_pop1 or StackBehaviour.Popref_popi_popr4 or StackBehaviour.Popref_popi_popr8 => 3,
            _ => -1,
        };
        int pushes = call ? (callee.Gives ? 1 : 0) : op.StackBehaviourPush switch
        {
            StackBehaviour.Push0 => 0,
            // dup is one pop and two pushes: it leaves one more than it found.
            StackBehaviour.Push1_push1 => 2,
            StackBehaviour.Push1 or StackBehaviour.Pushi or StackBehaviour.Pushi8 or StackBehaviour.Pushr4 or StackBehaviour.Pushr8 or StackBehaviour.Pushref => 1,
            _ => -1,
        };

        if (pops < 0 || pushes < 0)
        {
            return $"unknown {op.Name}";
        }

        if (pops > above)
        {
            return call ? callee.Name : $"taken by {op.Name}";
        }

        above += pushes - pops;

        if (op.FlowControl == FlowControl.Branch)
        {
            Push(operand);
            continue;
        }

        if (op == OpCodes.Switch)
        {
            foreach (var target in targets)
            {
                Push(target);
            }
        }
        else if (op.FlowControl == FlowControl.Cond_Branch)
        {
            Push(operand);
        }

        next.Push(i + 1);
    }

    return lost;
}

var carriers = new SortedSet<string>(StringComparer.Ordinal);

foreach (var methodHandle in metadata.MethodDefinitions)
{
    var method = metadata.GetMethodDefinition(methodHandle);

    if (method.RelativeVirtualAddress == 0)
    {
        continue;
    }

    var il = assembly.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!;
    // The method's instructions: where each starts, what it is, its operand — a branch's distance — and a switch's targets.
    var code = new List<(int Offset, OpCode Op, int Operand, int[] Targets)>();
    var byOffset = new Dictionary<int, int>();

    for (int i = 0; i < il.Length;)
    {
        int offset = i;
        ushort value = il[i++];

        if (value == 0xFE)
        {
            value = (ushort)(0xFE00 | il[i++]);
        }

        var op = byCode[value];
        int operand = 0;
        int[] targets = [];

        switch (op.OperandType)
        {
            case OperandType.InlineNone:
                break;
            case OperandType.ShortInlineBrTarget:
                operand = i + 1 + (sbyte)il[i];
                i += 1;
                break;
            case OperandType.ShortInlineI:
            case OperandType.ShortInlineVar:
                i += 1;
                break;
            case OperandType.InlineVar:
                i += 2;
                break;
            case OperandType.InlineBrTarget:
                operand = i + 4 + BitConverter.ToInt32(il, i);
                i += 4;
                break;
            case OperandType.InlineI:
            case OperandType.ShortInlineR:
                i += 4;
                break;
            case OperandType.InlineI8:
            case OperandType.InlineR:
                i += 8;
                break;
            case OperandType.InlineSwitch:
                int count = BitConverter.ToInt32(il, i);
                i += 4;
                targets = new int[count];

                for (int k = 0; k < count; k++)
                {
                    targets[k] = i + 4 + BitConverter.ToInt32(il, i);
                    i += 4;
                }

                break;
            default:
                operand = BitConverter.ToInt32(il, i);
                i += 4;
                break;
        }

        byOffset[offset] = code.Count;
        code.Add((offset, op, operand, targets));
    }

    for (int i = 0; i < code.Count; i++)
    {
        if (code[i].Op != OpCodes.Ldstr || !keys.Contains(metadata.GetUserString(MetadataTokens.UserStringHandle(code[i].Operand))))
        {
            continue;
        }

        var to = GoesTo(code, byOffset, i);

        if (to is not ("Verse.Translator.Translate" or "Verse.TranslatorFormattedStringExtensions.Translate"))
        {
            var owner = metadata.GetString(metadata.GetTypeDefinition(method.GetDeclaringType()).Name);
            carriers.Add($"{owner}.{metadata.GetString(method.Name)} -> {to}");
        }
    }
}

Check("the keys that leave a method untranslated — these carriers and no others", string.Join("\n", carriers), carriersListed);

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

// An options source that answers with the bucket it was given: the label of its option is the bucket's name.
sealed class BucketTeller : IRuleOptionsSource
{
    public void AddRuleOptions(List<FloatMenuOption> options, RuleBucket bucket, ThingDef animalDef, Action<BasePriorityRule> addRule)
    {
        options.Add(new FloatMenuOption(bucket.ToString(), () => { }));
    }
}

// The other mod's postfix of the same getter, as Zoology's barns (1.7) put it: a list of its own by the game's rules,
// without the mod's rules and protection — here every male of the map. The harness applies it under Zoology's owner; it
// keeps its list so that a check can tell the list itself from a copy, and what it was given by the postfixes before it.
[HarmonyPatch(typeof(AutoSlaughterManager), nameof(AutoSlaughterManager.AnimalsToSlaughter), MethodType.Getter)]
static class OtherModListPatch
{
    public static List<Pawn>? LastList { get; private set; }

    public static string? Received { get; private set; }

    public static void Postfix(AutoSlaughterManager __instance, ref List<Pawn> __result)
    {
        Received = string.Join(",", __result?.Select(pawn => pawn.LabelShort) ?? []);
        LastList = [.. __instance.map.mapPawns.SpawnedColonyAnimals.Where(pawn => pawn.gender == Gender.Male)];
        __result = LastList;
    }
}
