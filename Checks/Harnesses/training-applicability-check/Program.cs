// The training applicability marks of the rule rows and of the special lists' condition rows, run on the real mod and
// integration assemblies outside the game: what the mod asks the game about a kind and a skill, the notices of the
// skill rules and of the training-level rule, the notice a special rule passes on, the same notices for the training
// conditions of the special lists, and what the training submenus of the rules and of the conditions offer — their
// gray options being exactly the rows that would be marked. From PR #66 up the chain the levels of the training-level
// rule too: what «fully trained» counts for an animal — asked of the game about the animal itself where the helper
// answers for one: its own trainability (a sentience catalyst) and its own size — and the name of the level «trained
// partly, not fully». Not here: the drawing of a row.
// From ASM-0037 (Specs/impossible-items.md) the block at the end: the mod's setting that hides the impossible items —
// in the file of the mod's settings, in the skills submenus and the «Training...» item of both menus, in the rows of
// the trait table — and the notices that stay in the rows of the rules. Where the tree has no such setting, the
// block is left out.
// The game's assembly is a stand-in (asm-stub) holding a copy of the game's own training rule; the integration's is a
// stand-in too.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AnimalTraitExtension;
using ASM;
using RimWorld;
using Verse;
using TraitExtension = AnimalTraitExtension.AnimalTraitExtension;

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

// The condition of the special lists for a training rule of the same kind: the harness fills the lists the way the
// player's clicks would.
TrainingCondition Cond(BasePriorityRule rule) => rule is TrainingPriorityRule trained ? new() { has = trained.has, trainable = trained.trainable } : throw new NotSupportedException(rule.GetType().Name);

// What the game logs in red must not appear where the game would show none: the check counts the lines.
void CheckNoErrors(string name)
{
    Check(name, Log.Errors.Count, 0);
    Log.Errors.Clear();
}

string YesNo(params bool[] values) => string.Join("/", values.Select(value => value ? "True" : "False"));

// The skills and the kinds of the table: vanilla's five skills with vanilla's demands, a mod's skill no animal gets
// by default, and Odyssey's special one that only the kinds listing it can learn.
TrainableDef Skill(string name, string label, TrainabilityDef? required, float minSize = 0f, bool byDefault = true, bool special = false, params string[] tags) => new()
{
    defName = name,
    label = label,
    requiredTrainability = required,
    minBodySize = minSize,
    defaultTrainable = byDefault,
    specialTrainable = special,
    tags = [.. tags]
};

ThingDef Kind(string name, TrainabilityDef? trainability, float size = 1f, string[]? untrainable = null, string[]? trainable = null, TrainableDef[]? special = null) => new()
{
    defName = name,
    label = name.ToLowerInvariant(),
    race = new RaceProperties
    {
        trainability = trainability,
        baseBodySize = size,
        untrainableTags = untrainable is null ? null : [.. untrainable],
        trainableTags = trainable is null ? null : [.. trainable],
        specialTrainables = special is null ? null : [.. special]
    }
};

Pawn Animal(ThingDef kind, params TrainableDef[] learned)
{
    var pawn = new Pawn { def = kind };
    pawn.training = new Pawn_TrainingTracker { pawn = pawn, Learned = [.. learned] };
    return pawn;
}

var tameness = Skill("Tameness", "tameness", TrainabilityDefOf.None);
var obedience = Skill("Obedience", "guard", TrainabilityDefOf.Intermediate);
var release = Skill("Release", "attack", TrainabilityDefOf.Intermediate, tags: "Combat");
var rescue = Skill("Rescue", "rescue", TrainabilityDefOf.Advanced, 0.65f, tags: ["Combat", "Help"]);
var haul = Skill("Haul", "haul", TrainabilityDefOf.Advanced, 0.40f, tags: "Work");
var trick = Skill("Trick", "trick", TrainabilityDefOf.Intermediate, byDefault: false);
var attackTarget = Skill("AttackTarget", "attack target", null, byDefault: false, special: true);
TrainableDef[] skills = [tameness, obedience, release, rescue, haul, trick, attackTarget];

var dog = Kind("Dog", TrainabilityDefOf.Advanced);
var cat = Kind("Cat", TrainabilityDefOf.None, 0.32f);
var terrier = Kind("Terrier", TrainabilityDefOf.Advanced, 0.5f);
var warg = Kind("Warg", TrainabilityDefOf.Intermediate, 1.3f, untrainable: ["Work", "Rescue"]);
var bird = Kind("Bird", TrainabilityDefOf.None, trainable: ["Work"]);
var finch = Kind("Finch", TrainabilityDefOf.None, 0.3f, trainable: ["Work"]);
var rat = Kind("Rat", TrainabilityDefOf.None, 0.2f);
var drake = Kind("Drake", TrainabilityDefOf.Advanced, untrainable: ["Tameness"]);
var hound = Kind("Hound", TrainabilityDefOf.Advanced, special: [attackTarget]);
var beetle = Kind("Beetle", null);
var rock = new ThingDef { defName = "Rock", label = "rock" };
ThingDef[] kinds = [dog, cat, terrier, warg, bird, finch, rat, drake, hound, beetle, rock];

// What a row says for each skill of the table, in the table's order: Y — the kind can be trained in it, N — not.
string Row(Func<TrainableDef, bool> answer) => string.Join(" ", skills.Select(skill => answer(skill) ? "Y" : "N"));

string Notices(Func<TrainableDef, string?> notice) => string.Join(" ", skills.Select(skill => notice(skill) is null ? "-" : "!"));

var mod = typeof(TrainingPriorityRule).Assembly;
var applicability = mod.GetType("ASM.TrainingApplicabilityHelper", true)!;
var appliesMethod = applicability.GetMethod("IsApplicableToKind", BindingFlags.Public | BindingFlags.Static)!;
var trainableMethod = applicability.GetMethod("IsTrainableKind", BindingFlags.Public | BindingFlags.Static)!;
// From the commit that made «fully trained» ask the game about the animal itself up the chain the helper answers for
// an animal too; where the method is not there, the checks of its block are left out.
var appliesToAnimalMethod = applicability.GetMethod("IsApplicableToPawn", BindingFlags.Public | BindingFlags.Static);

bool Applies(TrainableDef? skill, ThingDef? kind) => (bool)appliesMethod.Invoke(null, [skill, kind])!;

bool Trainable(ThingDef? kind) => (bool)trainableMethod.Invoke(null, [kind])!;

// The game lists the skills of the table; the mod's general rule and its submenu read the game's lists.
TrainableUtility.TrainableDefsInListOrder.Clear();
TrainableUtility.TrainableDefsInListOrder.AddRange(skills);
DefDatabase<TrainableDef>.AllDefsListForReading.Clear();
DefDatabase<TrainableDef>.AllDefsListForReading.AddRange(skills);
ModsConfig.OdysseyActive = true;

