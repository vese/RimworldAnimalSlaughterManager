// The training closure that knows the kind's skills (ASM-0070, Specs/validation-rules.md, «Умения вида»): with a kind the
// group's closure walks the kind's animals — every set of the skills the game lets the kind be trained in, as learned —
// and marks a rule redundant when none of them reaches it, exhausting when none is left after it; «learned X» of a skill
// the kind is not given takes no animal and gets no mark of the closure. Run on the real mod assembly outside the game:
// the cases of the rule with their messages (the headline of each — the lines after it tell of the sets); the lists on
// which the kindless model and this one part; the exhaustion message (the texts are read from the tree); a duplicate
// with the duplicate message alone; a rule of another group below an exhausting one — not marked, and reached by no
// animal of the kind: the rules up to the exhausting one take every animal; and the lists of the rule kinds against
// the animals themselves — the rules' own Matches asked of an animal of the kind with each set of its skills learned,
// not pregnant and pregnant. The game's assembly is a stand-in (asm-stub) holding a copy of the game's own training
// rule and no utility to tell a pregnant animal, so the rule of another group is a stand-in rule of this harness.
// A kind the game trains in no skill has one animal, nothing learned (ASM-0069): the lists of the issue with their
// marks — «not trained» and «fully trained» take the animal, the other levels and «learned X» take none and never
// fire for the kind, by the rules' own Matches; the notice of the row stands on all the levels and on «learned X» —
// it is not a message of the closure; the same lists without a kind show the kindless model.
// Where the assembly has no closure that takes a kind, the lists are validated without one.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Xml.Linq;
using ASM;
using RimWorld;
using Verse;

var failures = 0;
var checks = 0;

// What a check compares; null is a value a rule may give.
void Check(string name, object? actual, object? expected)
{
    checks++;
    var same = Equals(actual, expected);

    if (!same)
    {
        failures++;
    }

    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {actual}{(same ? "" : $", expected [{expected}]")}");
}

// What the game logs in red must not appear where the game would show none: the check counts the lines.
void CheckNoErrors(string name)
{
    Check(name, Log.Errors.Count, 0);
    Log.Errors.Clear();
}

TrainableDef Skill(string name, string label, TrainabilityDef? required, float minSize = 0f, bool byDefault = true, params string[] tags) => new()
{
    defName = name,
    label = label,
    requiredTrainability = required,
    minBodySize = minSize,
    defaultTrainable = byDefault,
    tags = [.. tags]
};

ThingDef Kind(string name, TrainabilityDef? trainability, float size = 1f, string[]? untrainable = null) => new()
{
    defName = name,
    label = name.ToLowerInvariant(),
    race = new RaceProperties
    {
        trainability = trainability,
        baseBodySize = size,
        untrainableTags = untrainable is null ? null : [.. untrainable]
    }
};

Pawn Animal(ThingDef kind, params TrainableDef[] learned)
{
    var pawn = new Pawn { def = kind };
    pawn.training = new Pawn_TrainingTracker { pawn = pawn, Learned = [.. learned] };
    return pawn;
}

// The animal, pregnant: the hediff of pregnancy is what the stand-in rule of another group reads.
Pawn MakePregnant(Pawn animal)
{
    animal.health.hediffSet.hediffs.Add(new Hediff { def = HediffDefOf.Pregnant! });
    return animal;
}

TrainingGeneralPriorityRule Level(TrainingGeneralType type) => new() { type = type };

TrainingPriorityRule Learned(TrainableDef skill) => new() { has = true, trainable = skill };

TrainingPriorityRule NotLearned(TrainableDef skill) => new() { has = false, trainable = skill };

string Show(BasePriorityRule rule) => rule switch
{
    TrainingGeneralPriorityRule level => level.type.ToString(),
    TrainingPriorityRule skill => (skill.has ? "learned " : "not learned ") + skill.trainable?.defName,
    PregnancyStandInRule other => other.Label,
    _ => rule.GetType().Name
};

// Vanilla's five skills with vanilla's demands, and a mod's skill no animal gets by default.
var tameness = Skill("Tameness", "tameness", TrainabilityDefOf.None);
var obedience = Skill("Obedience", "guard", TrainabilityDefOf.Intermediate);
var release = Skill("Release", "attack", TrainabilityDefOf.Intermediate, tags: "Combat");
var rescue = Skill("Rescue", "rescue", TrainabilityDefOf.Advanced, 0.65f, tags: ["Combat", "Help"]);
var haul = Skill("Haul", "haul", TrainabilityDefOf.Advanced, 0.40f, tags: "Work");
var trick = Skill("Trick", "trick", TrainabilityDefOf.Intermediate, byDefault: false);
TrainableDef[] skills = [tameness, obedience, release, rescue, haul, trick];

