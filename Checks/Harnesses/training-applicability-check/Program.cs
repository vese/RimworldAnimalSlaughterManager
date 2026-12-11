// The training applicability marks of the rule rows, run on the real mod and integration assemblies outside the game:
// what the mod asks the game about a kind and a skill, the notices of the skill rules and of the training-level rule,
// the notice a special rule and a composite condition pass on, and what the training submenu offers — its gray options
// being exactly the rows that would be marked. Not here: the drawing of a row.
// The game's assembly is a stand-in (asm-stub) holding a copy of the game's own training rule; the integration's is a
// stand-in too.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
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
var applicability = mod.GetType("ASM.TrainingApplicability", true)!;
var appliesMethod = applicability.GetMethod("IsApplicableToKind", BindingFlags.Public | BindingFlags.Static)!;
var trainableMethod = applicability.GetMethod("IsTrainableKind", BindingFlags.Public | BindingFlags.Static)!;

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
Check("the notice is the skill's own text, apart from a trait's", YesNo(
    new TrainingPriorityRule { trainable = obedience }.GetKindWarning(cat) == ASMKeys.TrainingNotApplicableTip,
    new TrainingPriorityRule { trainable = obedience }.GetKindWarning(cat) == ASMKeys.TraitNotApplicableTip), "True/False");
Check("a rule of another kind keeps no notice", new DiseasePriorityRule().GetKindWarning(beetle), null);

Console.WriteLine("the notice of the training-level rule");
// For each kind: one sign for each of the four levels.
string Levels(ThingDef kind) => string.Join("", new[] { TrainingGeneralType.None, TrainingGeneralType.Partial, TrainingGeneralType.PartialOrFull, TrainingGeneralType.Full }
    .Select(type => new TrainingGeneralPriorityRule { type = type }.GetKindWarning(kind) is null ? "-" : "!"));
Check("all levels but «fully trained» carry a notice exactly for the kinds that can't be trained at all",
    string.Join(" ", kinds.Select(kind => $"{kind.defName}:{Levels(kind)}")),
    "Dog:---- Cat:---- Terrier:---- Warg:---- Bird:---- Finch:---- Rat:---- Drake:---- Hound:---- Beetle:!!!- Rock:!!!-");
Check("the notice is the level's own text", new TrainingGeneralPriorityRule().GetKindWarning(beetle), ASMKeys.TrainingSetNotApplicableTip);
Check("no kind — no notice", new TrainingGeneralPriorityRule().GetKindWarning(null!), null);

Console.WriteLine("the levels of an animal — the spec rule «Уровень обучения животного»");
TrainingGeneralPriorityRule Level(TrainingGeneralType type) => new() { type = type };
// The four levels of one animal, the order of the notice above: untrained, trained partly, trained, fully trained.
// «Trained partly» and «fully trained» exclude each other; an animal fully trained is «trained», not «trained partly».
string Four(Pawn pawn) => string.Join("", new[] { TrainingGeneralType.None, TrainingGeneralType.Partial, TrainingGeneralType.PartialOrFull, TrainingGeneralType.Full }
    .Select(type => Level(type).Matches(pawn) ? "T" : "F"));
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
Check("without an animal, or without a tracker: «fully trained» matches nothing", YesNo(Level(TrainingGeneralType.Full).Matches(null), Level(TrainingGeneralType.Full).Matches(new Pawn())), "False/False");
Pawn_TrainingTracker.Asks.Clear();
Four(Animal(warg, tameness, obedience, release));
Check("the levels ask the game about the kind, not about the animal", Pawn_TrainingTracker.Asks.All(ask => !ask.WithPawn), true);

Console.WriteLine("the notice passed on");
CompositePriorityRule Group(params BasePriorityRule[] conditions) => new() { conditions = [.. conditions] };
BasePriorityRule Trained(TrainableDef skill, bool has = true) => new TrainingPriorityRule { has = has, trainable = skill };
var rescueRule = Trained(rescue);
Check("a special rule passes on the notice of its condition", YesNo(new ConditionCullRule { condition = rescueRule }.GetKindWarning(terrier) == ASMKeys.TrainingNotApplicableTip,
    new ConditionCullRule { condition = rescueRule }.GetKindWarning(dog) == ASMKeys.TrainingNotApplicableTip), "True/False");
var nuzzle = new TraitPriorityRule { trait = new HediffDef { defName = "AnimalTrait_Nuzzle", label = "nuzzle" } };
Check("a composite condition passes on the notice of the one condition that has it", YesNo(
    Group(nuzzle, Trained(tameness), rescueRule).GetKindWarning(terrier) == ASMKeys.TrainingNotApplicableTip,
    Group(nuzzle, Trained(tameness), rescueRule).GetKindWarning(dog) == ASMKeys.TrainingNotApplicableTip,
    Group(Group(nuzzle, Group(Trained(attackTarget)))).GetKindWarning(dog) == ASMKeys.TrainingNotApplicableTip), "True/False/True");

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
new TrainingRuleOptionsSource().AddRuleOptions(menu, true, true, dog, byMenu.Add);
Check("the add-rule menu offers the training submenu and the training-level rule", string.Join(", ", menu.Select(option => option.Label)), "ASM.CondAddTraining, ASM.CondTrainingLevel");
menu[1].action();
Check("the training-level rule is added untrained", $"{byMenu.Single() is TrainingGeneralPriorityRule { type: TrainingGeneralType.None }}", "True");
Find.WindowStack.Windows.Clear();
menu[0].action();
Check("the first option opens the submenu for the kind", Find.WindowStack.Windows.OfType<FloatMenu>().Single().Options.Count, skills.Length);

CheckNoErrors("without an error in the log");
Console.WriteLine($"{checks} checks, {failures} failures");
return failures;