Console.WriteLine("what the game's rule answers for a kind (tameness obedience release rescue haul trick attack target)");
Check("an advanced animal: every default skill, neither of the two others", Row(skill => Applies(skill, dog)), "Y Y Y Y Y N N");
Check("a kind that is only tame: the rest asks for more wits", Row(skill => Applies(skill, cat)), "Y N N N N N N");
Check("a small advanced animal: rescue asks for a larger body, haul does not", Row(skill => Applies(skill, terrier)), "Y Y Y N Y N N");
Check("a kind forbidden two skills, one by its def name and one by its tag", Row(skill => Applies(skill, warg)), "Y Y Y N N N N");
Check("a kind allowed a skill by its tag despite its wits", Row(skill => Applies(skill, bird)), "Y N N N Y N N");
Check("the same tag on a body too small for the skill", Row(skill => Applies(skill, finch)), "Y N N N N N N");
Check("a kind with the lowest wits", Row(skill => Applies(skill, rat)), "Y N N N N N N");
Check("a kind forbidden tameness but nothing else", Row(skill => Applies(skill, drake)), "N Y Y Y Y N N");
Check("a kind that lists the special skill: it alone can be trained in it", Row(skill => Applies(skill, hound)), "Y Y Y Y Y N Y");
Check("a kind without a trainability: nothing", Row(skill => Applies(skill, beetle)), "N N N N N N N");
Check("a def that is not a pawn's: nothing", Row(skill => Applies(skill, rock)), "N N N N N N N");
Check("without a skill: yes; without a kind: yes", YesNo(Applies(null, dog), Applies(obedience, null)), "True/True");
ModsConfig.OdysseyActive = false;
Check("without Odyssey the game's rule does not ask for the listing", Applies(attackTarget, dog), true);
ModsConfig.OdysseyActive = true;

Console.WriteLine("how the answer is asked");
Pawn_TrainingTracker.Asks.Clear();
Applies(obedience, dog);
Check("the game's rule is asked once, for the skill and the kind, without a pawn",
    Pawn_TrainingTracker.Asks.Select(ask => $"{ask.Trainable?.defName}/{ask.Kind?.defName}/{ask.WithPawn}").Single(), "Obedience/Dog/False");
Pawn_TrainingTracker.Asks.Clear();
Applies(null, dog);
Applies(obedience, null);
Applies(obedience, rock);
Applies(obedience, beetle);
Check("nothing is asked of the game for a lost skill, no kind, a def that is not a pawn's, a kind without a trainability",
    Pawn_TrainingTracker.Asks.Count, 0);

Console.WriteLine("whether a kind can be trained at all");
Check("every kind with one skill, then the two without any", YesNo(Trainable(dog), Trainable(cat), Trainable(terrier), Trainable(warg), Trainable(bird), Trainable(drake), Trainable(hound), Trainable(beetle), Trainable(rock)),
    "True/True/True/True/True/True/True/False/False");
Check("without a kind: yes", Trainable(null), true);
// The list order is the table's order, not the label's: «at least one skill» must look at every skill of the list.
TrainableUtility.TrainableDefsInListOrder.Reverse();
Check("a kind trainable in the last skill of the list alone is still trainable at all", Trainable(cat), true);
TrainableUtility.TrainableDefsInListOrder.Reverse();

Console.WriteLine("the notice of a skill rule");
foreach (var kind in new[] { dog, cat, terrier, warg, bird, finch, rat, drake, hound, beetle, rock })
{
    // «!» where the row carries a notice, «-» where it does not; for «trained» and for «not trained» alike.
    var trained = Notices(skill => new TrainingPriorityRule { trainable = skill }.GetKindWarning(kind));
    var notTrained = Notices(skill => new TrainingPriorityRule { trainable = skill, has = false }.GetKindWarning(kind));
    Check($"{kind.defName}: marked exactly where the kind can't be trained in the skill, whichever the variant",
        trained == notTrained ? trained : $"{trained} | {notTrained}", Row(skill => Applies(skill, kind)).Replace("N", "!").Replace("Y", "-"));
}

Check("a lost skill carries no notice", new TrainingPriorityRule().GetKindWarning(dog), null);
Check("no kind — no notice", new TrainingPriorityRule { trainable = rescue }.GetKindWarning(null!), null);
// The stub answers as the game does: the reason the Training tab shows, or none where the skill is not for the kind.
var tip = ASMKeys.TrainingNotApplicableTip.Translate().Resolve().TrimEnd('.');
var catReason = Pawn_TrainingTracker.CanAssignToTrain(obedience, cat, out _).Reason;
var terrierReason = Pawn_TrainingTracker.CanAssignToTrain(rescue, terrier, out _).Reason;
Check("the notice is the skill's own text with the game's reason, apart from a trait's", YesNo(
    new TrainingPriorityRule { trainable = obedience }.GetKindWarning(cat) == $"{tip}: {catReason}",
    new TrainingPriorityRule { trainable = obedience }.GetKindWarning(cat) == ATSKeys.TraitNotApplicableTip), "True/False");
Check("the notice names the game's reason: not smart enough and too small, trained and not trained alike", YesNo(
    new TrainingPriorityRule { trainable = obedience }.GetKindWarning(cat) == $"{tip}: {catReason}",
    new TrainingPriorityRule { trainable = obedience, has = false }.GetKindWarning(cat) == $"{tip}: {catReason}",
    new TrainingPriorityRule { trainable = rescue }.GetKindWarning(terrier) == $"{tip}: {terrierReason}",
    new TrainingPriorityRule { trainable = rescue, has = false }.GetKindWarning(terrier) == $"{tip}: {terrierReason}"), "True/True/True/True");
Check("where the game names no reason the notice stays the general text: a skill excluded for the kind, a kind without a trainability", YesNo(
    new TrainingPriorityRule { trainable = rescue }.GetKindWarning(warg) == ASMKeys.TrainingNotApplicableTip,
    new TrainingPriorityRule { trainable = rescue, has = false }.GetKindWarning(warg) == ASMKeys.TrainingNotApplicableTip,
    new TrainingPriorityRule { trainable = obedience }.GetKindWarning(beetle) == ASMKeys.TrainingNotApplicableTip,
    new TrainingPriorityRule { trainable = obedience, has = false }.GetKindWarning(beetle) == ASMKeys.TrainingNotApplicableTip), "True/True/True/True");
Check("a rule of another kind keeps no notice", new DiseasePriorityRule().GetKindWarning(beetle), null);

Console.WriteLine("the notice of the training-level rule");
// The four levels of the rule are set by their names through the field, which every level of the chain has.
var typeField = typeof(TrainingGeneralPriorityRule).GetField("type");
var levelNames = new[] { "None", "Partial", "PartialOrFull", "Full" };
TrainingGeneralPriorityRule Level(string name)
{
    var rule = new TrainingGeneralPriorityRule();
    typeField.SetValue(rule, Enum.Parse(typeField.FieldType, name));

    return rule;
}