// Kinds by what the game lets them be trained in: every skill; one alone (tameness); four; three; none at all.
var dog = Kind("Dog", TrainabilityDefOf.Advanced);
var cat = Kind("Cat", TrainabilityDefOf.None, 0.32f);
var fox = Kind("Fox", TrainabilityDefOf.Intermediate, untrainable: ["Combat"]);
var terrier = Kind("Terrier", TrainabilityDefOf.Advanced, 0.5f);
var warg = Kind("Warg", TrainabilityDefOf.Intermediate, 1.3f, untrainable: ["Work", "Rescue"]);
var drake = Kind("Drake", TrainabilityDefOf.Advanced, untrainable: ["Tameness"]);
var beetle = Kind("Beetle", null);
ThingDef[] kinds = [dog, cat, fox, terrier, warg, drake, beetle];

TrainableUtility.TrainableDefsInListOrder.Clear();
TrainableUtility.TrainableDefsInListOrder.AddRange(skills);
DefDatabase<TrainableDef>.AllDefsListForReading.Clear();
DefDatabase<TrainableDef>.AllDefsListForReading.AddRange(skills);
ModsConfig.OdysseyActive = true;
HediffDefOf.Pregnant = new HediffDef { defName = "Pregnant", label = "pregnant" };

var applicability = typeof(TrainingPriorityRule).Assembly.GetType("ASM.TrainingApplicabilityHelper", true)!;
bool IsGiven(TrainableDef skill, ThingDef? kind) => (bool)applicability.GetMethod("IsApplicableToKind", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [skill, kind])!;

// Every animal of the kind: each set of the skills the game lets it be trained in, as learned — not pregnant and
// pregnant, the two states of the axis of the other group.
Pawn[] GetAnimalsOf(ThingDef kind)
{
    var given = skills.Where(skill => IsGiven(skill, kind)).ToArray();

    return [.. Enumerable.Range(0, 1 << given.Length).SelectMany(state =>
    {
        var learned = given.Where((_, i) => (state & (1 << i)) != 0).ToArray();
        return new[] { Animal(kind, learned), MakePregnant(Animal(kind, learned)) };
    })];
}

// The closure with the kind where the assembly has it; without one where it has not.
var validateWithKind = typeof(PriorityRuleSet).GetMethod("Validate", [typeof(ThingDef)]);

List<List<string>> Validate(PriorityRuleSet set, ThingDef? kind) =>
    validateWithKind is null ? set.Validate() : (List<List<string>>)validateWithKind.Invoke(set, [kind])!;

// The headline of a message — its first line; the lines after it tell of the sets the rules closed.
string GetHead(string message) => message.Split('\n')[0];

// The problems of the list for the kind: one entry per rule, the headlines of its messages joined by a comma; «-» without any.
string GetProblems(ThingDef? kind, params BasePriorityRule[] rules)
{
    var set = new PriorityRuleSet();

    foreach (var rule in rules)
    {
        set.Add(rule);
    }

    return string.Join(" | ", Validate(set, kind).Select((problems, index) => $"{index + 1}:" + (problems is { Count: > 0 } ? string.Join(",", problems.Select(GetHead).Distinct()) : "-")));
}

// The rule as a message names it: the caption of its row and its 1-based number. No language data outside the game,
// so the stand-in shows the key of the name and its two arguments; the number is the rule's place in the list.
string Ref(BasePriorityRule rule, int number) => $"ASM.ValidationRuleRef[{rule.Label}, {number}]";

string Meta(string key) => Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(attribute => attribute.Key == key)?.Value ?? "";

string GetExhaustsText(string language) => XDocument.Load(Path.Combine(Meta("AsmDir"), "..", "..", "Languages", language, "Keyed", "ASM.xml")).Descendants("ASM.ValidationExhausts").Single().Value;

var full = Level(TrainingGeneralType.Full);
var partial = Level(TrainingGeneralType.Partial);
var none = Level(TrainingGeneralType.None);
var partOrFull = Level(TrainingGeneralType.PartialOrFull);

Console.WriteLine("the kind's skills in the closure");
Check("«learned X» above «fully trained», X given to the kind: the lower is redundant, the upper named",
    GetProblems(dog, Learned(tameness), full), $"1:- | 2:ASM.ValidationRedundant[{Ref(Learned(tameness), 1)}]");
Check("[«not trained», «trained partially», «learned X»], X given: the third takes the fully trained — the last, it exhausts",
    GetProblems(dog, none, partial, Learned(tameness)), "1:- | 2:- | 3:ASM.ValidationExhausts");