// The level is told by the rule itself: from PR #66 up the chain «fully trained» of a kind the game can't train
// matches every animal of it — it counts the kind's own skills, and the twelve checks of the spec rule run. (It is
// told by the matches, not by the notice: since ASM-0078 the level carries one — «the rule holds for every animal».)
var fullIsQuiet = Level("Full").Matches(Animal(beetle));

// What tells the level is the matches themselves, not the notice: since ASM-0078 «not trained» and «fully trained» of
// a kind the game can't train carry a notice too — that the rule holds for every animal —, told by the text of «not
// trained», which is the change's own.
var coversAll = Level("None").GetKindWarning(beetle) == "ASM.TrainingSetCoversAllTip";
Check("a kind the game can't train: «fully trained» matches every animal of the kind",
    kinds.Where(kind => !skills.Any(skill => Applies(skill, kind))).All(kind => Level("Full").Matches(Animal(kind))), true);
Check("«not trained» and «fully trained» match an animal of a kind without a trainability; the notices are on them since ASM-0078",
    YesNo(Level("None").Matches(Animal(beetle)), Level("Full").Matches(Animal(beetle)), Level("None").GetKindWarning(beetle) is not null, (Level("Full").GetKindWarning(beetle) is not null) == coversAll),
    "True/True/True/True");

// For each kind: one sign for each of the four levels: since ASM-0078 «not trained» and «fully trained» of a kind the
// game can't train carry a notice too — the rule holds for every animal —, the two levels between them the kind's own.
string Levels(ThingDef kind) => string.Join("", levelNames.Select(name => Level(name).GetKindWarning(kind) is null ? "-" : "!"));
string GetMarksOfKinds(string marks) => string.Join(" ", kinds.Select(kind => $"{kind.defName}:{(Trainable(kind) ? "----" : marks)}"));
Check(coversAll
        ? "every level of the rule carries a notice exactly for the kinds that can't be trained at all"
        : !fullIsQuiet
            ? "every level of the rule carries a notice exactly for the kinds that can't be trained at all"
            : "all levels but «fully trained» carry a notice exactly for the kinds that can't be trained at all",
    string.Join(" ", kinds.Select(kind => $"{kind.defName}:{Levels(kind)}")),
    GetMarksOfKinds(coversAll || !fullIsQuiet ? "!!!!" : "!!!-"));
Check("the notice of «not trained» is the build's own: that the rule holds for every animal, or the kind's",
    Level("None").GetKindWarning(beetle), coversAll ? "ASM.TrainingSetCoversAllTip" : ASMKeys.TrainingSetNotApplicableTip);
Check("the two levels between carry the kind's own text",
    Level("Partial").GetKindWarning(beetle) + " | " + Level("PartialOrFull").GetKindWarning(beetle), $"{ASMKeys.TrainingSetNotApplicableTip} | {ASMKeys.TrainingSetNotApplicableTip}");
Check("«fully trained» of such a kind: since ASM-0078 the same text as «not trained»; before — the kind's own, or none where it counted the kind's skills",
    YesNo(Level("Full").GetKindWarning(beetle) is not null, Level("Full").GetKindWarning(beetle) == Level("None").GetKindWarning(beetle)),
    coversAll || !fullIsQuiet ? "True/True" : "False/False");
Check("no kind — no notice", new TrainingGeneralPriorityRule().GetKindWarning(null!), null);

// The four levels of one animal, the order of the notice above: untrained, trained partly, trained, fully trained.
// «Trained partly» and «fully trained» exclude each other; an animal fully trained is «trained», not «trained partly».
var matches = typeof(TrainingGeneralPriorityRule).GetMethod("Matches")!;
string Four(Pawn pawn) => string.Join("", levelNames.Select(name => (bool)matches.Invoke(Level(name), [pawn])! ? "T" : "F"));

if (fullIsQuiet)
{
    Console.WriteLine("the levels of an animal — the spec rule «Уровень обучения животного»");
    Check("the skills «fully trained» counts are the kind's own, by the game's rule",
        string.Join(" ", kinds.Select(kind => $"{kind.defName}:{skills.Count(skill => Applies(skill, kind))}")),
        "Dog:5 Cat:1 Terrier:4 Warg:3 Bird:2 Finch:1 Rat:1 Drake:4 Hound:6 Beetle:0 Rock:0");
    Check("every skill of the kind learned — fully trained; one skill of the kind missing — trained partly; the skill no kind is given does not count",
        Four(Animal(dog, tameness, obedience, release, rescue, haul)) + " " + Four(Animal(dog, tameness, obedience, release, rescue)), "FFTT FTTF");
    Check("a kind of the lowest wits: fully trained on tameness alone, which never matched before; untrained without it",
        Four(Animal(cat, tameness)) + " " + Four(Animal(cat)), "FFTT TFFF");
    Check("a skill the animal is too small for does not count", Four(Animal(terrier, tameness, obedience, release, haul)), "FFTT");
    Check("a skill the kind is forbidden does not count", Four(Animal(drake, obedience, release, rescue, haul)), "FFTT");
    Check("a skill above the kind's wits does not count", Four(Animal(warg, tameness, obedience, release)), "FFTT");
    Check("a skill allowed by the kind's tag counts", Four(Animal(bird)) + " " + Four(Animal(bird, tameness)), "TFFF FFTT");
    Check("a skill the tag allows against the kind's wits is never learned, by the game's own rule: it does not count either",
        Four(Animal(bird, tameness, haul)) + " " + YesNo(Animal(bird, tameness, haul).training!.HasLearned(haul), Applies(haul, bird)), "FFTT False/True");
    Check("the special skill counts for the kind that lists it", Four(Animal(hound, tameness, obedience, release, rescue, haul)) + " " + Four(Animal(hound, tameness, obedience, release, rescue, haul, attackTarget)), "FTTF FFTT");
    Check("a kind the game trains in no skill: fully trained with nothing learned", Four(Animal(beetle)), "TFFT");
    Check("without an animal, or without a tracker: «fully trained» matches nothing", YesNo(Level("Full").Matches(null), Level("Full").Matches(new Pawn())), "False/False");
    Pawn_TrainingTracker.Asks.Clear();
    Four(Animal(warg, tameness, obedience, release));
    // What tells the two builds of the level apart is the helper's own method for an animal, not a behaviour a mutation
    // can bring back.
    Check(appliesToAnimalMethod is not null
            ? "the levels ask the game about the animal, not about the kind"
            : "the levels ask the game about the kind, not about the animal",
        Pawn_TrainingTracker.Asks.Count > 0 && Pawn_TrainingTracker.Asks.All(ask => ask.WithPawn == (appliesToAnimalMethod is not null)), true);
}

if (appliesToAnimalMethod is not null)
{
    Console.WriteLine("«fully trained» asks the game about the animal itself — the spec rule «Уровень обучения животного»");
    bool AppliesToAnimal(TrainableDef? skill, Pawn? pawn) => (bool)appliesToAnimalMethod.Invoke(null, [skill, pawn])!;

    // Where a tag lets the kind train against its wits, the game's rule for the kind says yes and never reports the skill
    // learned: for the animal the helper says no — the one place the two answers differ.
    Check("for an adult animal of its kind's own size the answer is the kind's, skill for skill, but for the skill a tag allows against the wits",
        string.Join(" | ", kinds.Select(kind => $"{kind.defName}:{Row(skill => AppliesToAnimal(skill, Animal(kind)))}")),
        "Dog:Y Y Y Y Y N N | Cat:Y N N N N N N | Terrier:Y Y Y N Y N N | Warg:Y Y Y N N N N | Bird:Y N N N N N N | Finch:Y N N N N N N | Rat:Y N N N N N N | Drake:N Y Y Y Y N N | Hound:Y Y Y Y Y N Y | Beetle:N N N N N N N | Rock:N N N N N N N");
    Pawn_TrainingTracker.Asks.Clear();
    Check("no skill, no animal, a def that is not a pawn's, a kind without a trainability: no — and nothing asked of the game",
        YesNo(AppliesToAnimal(null, Animal(dog)), AppliesToAnimal(obedience, null), AppliesToAnimal(obedience, Animal(rock)), AppliesToAnimal(obedience, Animal(beetle))) + " " + Pawn_TrainingTracker.Asks.Count,
        "False/False/False/False 0");
    AppliesToAnimal(obedience, Animal(dog));
    Check("the game is asked once, for the skill, the kind and the animal itself",
        Pawn_TrainingTracker.Asks.Select(ask => $"{ask.Trainable?.defName}/{ask.Kind?.defName}/{ask.WithPawn}").Single(), "Obedience/Dog/True");

    // A sentience catalyst (Odyssey) counts the animal one step wittier than its kind: the game's list of trainabilities
    // gives the step, the catalyst is a hediff the table gives the animal.
    DefDatabase<TrainabilityDef>.AllDefsListForReading.Clear();
    DefDatabase<TrainabilityDef>.AllDefsListForReading.AddRange([TrainabilityDefOf.None, TrainabilityDefOf.Intermediate, TrainabilityDefOf.Advanced]);
    var catalyst = new HediffDef { defName = "SentienceCatalyst" };
    HediffDefOf.SentienceCatalyst = catalyst;

    Pawn Catalyst(Pawn pawn)
    {
        pawn.health.hediffSet.hediffs.Add(new Hediff { def = catalyst });

        return pawn;
    }

    // The animal of another body size: the game's pawn has the size factor of its life stage.
    Pawn Sized(float factor, Pawn pawn)
    {
        pawn.ageTracker.CurLifeStage.bodySizeFactor = factor;

        return pawn;
    }

    Check("a sentience catalyst counts the animal a step wittier than its kind: a tamed cat with it is trained partly again, until it learns what the catalyst opened",
        Four(Animal(cat, tameness)) + " " + Four(Catalyst(Animal(cat, tameness))) + " " + Four(Catalyst(Animal(cat, tameness, obedience, release))) + " " + Four(Catalyst(Animal(cat, tameness, obedience, release, rescue))),
        "FFTT FTTF FFTT FFTT");
    Check("what the catalyst does not reach is never learned still: a rescue written to the cat counts nowhere",
        YesNo(Catalyst(Animal(cat, rescue)).training!.HasLearned(rescue)) + " " + Four(Catalyst(Animal(cat, tameness, obedience, release, rescue))), "False FFTT");
    Check("the skill the catalyst opened is training for the other levels too: with it learned alone the cat is «trained»; without the catalyst — «untrained»",
        Four(Catalyst(Animal(cat, obedience))) + " " + Four(Animal(cat, obedience)), "FTTF TFFF");
    Check("a kind already of the highest wits gains nothing from the catalyst", Four(Catalyst(Animal(dog, tameness, obedience, release, rescue, haul))), "FFTT");
    Check("a skill the kind's tag allows against its wits stays above the animal's wits with the catalyst: it is not counted still",
        Four(Catalyst(Animal(bird, tameness, obedience, release))) + " " + Four(Catalyst(Animal(bird, tameness, obedience, release, haul))), "FFTT FFTT");

    Check("a young animal the game keeps a skill from for its size is fully trained without it; grown, the skill opens and it is trained partly",
        Four(Sized(0.5f, Animal(dog, tameness, obedience, release, haul))) + " " + Four(Animal(dog, tameness, obedience, release, haul)) + " " + Four(Animal(dog, tameness, obedience, release, rescue, haul)),
        "FFTT FTTF FFTT");
    Check("a kind the game can't train is fully trained for every animal of it, a catalyst included",
        kinds.Where(kind => !skills.Any(skill => Applies(skill, kind))).All(kind => Level("Full").Matches(Catalyst(Animal(kind)))), true);

    // The name of the level is the game's translation; outside the game the language files are read as text.
    string LevelLine(string language) => XDocument.Load(Path.Combine(Meta("AsmDir"), "..", "..", "Languages", language, "Keyed", "ASM.xml")).Descendants("ASM.CondTrainingPartial").Single().Value;
    Check("the level «trained partly, not fully» is named so in both languages, apart from «trained» and from «trained, partially or fully»",
        LevelLine("Russian") + " | " + LevelLine("English"), "Обучено частично, но не полностью | Trained partially, but not fully");

    // The option that adds the rule is named by the common name of what the rule checks — the release's text of its key,
    // left as it is: no level is named in it (ASM-0027, round 4); its text is read the same way. A key lives in the file of its
    // reader (ASM-0115): the mod's ASM.xml or an integration's file — every file of the language's folder is read, as the game does.
    string GetOptionLine(string language, string key = "ASM.CondTrainingLevel") => Directory.GetFiles(Path.Combine(Meta("AsmDir"), "..", "..", "Languages", language, "Keyed"))
        .Where(file => file.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)).Select(XDocument.Load).SelectMany(document => document.Descendants(key)).Single().Value;
    Check("the option of the training-level rule is named by its common name in both languages, no level named in it — the spec rule «Названия пунктов общих правил»",
        GetOptionLine("Russian") + " | " + GetOptionLine("English"), "Уровень обучения | Training level");

    // The five general options of the hediff and trait rules are named by what the rule checks, in the plural — «Болезни»,
    // «Раны»… (ASM-0027, round 5: the owner's remark in the issue — not «any …», which read as one of the variants; round 7:
    // 19.12.2026 «Наличие …» / «… present» replaced at the owner's request); the texts of their keys are read the same way.
    var generalKeys = new[] { "ASM.CondGeneralAnyDisease", "ASM.CondGeneralAnyInjury", "ASM.CondGeneralAnyLastingInjury", "ASM.CondGeneralAnyImplant", "ASM.CondGeneralAnyTrait" };
    Check("the five general options of the hediff and trait rules are named by what the rule checks, in the plural, in both languages — no «any» and no «presence» left in them",
        string.Join(" | ", generalKeys.Select(key => GetOptionLine("Russian", key) + " / " + GetOptionLine("English", key))),
        "Болезни / Diseases | Раны / Healing injuries | Травмы / Lasting injuries | Импланты / Implants | Черты / Traits");
}