Check("a kind with the one skill X: «learned X» above «fully trained» — the same animals, the lower redundant",
    GetProblems(cat, Learned(tameness), full), $"1:- | 2:ASM.ValidationRedundant[{Ref(Learned(tameness), 1)}]");
Check("a kind with the one skill X: «fully trained» above «learned X» — the same animals, the lower redundant",
    GetProblems(cat, full, Learned(tameness)), $"1:- | 2:ASM.ValidationRedundant[{Ref(full, 1)}]");
Check("a kind with the skills X and Y: [«trained partially», «trained partly or fully», «learned X»] — the third redundant, the second alone named",
    GetProblems(fox, partial, partOrFull, Learned(tameness)), $"1:- | 2:- | 3:ASM.ValidationRedundant[{Ref(partOrFull, 2)}]");
Check("a kind with the skills X and Y: [«not trained», «trained partially», «trained partly or fully», «learned X»] — the third exhausting, the fourth redundant, the third alone named",
    GetProblems(fox, none, partial, partOrFull, Learned(tameness)), $"1:- | 2:- | 3:ASM.ValidationExhausts | 4:ASM.ValidationRedundant[{Ref(partOrFull, 3)}]");
Check("[«trained partly or fully», «learned X», «learned X»], X given: the second carries the duplicate message alone, as the third does",
    GetProblems(dog, partOrFull, Learned(tameness), Learned(tameness)), $"1:- | 2:ASM.ValidationDuplicate[{Ref(Learned(tameness), 3)}] | 3:ASM.ValidationDuplicate[{Ref(Learned(tameness), 2)}]");
Check("«trained partially» of a kind with the one skill takes no animal — no mark of the closure", GetProblems(cat, partial), "1:-");
Check("X not given: «learned X» takes no animal — no mark of the closure", GetProblems(cat, Learned(haul)), "1:-");
Check("X not given: [«learned X», «not learned X», «fully trained»] — the second takes every animal and exhausts, the third is redundant",
    GetProblems(cat, Learned(haul), NotLearned(haul), full), $"1:- | 2:ASM.ValidationExhausts | 3:ASM.ValidationRedundant[{Ref(NotLearned(haul), 2)}]");
Check("X not given: «fully trained» above «learned X» — the lower is not marked", GetProblems(cat, full, Learned(haul)), "1:- | 2:-");
Check("X not given: «trained, partly or fully» above «learned X» — the lower is not marked", GetProblems(cat, partOrFull, Learned(haul)), "1:- | 2:-");
Check("X given: «trained, partly or fully» above «learned X» — the lower is redundant", GetProblems(cat, partOrFull, Learned(tameness)), $"1:- | 2:ASM.ValidationRedundant[{Ref(partOrFull, 1)}]");
Check("without a kind: «fully trained» above «learned X» — not redundant, the set of skills is open", GetProblems(null, full, Learned(tameness)), "1:- | 2:-");
Check("without a kind: «learned X» above «fully trained» — not redundant", GetProblems(null, Learned(tameness), full), "1:- | 2:-");
Check("without a kind: «trained, partly or fully» above «learned X» — redundant, as before", GetProblems(null, partOrFull, Learned(haul)), $"1:- | 2:ASM.ValidationRedundant[{Ref(partOrFull, 1)}]");
CheckNoErrors("without an error in the log");

Console.WriteLine("the cache of a list knows the kind");
// The window of the kind after another read of the same lists: the alert's count (it asks with the kind) or a read
// without a kind. The cache of a list must know the kind it answered for — the kindless answer does not pass for the
// kind's one.
string GetWindowAfter(string read, ThingDef kind, params BasePriorityRule[] rules)
{
    var settings = new KindPrioritySettings();
    var bucket = RuleBuckets.GetBucket(true, true);

    foreach (var rule in rules)
    {
        settings.Add(bucket, rule);
    }

    if (read == "alert")
    {
        settings.CountProblems(kind);
    }
    else
    {
        settings.Validate(true, true);
    }

    return string.Join(" | ", settings.Validate(bucket, kind).Select((problems, index) => $"{index + 1}:" + (problems is { Count: > 0 } ? string.Join(",", problems.Select(GetHead).Distinct()) : "-")));
}

int GetAlertCount(ThingDef? kind, params BasePriorityRule[] rules)
{
    var settings = new KindPrioritySettings();
    var bucket = RuleBuckets.GetBucket(true, true);

    foreach (var rule in rules)
    {
        settings.Add(bucket, rule);
    }

    return settings.CountProblems(kind);
}