// The tree under test, for the check that reads its language files.
string Meta(string key) => Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(attribute => attribute.Key == key)?.Value ?? "";

Console.WriteLine("the notices of the special lists' conditions — the spec rule «Условие, которого у вида не бывает»");
foreach (var kind in kinds)
{
    // «!» where the row carries a notice, «-» where it does not; for «learned» and for «not learned» alike.
    var learned = Notices(skill => new TrainingCondition { trainable = skill }.GetKindWarning(kind));
    var notLearned = Notices(skill => new TrainingCondition { trainable = skill, has = false }.GetKindWarning(kind));
    Check($"{kind.defName}: the skill condition is marked exactly where the skill rule is, whichever the variant",
        learned == notLearned ? learned : $"{learned} | {notLearned}",
        Notices(skill => new TrainingPriorityRule { trainable = skill }.GetKindWarning(kind)));
}

Check("the condition's notice is the skill's own text with the game's reason, apart from a trait's", YesNo(
    new TrainingCondition { trainable = obedience }.GetKindWarning(cat) == $"{tip}: {catReason}",
    new TrainingCondition { trainable = obedience }.GetKindWarning(cat) == ATSKeys.TraitNotApplicableTip), "True/False");
Check("a lost skill carries no notice", new TrainingCondition().GetKindWarning(dog), null);
Check("no kind — no notice", new TrainingCondition { trainable = rescue }.GetKindWarning(null!), null);
Check("the condition's notice names the game's reason: not smart enough and too small, learned and not learned alike", YesNo(
    new TrainingCondition { trainable = obedience }.GetKindWarning(cat) == $"{tip}: {catReason}",
    new TrainingCondition { trainable = obedience, has = false }.GetKindWarning(cat) == $"{tip}: {catReason}",
    new TrainingCondition { trainable = rescue }.GetKindWarning(terrier) == $"{tip}: {terrierReason}",
    new TrainingCondition { trainable = rescue, has = false }.GetKindWarning(terrier) == $"{tip}: {terrierReason}"), "True/True/True/True");
Check("where the game names no reason the condition's notice stays the general text: a skill excluded for the kind, a kind without a trainability", YesNo(
    new TrainingCondition { trainable = rescue }.GetKindWarning(warg) == ASMKeys.TrainingNotApplicableTip,
    new TrainingCondition { trainable = rescue, has = false }.GetKindWarning(warg) == ASMKeys.TrainingNotApplicableTip,
    new TrainingCondition { trainable = obedience }.GetKindWarning(beetle) == ASMKeys.TrainingNotApplicableTip,
    new TrainingCondition { trainable = obedience, has = false }.GetKindWarning(beetle) == ASMKeys.TrainingNotApplicableTip), "True/True/True/True");
Check("the condition's notice is the skill rule's, word for word, on every kind and skill of the table",
    kinds.All(kind => skills.All(skill => new TrainingCondition { trainable = skill }.GetKindWarning(kind) == new TrainingPriorityRule { trainable = skill }.GetKindWarning(kind))), true);

// The general condition carries the notice on every one of the four levels, like the level rule.
string ConditionLevels(ThingDef kind) => string.Join("", new[] { TrainingGeneralType.None, TrainingGeneralType.Partial, TrainingGeneralType.PartialOrFull, TrainingGeneralType.Full }
    .Select(type => new TrainingGeneralCondition { type = type }.GetKindWarning(kind) is null ? "-" : "!"));
Check("a kind that can't be trained in any skill carries the notice on every level, a kind with a skill — on none",
    string.Join(" ", kinds.Select(kind => $"{kind.defName}:{ConditionLevels(kind)}")),
    "Dog:---- Cat:---- Terrier:---- Warg:---- Bird:---- Finch:---- Rat:---- Drake:---- Hound:---- Beetle:!!!! Rock:!!!!");
Check("the notice is the level's own text", new TrainingGeneralCondition().GetKindWarning(beetle), ASMKeys.TrainingSetNotApplicableTip);

// The level is told by the condition itself — by the matches, not by the notice (the lesson of the first round): since
// the owner's answer of 20.12.2026 in #193 «fully trained» of the condition asks the game about the animal itself, as
// the rule of the priority lists does, and matches every animal of a kind the game can't train; before it the level
// counted the skills the kind's trainability names and matched none of them.
var conditionMatches = typeof(TrainingGeneralCondition).GetMethod("Matches")!;
TrainingGeneralCondition Condition(string name) => new() { type = Enum.Parse<TrainingGeneralType>(name) };
string FourOf(Pawn? pawn) => string.Join("", levelNames.Select(name => (bool)conditionMatches.Invoke(Condition(name), [pawn])! ? "T" : "F"));
var conditionFullHolds = Condition("Full").Matches(Animal(beetle));
Check("«fully trained» of the condition asks the game about the animal, as the rule does: it matches every animal of a kind the game can't train",
    YesNo(Condition("None").Matches(Animal(beetle)), conditionFullHolds), "True/True");
Check("the condition's levels match the same animals as the rule's, level for level: every skill learned, one missing, the lowest wits, too small, forbidden, above the wits, by a tag, against the wits, the special skill, a kind the game can't train",
    string.Join(" ", new[]
    {
        Animal(dog, tameness, obedience, release, rescue, haul), Animal(dog, tameness, obedience, release, rescue), Animal(cat, tameness),
        Animal(terrier, tameness, obedience, release, haul), Animal(drake, obedience, release, rescue, haul), Animal(warg, tameness, obedience, release),
        Animal(bird), Animal(bird, tameness), Animal(bird, tameness, haul), Animal(hound, tameness, obedience, release, rescue, haul),
        Animal(hound, tameness, obedience, release, rescue, haul, attackTarget), Animal(beetle)
    }.Select(pawn => FourOf(pawn) + (FourOf(pawn) == Four(pawn) ? "" : $"≠{Four(pawn)}"))),
    "FFTT FTTF FFTT FFTT FFTT FFTT TFFF FFTT FFTT FTTF FFTT TFFT");
Check("without an animal, or without a tracker, the condition answers as the rule does: «not trained» holds, «fully trained» does not",
    FourOf(null) + " " + FourOf(new Pawn()) + " " + Four(null!) + " " + Four(new Pawn()), "TFFF TFFF TFFF TFFF");
Check("the notice of each level of a kind the game can't train says what the level holds for its animal: that the rule holds for every one — on «not trained», and on «fully trained» where it matches; the kind's own text elsewhere",
    string.Join(" ", levelNames.Select(name => $"{name}:{Condition(name).GetKindWarning(beetle)}")),
    conditionFullHolds
        ? $"None:ASM.TrainingSetCoversAllTip Partial:{ASMKeys.TrainingSetNotApplicableTip} PartialOrFull:{ASMKeys.TrainingSetNotApplicableTip} Full:ASM.TrainingSetCoversAllTip"
        : $"None:ASM.TrainingSetCoversAllTip Partial:{ASMKeys.TrainingSetNotApplicableTip} PartialOrFull:{ASMKeys.TrainingSetNotApplicableTip} Full:{ASMKeys.TrainingSetNotApplicableTip}");
Check("no kind — no notice", new TrainingGeneralCondition().GetKindWarning(null!), null);

Console.WriteLine("the notice passed on");
BasePriorityRule Trained(TrainableDef skill, bool has = true) => new TrainingPriorityRule { has = has, trainable = skill };
var rescueRule = Trained(rescue);
Check("a special rule passes on the notice of its condition, with the game's reason", YesNo(new ConditionCullRule { condition = Cond(rescueRule) }.GetKindWarning(terrier) == $"{tip}: {terrierReason}",
    new ConditionCullRule { condition = Cond(rescueRule) }.GetKindWarning(dog) == ASMKeys.TrainingNotApplicableTip), "True/False");

Console.WriteLine("why the notice");
// The game's own «learned» refuses a skill the kind has too few wits for: the skill is never learned, whatever happened.
var catPawn = Animal(cat, obedience);
Check("for a kind not smart enough «trained» never matches and «not trained» always does",
    YesNo(Trained(obedience).Matches(catPawn), Trained(obedience, false).Matches(catPawn)), "False/True");

Console.WriteLine("the training submenu");
var openSubmenu = typeof(TrainingRuleOptionsSource).GetMethod("OpenTrainingSubmenu", BindingFlags.NonPublic | BindingFlags.Static)!;

// The options of the submenu for the kind, with the rule each one adds: the options are clicked in their order.
(List<FloatMenuOption> Options, List<TrainingPriorityRule> Added) Submenu(ThingDef kind)
{
    var added = new List<BasePriorityRule>();
    Find.WindowStack.Windows.Clear();
    openSubmenu.Invoke(null, [kind, (Action<BasePriorityRule>)(rule => added.Add(rule))]);
    var options = ((FloatMenu)Find.WindowStack.Windows.Single()).Options;

    foreach (var option in options)
    {
        option.action();
    }

    return (options, [.. added.Cast<TrainingPriorityRule>()]);
}

// The options in the order the player sees them: by the skill's label, a gray one in parentheses.
string Sequence(ThingDef kind)
{
    var (options, added) = Submenu(kind);

    return string.Join(" ", options.Select((option, i) => option is GrayFloatMenuOption ? $"({added[i].trainable!.label})" : added[i].trainable!.label));
}

Check("an advanced animal: five white skills, then two gray", Sequence(dog), "attack guard haul rescue tameness (attack target) (trick)");
Check("a kind that is only tame: one white skill", Sequence(cat), "tameness (attack) (attack target) (guard) (haul) (rescue) (trick)");
Check("a small advanced animal: rescue is gray", Sequence(terrier), "attack guard haul tameness (attack target) (rescue) (trick)");
Check("a kind forbidden two skills: both gray", Sequence(warg), "attack guard tameness (attack target) (haul) (rescue) (trick)");
Check("a kind allowed a skill by its tag: the skill is white", Sequence(bird), "haul tameness (attack) (attack target) (guard) (rescue) (trick)");
Check("a kind that lists the special skill: it is white", Sequence(hound), "attack attack target guard haul rescue tameness (trick)");
Check("a kind without a trainability: everything gray", Sequence(beetle), "(attack) (attack target) (guard) (haul) (rescue) (tameness) (trick)");
Pawn_TrainingTracker.Asks.Clear();
Submenu(dog);
Check("the submenu asks the game once per option, for the skill and the kind, without a pawn",
    YesNo(Pawn_TrainingTracker.Asks.Count == skills.Length, Pawn_TrainingTracker.Asks.All(ask => ask.Kind == dog && ask.Trainable != null && !ask.WithPawn)), "True/True");

var (terrierOptions, terrierAdded) = Submenu(terrier);
Check("a gray option is not a refusal: every option adds its rule, «trained», with its skill",
    YesNo(terrierOptions.Count == terrierAdded.Count, terrierAdded.All(rule => rule.has && rule.trainable != null)), "True/True");
Check("on a small advanced animal the gray options are exactly the rows that carry the notice",
    terrierOptions.Select((option, i) => (option is GrayFloatMenuOption) == (terrierAdded[i].GetKindWarning(terrier) is not null)).All(same => same), true);
Check("and so on every other kind of the table",
    kinds.All(kind =>
    {
        var (options, added) = Submenu(kind);

        return options.Select((option, i) => (option is GrayFloatMenuOption) == (added[i].GetKindWarning(kind) is not null)).All(same => same);
    }), true);

var menu = new List<FloatMenuOption>();
var byMenu = new List<BasePriorityRule>();
new TrainingRuleOptionsSource().AddRuleOptions(menu, RuleBucket.AdultMale, dog, byMenu.Add);
Check("the add-rule menu offers the training submenu and the training-level rule", string.Join(", ", menu.Select(option => option.Label)), "ASM.CondAddTraining, ASM.CondTrainingLevel");
menu[1].action();
Check("the training-level rule is added untrained", $"{byMenu.Single() is TrainingGeneralPriorityRule { type: TrainingGeneralType.None }}", "True");
Find.WindowStack.Windows.Clear();
menu[0].action();
Check("the first option opens the submenu for the kind", Find.WindowStack.Windows.OfType<FloatMenu>().Single().Options.Count, skills.Length);

Console.WriteLine("the training submenu of the special lists — the spec rule «Подменю умений особых списков»");
var openConditionSubmenu = typeof(TrainingConditionOptionsSource).GetMethod("OpenTrainingSubmenu", BindingFlags.NonPublic | BindingFlags.Static)!;

// The options of the submenu for the kind, with the condition each one adds: the options are clicked in their order.
(List<FloatMenuOption> Options, List<TrainingCondition> Added) ConditionSubmenu(ThingDef kind)
{
    var added = new List<SpecialListCondition>();
    Find.WindowStack.Windows.Clear();
    openConditionSubmenu.Invoke(null, [kind, (Action<SpecialListCondition>)(condition => added.Add(condition))]);
    var options = ((FloatMenu)Find.WindowStack.Windows.Single()).Options;

    foreach (var option in options)
    {
        option.action();
    }

    return (options, [.. added.Cast<TrainingCondition>()]);
}

// The options in the order the player sees them: by the skill's label, a gray one in parentheses.
string ConditionSequence(ThingDef kind)
{
    var (options, added) = ConditionSubmenu(kind);

    return string.Join(" ", options.Select((option, i) => option is GrayFloatMenuOption ? $"({added[i].trainable!.label})" : added[i].trainable!.label));
}