Check("the alert's count first, then the window of the kind: the marks of the kind are in place",
    GetWindowAfter("alert", dog, Learned(tameness), full), $"1:- | 2:ASM.ValidationRedundant[{Ref(Learned(tameness), 1)}]");
Check("a read without a kind first, then the window of the kind: the marks of the kind are in place",
    GetWindowAfter("kindless", dog, Learned(tameness), full), $"1:- | 2:ASM.ValidationRedundant[{Ref(Learned(tameness), 1)}]");
Check("the alert counts what the window of the kind marks: [«learned X», «fully trained»], X given — one rule", GetAlertCount(dog, Learned(tameness), full), 1);
Check("the alert without a kind counts by the kindless model: the same list — none", GetAlertCount(null, Learned(tameness), full), 0);
CheckNoErrors("without an error in the log");

Console.WriteLine("the exhaustion message, a rule of another group below an exhausting one, and duplicates");
Check("a rule of another group below an exhausting one is not marked: the closure of one group tells nothing of another group's rule",
    GetProblems(cat, partOrFull, NotLearned(haul), new PregnancyPriorityRule()),
    $"1:- | 2:ASM.ValidationExhausts | 3:-");
Check("Russian: every rule below can never fire", GetExhaustsText("Russian"), "Это правило закрывает последнюю комбинацию — все правила ниже никогда не сработают");
Check("English: every rule below can never fire", GetExhaustsText("English"), "This rule closes the last open combination — every rule below it can never fire");

// The first rule of the list that takes each animal — the engine's own search, the first rule that matches whatever
// its group (SlaughterListBuilder.GetRuleMatch); -1 when none does.
int[] GetFirstMatches(BasePriorityRule[] rules, Pawn[] animals) => [.. animals.Select(animal => Array.FindIndex(rules, rule => rule.Matches(animal)))];

// The cat's animals in the order of the sets: nothing learned, then tameness — each not pregnant, then pregnant.
var catAnimals = GetAnimalsOf(cat);
Check("[«trained partly or fully», «not learned: X», «pregnant»], X not given: no animal of the kind comes to the third rule — the first takes the trained animals, the second the rest, pregnant or not",
    string.Join(", ", GetFirstMatches([partOrFull, NotLearned(haul), new PregnancyStandInRule(pregnant: true)], catAnimals)), "1, 1, 0, 0");
Check("the same list with «not pregnant» third: no animal comes to the third rule either",
    string.Join(", ", GetFirstMatches([partOrFull, NotLearned(haul), new PregnancyStandInRule(pregnant: false)], catAnimals)), "1, 1, 0, 0");
Check("control, the list without the exhausting pair — [«trained partly or fully», «pregnant»]: the untrained animals come to the second rule, and the pregnant one of them is taken by it",
    string.Join(", ", GetFirstMatches([partOrFull, new PregnancyStandInRule(pregnant: true)], catAnimals)), "-1, 1, 0, 0");
Check("a duplicate carries the duplicate message alone — with a kind",
    GetProblems(dog, Learned(tameness), Learned(tameness)), $"1:ASM.ValidationDuplicate[{Ref(Learned(tameness), 2)}] | 2:ASM.ValidationDuplicate[{Ref(Learned(tameness), 1)}]");
Check("a duplicate carries the duplicate message alone — without a kind",
    GetProblems(null, full, full), $"1:ASM.ValidationDuplicate[{Ref(full, 2)}] | 2:ASM.ValidationDuplicate[{Ref(full, 1)}]");
Check("a duplicate under the rule that exhausts: the redundant message is gone, the duplicate ones name each other",
    GetProblems(dog, none, partial, full, full), $"1:- | 2:- | 3:ASM.ValidationDuplicate[{Ref(full, 4)}],ASM.ValidationExhausts | 4:ASM.ValidationDuplicate[{Ref(full, 3)}]");
CheckNoErrors("without an error in the log");

Console.WriteLine("a kind the game trains in no skill (ASM-0069)");
// The kind without a skill has one animal — nothing learned; «not trained» and «fully trained» take it, «trained
// partially», «trained partly or fully» and «learned X» of any skill take none and can never fire for the kind. The
// marks of the closure follow the rules' own Matches; a rule that takes no animal carries no mark of the closure —
// the notice of its row tells the player of it (Specs/kind-settings.md, «Строка правила — вид, которому не обучиться
// ничему»). The same lists without a kind show the kindless model, the three blocks, that these part from.
Check("no skill given: [«trained partly or fully», «fully trained»] — the first takes no animal and is not marked, the second is exhausting",
    GetProblems(beetle, partOrFull, full), "1:- | 2:ASM.ValidationExhausts");
Check("no skill given: [«not trained», «fully trained»] — the first exhausting, the second redundant, the first named",
    GetProblems(beetle, none, full), $"1:ASM.ValidationExhausts | 2:ASM.ValidationRedundant[{Ref(none, 1)}]");
Check("no skill given: [«not trained», «trained partially», «fully trained»] — the first exhausting, the second takes no animal and is not marked, the third redundant, the first named",
    GetProblems(beetle, none, partial, full), $"1:ASM.ValidationExhausts | 2:- | 3:ASM.ValidationRedundant[{Ref(none, 1)}]");
Check("no skill given: [«not trained», «trained partly or fully», «fully trained»] — the first exhausting, the second takes no animal and is not marked, the third redundant, the first alone named",
    GetProblems(beetle, none, partOrFull, full), $"1:ASM.ValidationExhausts | 2:- | 3:ASM.ValidationRedundant[{Ref(none, 1)}]");
Check("no skill given: [«fully trained», «not trained»] — the first exhausting, the second redundant, the first named",
    GetProblems(beetle, full, none), $"1:ASM.ValidationExhausts | 2:ASM.ValidationRedundant[{Ref(full, 1)}]");
Check("no skill given: [«fully trained», «trained partly or fully»] — the first exhausting, the second takes no animal and is not marked",
    GetProblems(beetle, full, partOrFull), "1:ASM.ValidationExhausts | 2:-");
Check("no skill given: [«trained partially», «trained partly or fully», «fully trained»] — the first two take no animal and are not marked, the third exhausting",
    GetProblems(beetle, partial, partOrFull, full), "1:- | 2:- | 3:ASM.ValidationExhausts");
Check("no skill given: [«trained partially», «trained partly or fully», «learned X»] — none takes an animal, none is marked",
    GetProblems(beetle, partial, partOrFull, Learned(obedience)), "1:- | 2:- | 3:-");
Check("no skill given: «not trained» alone — exhausting", GetProblems(beetle, none), "1:ASM.ValidationExhausts");
Check("no skill given: «fully trained» alone — exhausting", GetProblems(beetle, full), "1:ASM.ValidationExhausts");
Check("no skill given: «trained partially» alone — takes no animal, not marked", GetProblems(beetle, partial), "1:-");
Check("no skill given: «trained partly or fully» alone — takes no animal, not marked", GetProblems(beetle, partOrFull), "1:-");
Check("no skill given, X not given: «learned X» alone — takes no animal, not marked", GetProblems(beetle, Learned(obedience)), "1:-");
Check("no skill given, X not given: [«learned X», «fully trained»] — the first not marked, the second exhausting",
    GetProblems(beetle, Learned(obedience), full), "1:- | 2:ASM.ValidationExhausts");
Check("no skill given, X not given: [«fully trained», «learned X»] — the first exhausting, the second not marked",
    GetProblems(beetle, full, Learned(obedience)), "1:ASM.ValidationExhausts | 2:-");
Check("no skill given, X not given: [«not trained», «learned X», «fully trained»] — the first exhausting, the second not marked, the third redundant, the first named",
    GetProblems(beetle, none, Learned(obedience), full), $"1:ASM.ValidationExhausts | 2:- | 3:ASM.ValidationRedundant[{Ref(none, 1)}]");
Check("no skill given, X not given: [«learned X», «not learned X», «fully trained»] — the first not marked, the second exhausting, the third redundant, the second named",
    GetProblems(beetle, Learned(obedience), NotLearned(obedience), full), $"1:- | 2:ASM.ValidationExhausts | 3:ASM.ValidationRedundant[{Ref(NotLearned(obedience), 2)}]");
Check("without a kind: [«trained partly or fully», «fully trained»] — the second redundant, the kindless model",
    GetProblems(null, partOrFull, full), $"1:- | 2:ASM.ValidationRedundant[{Ref(partOrFull, 1)}]");
Check("without a kind: [«not trained», «fully trained»] — neither marked, the kindless model", GetProblems(null, none, full), "1:- | 2:-");
Check("without a kind: [«not trained», «trained partially», «fully trained»] — the third exhausting, the kindless model",
    GetProblems(null, none, partial, full), "1:- | 2:- | 3:ASM.ValidationExhausts");
Check("without a kind: [«not trained», «trained partly or fully», «fully trained»] — the second exhausting, the third redundant, the second alone named, the kindless model",
    GetProblems(null, none, partOrFull, full), $"1:- | 2:ASM.ValidationExhausts | 3:ASM.ValidationRedundant[{Ref(partOrFull, 2)}]");