Check("an advanced animal: five white skills, then two gray", ConditionSequence(dog), "attack guard haul rescue tameness (attack target) (trick)");
Check("a kind without a trainability: everything gray", ConditionSequence(beetle), "(attack) (attack target) (guard) (haul) (rescue) (tameness) (trick)");
Check("the submenu offers the same options in the same order as the rule's", kinds.All(kind => Sequence(kind) == ConditionSequence(kind)), true);
Pawn_TrainingTracker.Asks.Clear();
ConditionSubmenu(dog);
Check("the condition submenu asks the game once per option, for the skill and the kind, without a pawn",
    YesNo(Pawn_TrainingTracker.Asks.Count == skills.Length, Pawn_TrainingTracker.Asks.All(ask => ask.Kind == dog && ask.Trainable != null && !ask.WithPawn)), "True/True");

var (terrierConditionOptions, terrierConditions) = ConditionSubmenu(terrier);
Check("a gray option is not a refusal: every option adds its condition, «learned», with its skill",
    YesNo(terrierConditionOptions.Count == terrierConditions.Count, terrierConditions.All(condition => condition.has && condition.trainable != null)), "True/True");
Check("on a small advanced animal the gray options are exactly the rows that carry the notice",
    terrierConditionOptions.Select((option, i) => (option is GrayFloatMenuOption) == (terrierConditions[i].GetKindWarning(terrier) is not null)).All(same => same), true);
Check("and so on every other kind of the table",
    kinds.All(kind =>
    {
        var (options, added) = ConditionSubmenu(kind);

        return options.Select((option, i) => (option is GrayFloatMenuOption) == (added[i].GetKindWarning(kind) is not null)).All(same => same);
    }), true);

var conditionMenu = new List<FloatMenuOption>();
var byConditionMenu = new List<SpecialListCondition>();
new TrainingConditionOptionsSource().AddConditionOptions(conditionMenu, dog, byConditionMenu.Add);
Check("the add-condition menu offers the training submenu and the training-level condition", string.Join(", ", conditionMenu.Select(option => option.Label)), "ASM.CondAddTraining, ASM.CondTrainingLevel");
conditionMenu[1].action();
Check("the training-level condition is added «not trained»", $"{byConditionMenu.Single() is TrainingGeneralCondition { type: TrainingGeneralType.None }}", "True");
Find.WindowStack.Windows.Clear();
conditionMenu[0].action();
Check("the first option opens the condition submenu for the kind", Find.WindowStack.Windows.OfType<FloatMenu>().Single().Options.Count, skills.Length);

// The setting of the impossible items (Specs/impossible-items.md, ASM-0037): from the commit that brings it; where the
// tree has no such setting, the checks of the block are left out.
var showImpossibleItems = typeof(ASMSettings).GetField("showImpossibleItems");
var visibleRowsMethod = typeof(Dialog_TraitTable).GetMethod("GetVisibleRows", BindingFlags.NonPublic | BindingFlags.Instance);