// The whole message of the issue's list for the kind without a skill: the rules above closed no set; the rule
// closes «fully trained». The stand-in shows the keys; the texts themselves are read by closed-sets-check.
string GetWhole(ThingDef? kind, params BasePriorityRule[] rules) => string.Join(" | ", Validate(ToSet(rules), kind).Select(problems => problems is { Count: > 0 } ? string.Join(", ", problems).Replace("\n", " // ") : "-"));

Check("no skill given: the issue's list — the message of the second rule in full: no set closed above, the set it closes",
    GetWhole(beetle, partOrFull, full),
    $"- | {ASMKeys.ValidationExhausts.Translate().Resolve()} // {ASMKeys.ValidationSetsClosedAbove.Translate("").Resolve()} // {ASMKeys.ValidationSetsCloses.Translate(ASMKeys.ValidationSetRef.Translate(full.Label).Resolve()).Resolve()}");

// The animals of the kind without a skill — the one state, nothing learned; not pregnant and pregnant — asked by the
// rules' own Matches: «always» a rule that takes every animal, «never» one that takes none.
var beetleAnimals = GetAnimalsOf(beetle);
string GetMatchCoverage(BasePriorityRule rule) => beetleAnimals.All(animal => rule.Matches(animal)) ? "always" : beetleAnimals.Any(animal => rule.Matches(animal)) ? "sometimes" : "never";

Check("no skill given: the kind has the one animal, nothing learned — not pregnant and pregnant", beetleAnimals.Length, 2);
Check("no skill given: «not trained» and «fully trained» take every animal of the kind — the rules' own Matches",
    string.Join(", ", new[] { none, full }.Select(GetMatchCoverage)), "always, always");
Check("no skill given: «trained partially» and «trained partly or fully» take no animal of the kind — never fire for it",
    string.Join(", ", new[] { partial, partOrFull }.Select(GetMatchCoverage)), "never, never");
Check("no skill given: «learned X» of every skill takes no animal of the kind — never fires for it",
    string.Join(", ", skills.Select(skill => GetMatchCoverage(Learned(skill)))), string.Join(", ", skills.Select(_ => "never")));
Check("no skill given: «not learned X» of every skill takes every animal of the kind",
    string.Join(", ", skills.Select(skill => GetMatchCoverage(NotLearned(skill)))), string.Join(", ", skills.Select(_ => "always")));
Check("no skill given: [«trained partially», «trained partly or fully», «learned X», «not trained»] — every animal comes to the fourth",
    string.Join(", ", GetFirstMatches([partial, partOrFull, Learned(obedience), none], beetleAnimals)), "3, 3");
Check("no skill given: [«trained partially», «trained partly or fully», «learned X», «fully trained»] — every animal is taken by the fourth",
    string.Join(", ", GetFirstMatches([partial, partOrFull, Learned(obedience), full], beetleAnimals)), "3, 3");
Check("the alert counts what the window of the kind marks: [«trained partly or fully», «fully trained»] — one rule, the exhausting one", GetAlertCount(beetle, partOrFull, full), 1);
Check("the alert counts what the window of the kind marks: [«not trained», «fully trained»] — two rules, the exhausting one and the redundant one", GetAlertCount(beetle, none, full), 2);

// The notice of the row — what tells the player of the rules that never fire or that hold for every animal of the
// kind; here which text each level carries, by
// a letter (ASM-0078): `-` no notice, `N` the kind can't be trained in any skill, `A` the rule holds for every
// animal of the kind, `S` the kind can't be trained in this skill, `?` any other text. The notice stands on all four
// levels and on «learned X»: «not trained» and «fully trained» take every animal of the kind and carry `A`; «trained
// partially» and «trained partly or fully» take none and carry `N`; «learned X» takes none and carries the text of a
// rule about one skill the kind is not given. The texts themselves are asked by training-applicability-check.
string GetNoticeMark(BasePriorityRule rule) => rule.GetKindWarning(beetle) switch
{
    null => "-",
    ASMKeys.TrainingSetNotApplicableTip => "N",
    ASMKeys.TrainingSetCoversAllTip => "A",
    ASMKeys.TrainingNotApplicableTip => "S",
    _ => "?",
};

Check("no skill given: the notice of the row stands on «not trained», «trained partially», «trained partly or fully» and «fully trained» — the first and the last carry «the rule holds for every animal of the kind», the two between «the kind can't be trained in any skill»",
    string.Join("", new[] { none, partial, partOrFull, full }.Select(GetNoticeMark)), "ANNA");
Check("no skill given: the notice of the row on «learned X» of every skill — «the kind can't be trained in this skill»", string.Join("", skills.Select(skill => GetNoticeMark(Learned(skill)))), "SSSSSS");
Check("without a kind: no notice", partOrFull.GetKindWarning(null!), null);
CheckNoErrors("without an error in the log");

Console.WriteLine("the closure against the animals of the kind");
// Every list of the rule kinds against the animals themselves: an animal of the kind with each set of its skills
// learned, not pregnant and pregnant, asked by the rules' own Matches. A rule is «R» that is never the first to take
// an animal — redundant, or a duplicate of an earlier rule; «E» when every animal is taken by it or above; «-» when it
// takes no animal at all. The same lists with a rule of another group, at the end and inside: the marks of the
// training rules are compared as without it — the validator marks no rule of another group, so the enumeration
// expects nothing of it; and a rule marked exhausting at k means every animal taken by the rules up to k: no animal,
// pregnant or not, comes to the rules below k, of any group.
var ruleKinds = new List<Func<BasePriorityRule>>
{
    () => none, () => partial, () => partOrFull, () => full,
    () => Learned(tameness), () => NotLearned(tameness),
    () => Learned(obedience), () => NotLearned(obedience),
    () => Learned(haul), () => NotLearned(haul),
    () => Learned(trick), () => NotLearned(trick)
};

// The validator's marks: «E» exhausting; «R» redundant; «D» a rule with a twin that carries the duplicate message
// alone — it is not marked redundant whether or not it fires, so the enumeration expects nothing of it; «-» the rest.
string GetMarksByTheValidator(ThingDef kind, BasePriorityRule[] rules) => string.Join(", ", Validate(ToSet(rules), kind).Select(problems =>
{
    var messages = problems is { Count: > 0 } ? string.Join(",", problems.Select(GetHead)) : "";

    return messages.Contains("ValidationExhausts") ? "E" : messages.Contains("ValidationRedundant") ? "R" : messages.Contains("ValidationDuplicate") ? "D" : "-";
}));

// The same marks: «D» of the validator stands for either mark of the enumeration; a rule of another group is marked
// by no closure, so the enumeration expects nothing of it.
bool IsSameMarking(BasePriorityRule[] rules, string[] validator, string byTheAnimals)
{
    var animals = byTheAnimals.Split(", ");

    return validator.Length == animals.Length && validator.Select((mine, i) => mine == "D" || !IsOfTheTrainingGroup(rules[i]) || mine == animals[i]).All(same => same);
}

bool IsOfTheTrainingGroup(BasePriorityRule rule) => rule.RuleGroupTypes.Contains(typeof(TrainingRuleGroup));

PriorityRuleSet ToSet(BasePriorityRule[] rules)
{
    var set = new PriorityRuleSet();

    foreach (var rule in rules)
    {
        set.Add(rule);
    }

    return set;
}

string GetMarksByTheAnimals(BasePriorityRule[] rules, Pawn[] animals)
{
    var count = rules.Length;
    var matchesAny = new bool[count];
    var comesFirst = new bool[count];
    var animalStaysAfter = new bool[count];

    foreach (var animal in animals)
    {
        var first = -1;

        for (var i = 0; i < count; i++)
        {
            if (!rules[i].Matches(animal))
            {
                continue;
            }

            matchesAny[i] = true;

            if (first < 0)
            {
                first = i;
            }
        }

        // The animal is taken by a rule up to the rule, or stays after it.
        for (var i = 0; i < count; i++)
        {
            if (first < 0 || first > i)
            {
                animalStaysAfter[i] = true;
            }
        }

        if (first >= 0)
        {
            comesFirst[first] = true;
        }
    }

    return string.Join(", ", rules.Select((_, i) => !matchesAny[i] ? "-" : comesFirst[i] ? (animalStaysAfter[i] ? "-" : "E") : "R"));
}

IEnumerable<BasePriorityRule[]> ListsOf(int length)
{
    var indexes = new int[length];

    while (true)
    {
        yield return [.. indexes.Select(i => ruleKinds[i]())];
        var next = length - 1;

        while (next >= 0 && ++indexes[next] == ruleKinds.Count) indexes[next--] = 0;

        if (next < 0) yield break;
    }
}