if (showImpossibleItems is not null && visibleRowsMethod is not null)
{
    Console.WriteLine("the setting of the impossible items — the spec rules of impossible-items.md");
    var modSettings = ASMMod.Settings;

    // The mod's settings with the box ticked or unticked; without an argument — new ones, the box as by default.
    void Setting(bool? shown = null)
    {
        var settings = new ASMSettings();

        if (shown is not null)
        {
            showImpossibleItems.SetValue(settings, shown);
        }

        ASMMod.Settings = settings;
    }

    Console.WriteLine("the mod's setting in the file of the mod's settings");
    var file = new ASMSettings();
    Check("on by default", showImpossibleItems.GetValue(file), true);
    var savedFile = Scribe_Values.Save(file.ExposeData);
    Check("a value by default is not written to the file", savedFile.ContainsKey("showImpossibleItems"), false);
    Setting(false);
    savedFile = Scribe_Values.Save(ASMMod.Settings.ExposeData);
    Check("turned off, it is written under its name", savedFile.TryGetValue("showImpossibleItems", out var written) && written is false, true);
    var loadedFile = new ASMSettings();
    Scribe_Values.Load(savedFile, loadedFile.ExposeData);
    Check("and read back after a restart of the game", showImpossibleItems.GetValue(loadedFile), false);
    var oldFile = new ASMSettings();
    Scribe_Values.Load(new Dictionary<string, object?> { ["enableLogging"] = true, ["hideVanillaSlaughterButton"] = false, ["confirmGlobalChange"] = true }, oldFile.ExposeData);
    Check("a file from before the setting is read without an error, the showing is on", showImpossibleItems.GetValue(oldFile), true);

    Console.WriteLine("the skills submenus without the impossible skills");
    Setting(true);

    // What each submenu shows with the box ticked: a gray option in parentheses, as in the sections above.
    var tickedSequences = kinds.ToDictionary(kind => kind.defName, Sequence);
    Setting(false);

    // The ticked submenu without its gray options — a gray option stands in parentheses, whatever is inside — the
    // white ones keep their places.
    string Ungrayed(string sequence) => string.Join(" ", Regex.Replace(sequence, @"\([^)]*\)", "").Split(' ', StringSplitOptions.RemoveEmptyEntries));

    Check("an advanced animal: the five white skills, no gray one", Sequence(dog), "attack guard haul rescue tameness");
    Check("a kind that is only tame: tameness alone", Sequence(cat), "tameness");
    Check("a kind without a trainability: no option at all", Sequence(beetle), "");
    // The ticked submenu of every kind without its gray options: the white ones keep their places; a kind that does
    // not match is named with all three of its lines.
    var notKept = kinds.Where(kind => Sequence(kind) != Ungrayed(tickedSequences[kind.defName]) || ConditionSequence(kind) != Ungrayed(tickedSequences[kind.defName]))
        .Select(kind => $"{kind.defName}: {Sequence(kind)} | {ConditionSequence(kind)} against {Ungrayed(tickedSequences[kind.defName])}").ToList();
    Check("every kind: what is left is the ticked submenu without its gray options — the white ones keep their places, in the submenu of the rules and in the one of the conditions",
        string.Join("; ", notKept), "");
    Check("every kind: no gray option is left in either submenu",
        kinds.All(kind => Submenu(kind).Options.Concat(ConditionSubmenu(kind).Options).All(option => option is not GrayFloatMenuOption)), true);
    Check("every kind: the options are exactly the skills whose rule row carries no notice",
        kinds.All(kind => Submenu(kind).Added.Count == skills.Count(skill => Trained(skill).GetKindWarning(kind) is null)
            && ConditionSubmenu(kind).Added.Count == skills.Count(skill => Trained(skill).GetKindWarning(kind) is null)), true);
    Check("…and each one still adds its rule and its condition, «trained» and «learned»",
        kinds.All(kind => Submenu(kind).Added.All(rule => rule.has) && ConditionSubmenu(kind).Added.All(condition => condition.has)), true);

    // The items the training sources put into the add menu of the kind: their labels in their order.
    string MenuLabels(ThingDef kind, bool conditions)
    {
        var menu = new List<FloatMenuOption>();

        if (conditions)
        {
            new TrainingConditionOptionsSource().AddConditionOptions(menu, kind, _ => { });
        }
        else
        {
            new TrainingRuleOptionsSource().AddRuleOptions(menu, RuleBucket.AdultMale, kind, _ => { });
        }

        return string.Join(", ", menu.Select(option => option.Label));
    }

    const string bothItems = "ASM.CondAddTraining, ASM.CondTrainingLevel";
    const string levelItem = "ASM.CondTrainingLevel";
    Check("a kind the game trains in a skill keeps both items — in the menu of the rules and in the menu of the conditions",
        MenuLabels(dog, false) + " | " + MenuLabels(cat, true), $"{bothItems} | {bothItems}");
    Check("a kind without a trainability: «Training level» alone, in both menus", MenuLabels(beetle, false) + " | " + MenuLabels(beetle, true), $"{levelItem} | {levelItem}");
    Check("a def that is not a pawn's: the same", MenuLabels(rock, false) + " | " + MenuLabels(rock, true), $"{levelItem} | {levelItem}");
    Setting(true);
    Check("with the box ticked both items are back for every kind", kinds.All(kind => MenuLabels(kind, false) == bothItems && MenuLabels(kind, true) == bothItems), true);
    ASMMod.Settings = null!;
    Check("without the mod's settings — outside the game — the impossible skills are shown too",
        Sequence(beetle) + " | " + MenuLabels(beetle, false), "(attack) (attack target) (guard) (haul) (rescue) (tameness) (trick) | " + bothItems);

    Console.WriteLine("the notices stay in the rows of the rules");
    Setting(false);
    Check("a skill rule carries its notice exactly where the kind can't be trained in the skill, «trained» and «not trained» alike",
        kinds.All(kind => skills.All(skill => (Trained(skill).GetKindWarning(kind) is null) == Applies(skill, kind)
            && (Trained(skill, false).GetKindWarning(kind) is null) == Applies(skill, kind))), true);
    Check("…the condition of the special lists too",
        kinds.All(kind => skills.All(skill => (new TrainingCondition { trainable = skill }.GetKindWarning(kind) is null) == Applies(skill, kind))), true);
    Check("…with the game's reason", Trained(obedience).GetKindWarning(cat), $"{tip}: {catReason}");
    Check("…and the level rule's — for a kind the game can't train", Level("PartialOrFull").GetKindWarning(beetle), ASMKeys.TrainingSetNotApplicableTip);
    Check("the rules match the same animals: the levels of a tamed cat", Four(Animal(cat, tameness)), "FFTT");

    Console.WriteLine("the trait table");
    // ATS on: herdLeader is a trait of muffalos alone; plain and none are not limited; noTraits is a kind ATS excludes
    // from every trait.
    LoadedModManager.Mods.Add(new ModContentPack { PackageId = "luved.animaltraits" });
    AnimalTraitsModInitializer.Settings = new AnimalTraitsSettings { animalExclusions = [new AnimalExclusion("NoTraits")] };
    var herdLeader = new HediffDef { defName = "AnimalTrait_Leader", label = "leader", modExtensions = [new TraitExtension { occurOnlyInAnimals = ["Muffalo"] }] };
    var plain = new HediffDef { defName = "AnimalTrait_Plain", label = "plain", modExtensions = [new TraitExtension()] };
    var none = new HediffDef { defName = "AnimalTrait_None", label = "none" };
    var muffalo = Kind("Muffalo", TrainabilityDefOf.Intermediate);
    var cow = Kind("Cow", TrainabilityDefOf.Advanced);
    var noTraits = Kind("NoTraits", TrainabilityDefOf.Intermediate);
    DefDatabase<HediffDef>.AllDefsListForReading.AddRange([herdLeader, plain, none]);

    // The table cannot be built outside the game — a row reads the trait's stages, of which the stand-in has no
    // type — so the picker and its rows are made without their constructors, the way mapwindow-check makes the
    // window; a row's applicability is asked of ATS for it, as its constructor does.
    var tableType = typeof(Dialog_TraitTable);
    var rowType = typeof(TraitTableRow);

    TraitTableRow TableRow(HediffDef def, ThingDef kind)
    {
        var row = (TraitTableRow)RuntimeHelpers.GetUninitializedObject(rowType);
        rowType.GetField("<Def>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(row, def);
        rowType.GetField("<Applicable>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(row, AtsApi.IsTraitApplicableToKind(def, kind));

        return row;
    }

    // The rows the table shows for the kind, by the trait's def name in a fixed order: the table's own order is that
    // of its columns.
    string TableRows(ThingDef kind, string filter = "")
    {
        var picker = RuntimeHelpers.GetUninitializedObject(typeof(Dialog_TraitPicker));
        tableType.GetField("rows", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(picker, AtsApi.KnownTraitDefs.Select(def => TableRow(def, kind)).ToList());
        tableType.GetField("layout", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(picker, new TraitTableColumnLayout([TraitTableColumn.Name()]));

        return string.Join(" ", ((List<TraitTableRow>)visibleRowsMethod.Invoke(picker, [filter])!).Select(row => row.Def.defName).Order(StringComparer.Ordinal));
    }

    const string everyTrait = "AnimalTrait_Leader AnimalTrait_None AnimalTrait_Plain";
    Setting(true);
    Check("with the box ticked the table holds every trait — for a kind with a trait of its own and for a kind without one",
        TableRows(muffalo) + " | " + TableRows(noTraits), $"{everyTrait} | {everyTrait}");
    ASMMod.Settings = null!;
    Check("without the mod's settings too", TableRows(noTraits), everyTrait);
    Setting(false);
    Check("unticked: a kind keeps the traits ATS gives it", TableRows(muffalo), everyTrait);
    Check("unticked: a kind loses the trait of other kinds", TableRows(cow), "AnimalTrait_None AnimalTrait_Plain");
    Check("unticked: a kind ATS excludes from every trait — an empty table", TableRows(noTraits), "");
    Check("the search does not find a hidden trait", TableRows(cow, "leader"), "");
    Check("…and finds a shown one", TableRows(cow, "plain"), "AnimalTrait_Plain");

    // The trait items of both menus with the box unticked, for the kind without a trait. The general item is named by
    // its general name — ASM.CondGeneralAnyTrait (ASM-0027; the release named it by its «there is» variant,
    // ASM.CondTraitHas).
    var traitRuleMenu = new List<FloatMenuOption>();
    new TraitRuleOptionsSource().AddRuleOptions(traitRuleMenu, RuleBucket.AdultMale, noTraits, _ => { });
    var traitConditionMenu = new List<FloatMenuOption>();
    new TraitConditionOptionsSource().AddConditionOptions(traitConditionMenu, noTraits, _ => { });
    Check("the trait items of both menus stay with the box unticked — for a kind without a trait too",
        string.Join(", ", traitRuleMenu.Select(option => option.Label)) + " | " + string.Join(", ", traitConditionMenu.Select(option => option.Label)),
        "ASM.CondAddTrait, ASM.CondGeneralAnyTrait | ASM.CondAddTrait, ASM.CondGeneralAnyTrait");

    ASMMod.Settings = modSettings;
}

CheckNoErrors("without an error in the log");
Console.WriteLine($"{checks} checks, {failures} failures");
return failures;