foreach (var kind in kinds)
{
    var given = skills.Where(skill => IsGiven(skill, kind)).ToArray();
    var animals = GetAnimalsOf(kind);
    var lists = 0;
    var differences = 0;
    var exhaustingLists = 0;

    void Compare(BasePriorityRule[] rules)
    {
        lists++;
        var byTheValidator = GetMarksByTheValidator(kind, rules);
        var byTheAnimals = GetMarksByTheAnimals(rules, animals);

        if (byTheValidator.Contains("E"))
        {
            exhaustingLists++;
        }

        if (IsSameMarking(rules, byTheValidator.Split(", "), byTheAnimals))
        {
            return;
        }

        differences++;

        if (differences <= 5)
        {
            Console.WriteLine($"  differs: [{string.Join("; ", rules.Select(Show))}] — the validator says {byTheValidator}, the animals {byTheAnimals}");
        }
    }

    var otherLists = 0;
    var otherDifferences = 0;
    var belowExhausting = 0;
    var belowExhaustingAtTheEnd = 0;
    var reached = 0;

    // A list with a rule of another group in it: the marks of the training rules, and the property of exhaustion —
    // under a rule the validator marks exhausting no animal comes to the rules below, of any group.
    void CompareWithAnotherGroup(BasePriorityRule[] rules, bool atTheEnd)
    {
        otherLists++;
        var validator = GetMarksByTheValidator(kind, rules).Split(", ");
        var exhausting = Array.IndexOf(validator, "E");

        if (exhausting >= 0 && exhausting < rules.Length - 1)
        {
            belowExhausting++;

            if (atTheEnd)
            {
                belowExhaustingAtTheEnd++;
            }

            reached += GetFirstMatches(rules, animals).Count(first => first < 0 || first > exhausting);
        }

        var byTheAnimals = GetMarksByTheAnimals(rules, animals);

        if (IsSameMarking(rules, validator, byTheAnimals))
        {
            return;
        }

        otherDifferences++;

        if (otherDifferences <= 5)
        {
            Console.WriteLine($"  differs: [{string.Join("; ", rules.Select(Show))}] — the validator says {string.Join(", ", validator)}, the animals {byTheAnimals}");
        }
    }

    // The list with a rule of another group — «pregnant», then «not pregnant» — at its end, and inside it, before
    // the second half.
    void WithAnotherGroup(BasePriorityRule[] rules)
    {
        var half = rules.Length / 2;

        foreach (var pregnant in new[] { true, false })
        {
            CompareWithAnotherGroup([.. rules, new PregnancyStandInRule(pregnant)], atTheEnd: true);
            CompareWithAnotherGroup([.. rules.Take(half), new PregnancyStandInRule(pregnant), .. rules.Skip(half)], atTheEnd: false);
        }
    }

    for (var length = 1; length <= 3; length++)
    {
        foreach (var rules in ListsOf(length))
        {
            Compare(rules);
            WithAnotherGroup(rules);
        }
    }

    var random = new Random(20261219);

    for (var n = 0; n < 400; n++)
    {
        BasePriorityRule[] rules = [.. Enumerable.Range(0, random.Next(4, 8)).Select(_ => ruleKinds[random.Next(ruleKinds.Count)]())];
        Compare(rules);
        WithAnotherGroup(rules);
    }

    Check($"the closure for {kind.defName} ({given.Length} skills given) against the enumeration of the animals", $"{lists} lists, {differences} differences", $"{lists} lists, 0 differences");
    Check($"the lists of {kind.defName} with a rule of another group, at the end and inside: the marks of the training rules as without it", $"{otherLists} lists, {otherDifferences} differences", $"{otherLists} lists, 0 differences");
    Check($"under an exhausting rule of {kind.defName} no animal of the kind, pregnant or not, comes to the rules below, of any group", $"{belowExhausting} lists with rules below an exhausting one, {reached} animals coming to them", $"{belowExhausting} lists with rules below an exhausting one, 0 animals coming to them");
    Check($"with the rule of another group at the end, the lists of {kind.defName} with rules below an exhausting one are the lists with an exhausting rule", belowExhaustingAtTheEnd, 2 * exhaustingLists);
}

CheckNoErrors("without an error in the log");
Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

// A rule of another group for the lists with one: «pregnant» or «not pregnant», the condition of the game's own
// pregnancy rule written over the hediff of pregnancy — the stand-in of the game has no utility to tell a pregnant
// animal, so the game's rule itself cannot be asked. Validated by no group: the closure of one group tells nothing of
// another group's rule.
sealed class PregnancyStandInRule(bool pregnant) : BasePriorityRule
{
    public override string Label => pregnant ? "pregnant" : "not pregnant";

    public override BasePriorityRule Clone() => new PregnancyStandInRule(pregnant);

    public override void ExposeData() { }

    public override BasePriorityRulePreset ToPreset() => throw new NotSupportedException();

    public override bool Matches(Pawn? p) => p?.health.hediffSet.HasHediff(HediffDefOf.Pregnant!) == pregnant;
}
