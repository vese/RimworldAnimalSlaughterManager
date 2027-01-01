// The kind's notices — GetKindWarning of the rules of the priority lists and of the conditions of the special lists —
// on the real mod and integration assemblies outside the game (ASM-0078). One yellow icon stands for two different
// cases: a rule the animals of the kind can never meet («with» a trait or a set the kind is never given; a training
// level between «not trained» and «fully trained» of a kind the game can't train) and a rule every animal of the kind
// meets («without» such a trait or set; «not trained» and — of the rule — «fully trained» of a kind the game can't
// train). The texts differ, and the trait picker's table keeps its own text. The game's and ATS's assemblies are
// stand-ins; a text is compared as the stand-in's translation gives it — the key itself.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Reflection;
using System.Text;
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

string YesNo(params bool[] values) => string.Join("/", values.Select(value => value ? "True" : "False"));

// The keys are written as they are, not taken from ASMKeys: the checks are run on the build before the change too.
const string SetCoversAll = "ASM.TraitSetCoversAllTip";
const string TraitCoversAll = "ASM.TraitCoversAllTip";
const string LevelsCoversAll = "ASM.TrainingSetCoversAllTip";

LoadedModManager.Mods.Add(new ModContentPack { PackageId = "luved.animaltraits" });
// NoTraits is a kind ATS excludes from every trait.
AnimalTraitsModInitializer.Settings = new AnimalTraitsSettings { animalExclusions = [new AnimalExclusion("NoTraits")] };
// leader is a good inheritable trait of muffalos alone; plain is a good one without a limit, not inheritable; nasty
// and calm are bad ones without a limit, the first inheritable.
var leader = new HediffDef { defName = "AnimalTrait_Leader", label = "leader", isBad = false, modExtensions = [new TraitExtension { occurOnlyInAnimals = ["Muffalo"] }] };
var plain = new HediffDef { defName = "AnimalTrait_Plain", label = "plain", isBad = false, modExtensions = [new TraitExtension()] };
var nasty = new HediffDef { defName = "AnimalTrait_Nasty", label = "nasty", isBad = true, modExtensions = [new TraitExtension()] };
var calm = new HediffDef { defName = "AnimalTrait_Calm", label = "calm", isBad = true, modExtensions = [new TraitExtension()] };
DefDatabase<HediffDef>.AllDefsListForReading.AddRange([leader, plain, nasty, calm]);
AnimalTraitsGameComponent.InheritanceChances["AnimalTrait_Leader"] = 50;
AnimalTraitsGameComponent.InheritanceChances["AnimalTrait_Nasty"] = 50;

ThingDef GetKind(string name, TrainabilityDef? trainability) => new()
{
    defName = name,
    label = name.ToLowerInvariant(),
    race = new RaceProperties { trainability = trainability, baseBodySize = 1f }
};

var muffalo = GetKind("Muffalo", TrainabilityDefOf.Intermediate);
var cow = GetKind("Cow", TrainabilityDefOf.Advanced);
var noTraits = GetKind("NoTraits", TrainabilityDefOf.Intermediate);
var rock = new ThingDef { defName = "Rock", label = "rock" };

TraitType[] polarities = [TraitType.Both, TraitType.Positive, TraitType.Negative];
TraitInheritability[] inheritabilities = [TraitInheritability.Both, TraitInheritability.Inheritable, TraitInheritability.NonInheritable];

// The nine sets of a kind in a fixed order — any/positive/negative trait × any/inheritable/non-inheritable —, two
// letters for each: «with» and «without»; `-` no icon, `N` the kind is never given such a trait, `A` the rule holds
// for every animal of the kind.
string GetSetLine(ThingDef kind, Func<TraitType, TraitInheritability, bool, string?> notice)
{
    var line = new StringBuilder();

    foreach (var type in polarities)
    {
        foreach (var inheritability in inheritabilities)
        {
            if (line.Length > 0)
            {
                line.Append(' ');
            }

            foreach (var has in new[] { true, false })
            {
                var text = notice(type, inheritability, has);
                line.Append(text == null ? '-' : text == ATSKeys.TraitSetNotApplicableTip ? 'N' : text == SetCoversAll ? 'A' : '?');
            }
        }
    }

    return line.ToString();
}

string GetRuleSetLine(ThingDef kind) => GetSetLine(kind, (type, inheritability, has) => new TraitGeneralPriorityRule { type = type, inheritability = inheritability, has = has }.GetKindWarning(kind));
string GetConditionSetLine(ThingDef kind) => GetSetLine(kind, (type, inheritability, has) => new TraitGeneralCondition { type = type, inheritability = inheritability, has = has }.GetKindWarning(kind));

Console.WriteLine("the set of traits: the rule of the priority lists");
Check("a kind with every set filled — muffalo has the inheritable good trait too: no icon anywhere", GetRuleSetLine(muffalo), "-- -- -- -- -- -- -- -- --");
// Cow: the only inheritable good trait is the muffalos' — the issue's case (a positive non-inheritable set of an animal outside the kinds ATS locks its traits to).
Check("a kind without the inheritable good traits: that set alone is empty — «with» the kind's notice, «without» the rule holds for every animal",
    GetRuleSetLine(cow), "-- -- -- -- NA -- -- -- --");
Check("a kind ATS excludes from every trait: all nine sets are empty, «with» N and «without» A", GetRuleSetLine(noTraits), "NA NA NA NA NA NA NA NA NA");
Check("no kind — no icon", GetRuleSetLine(null!), "-- -- -- -- -- -- -- -- --");

Console.WriteLine("the set of traits: the condition of the special lists");
Check("a kind with every set filled: no icon anywhere", GetConditionSetLine(muffalo), "-- -- -- -- -- -- -- -- --");
Check("a kind without the inheritable good traits: that set alone is empty — «with» the kind's notice, «without» the rule holds for every animal",
    GetConditionSetLine(cow), "-- -- -- -- NA -- -- -- --");
Check("a kind ATS excludes from every trait: all nine sets are empty, «with» N and «without» A", GetConditionSetLine(noTraits), "NA NA NA NA NA NA NA NA NA");
Check("no kind — no icon", GetConditionSetLine(null!), "-- -- -- -- -- -- -- -- --");

Console.WriteLine("one trait: the rule of the priority lists and the condition of the special lists");
Check("«with» a trait the kind is never given: the trait's notice", new TraitPriorityRule { trait = leader }.GetKindWarning(cow), ATSKeys.TraitNotApplicableTip);
Check("«without» it: the rule holds for every animal of the kind", new TraitPriorityRule { trait = leader, has = false }.GetKindWarning(cow), TraitCoversAll);
Check("a kind ATS gives the trait to: no icon, «with» and «without»",
    YesNo(new TraitPriorityRule { trait = leader }.GetKindWarning(muffalo) == null, new TraitPriorityRule { trait = leader, has = false }.GetKindWarning(muffalo) == null), "True/True");
Check("a trait without a limit: no icon for any kind, «with» and «without»",
    YesNo(new TraitPriorityRule { trait = plain }.GetKindWarning(cow) == null, new TraitPriorityRule { trait = plain, has = false }.GetKindWarning(cow) == null,
        new TraitPriorityRule { trait = plain }.GetKindWarning(noTraits) == ATSKeys.TraitNotApplicableTip,
        new TraitPriorityRule { trait = plain, has = false }.GetKindWarning(noTraits) == TraitCoversAll),
    "True/True/True/True");
Check("a lost trait and no kind: no icon, «with» and «without»",
    YesNo(new TraitPriorityRule().GetKindWarning(cow) == null, new TraitPriorityRule { has = false }.GetKindWarning(cow) == null,
        new TraitPriorityRule { trait = leader }.GetKindWarning(null!) == null, new TraitPriorityRule { trait = leader, has = false }.GetKindWarning(null!) == null),
    "True/True/True/True");
Check("the condition «with» the trait: the trait's notice", new TraitCondition { trait = leader }.GetKindWarning(cow), ATSKeys.TraitNotApplicableTip);
Check("the condition «without» it: the rule holds for every animal of the kind", new TraitCondition { trait = leader, has = false }.GetKindWarning(cow), TraitCoversAll);
Check("a kind ATS gives the trait to: no icon, either variant",
    YesNo(new TraitCondition { trait = leader }.GetKindWarning(muffalo) == null, new TraitCondition { trait = leader, has = false }.GetKindWarning(muffalo) == null), "True/True");
Check("the special rule passes on the notice of its condition, either variant",
    YesNo(new ConditionCullRule { condition = new TraitCondition { trait = leader } }.GetKindWarning(cow) == ATSKeys.TraitNotApplicableTip,
        new ConditionCullRule { condition = new TraitCondition { trait = leader, has = false } }.GetKindWarning(cow) == TraitCoversAll), "True/True");

Console.WriteLine("the table of the trait picker keeps its own text");
Check("the table's notice is the trait's", TraitDisplay.NotApplicableTip, ATSKeys.TraitNotApplicableTip);
// The property is the change's own: on the build before it there is none, and the check is red.
var coversAllTip = typeof(TraitDisplay).GetProperty("CoversAllTip", BindingFlags.Public | BindingFlags.Static);
Check("the rule's «holds for every animal» notice is the change's own text", coversAllTip?.GetValue(null), TraitCoversAll);
Check("…not the table's", YesNo(TraitDisplay.NotApplicableTip != coversAllTip?.GetValue(null) as string), "True");

Console.WriteLine("the levels of training: the rule of the priority lists");
TrainableDef GetSkill(string name, TrainabilityDef? required) => new() { defName = name, label = name, requiredTrainability = required, defaultTrainable = true };
var tameness = GetSkill("Tameness", TrainabilityDefOf.None);
var obedience = GetSkill("Obedience", TrainabilityDefOf.Intermediate);
TrainableUtility.TrainableDefsInListOrder.Clear();
TrainableUtility.TrainableDefsInListOrder.AddRange([tameness, obedience]);
DefDatabase<TrainableDef>.AllDefsListForReading.Clear();
DefDatabase<TrainableDef>.AllDefsListForReading.AddRange([tameness, obedience]);
ModsConfig.OdysseyActive = true;

var beetle = GetKind("Beetle", null);
var levelField = typeof(TrainingGeneralPriorityRule).GetField("type");
TrainingGeneralType[] levels = [TrainingGeneralType.None, TrainingGeneralType.Partial, TrainingGeneralType.PartialOrFull, TrainingGeneralType.Full];

TrainingGeneralPriorityRule GetLevel(TrainingGeneralType type)
{
    var rule = new TrainingGeneralPriorityRule();
    levelField!.SetValue(rule, type);

    return rule;
}

// The four levels in their order, two letters for each: `-` no icon, `N` the kind can't be trained at all,
// `A` the rule holds for every animal of the kind.
string GetRuleLevelLine(ThingDef? kind)
{
    var line = new StringBuilder();

    foreach (var type in levels)
    {
        if (line.Length > 0)
        {
            line.Append(' ');
        }

        var text = GetLevel(type).GetKindWarning(kind!);
        line.Append(text == null ? '-' : text == ASMKeys.TrainingSetNotApplicableTip ? 'N' : text == LevelsCoversAll ? 'A' : '?');
    }

    return line.ToString();
}

// The same four letters for the condition.
string GetConditionLevelLine(ThingDef? kind)
{
    var line = new StringBuilder();

    foreach (var type in levels)
    {
        if (line.Length > 0)
        {
            line.Append(' ');
        }

        var text = new TrainingGeneralCondition { type = type }.GetKindWarning(kind!);
        line.Append(text == null ? '-' : text == ASMKeys.TrainingSetNotApplicableTip ? 'N' : text == LevelsCoversAll ? 'A' : '?');
    }

    return line.ToString();
}

string GetMatches(Func<Pawn?, bool> match, ThingDef kind)
{
    var pawn = new Pawn { def = kind };
    pawn.training = new Pawn_TrainingTracker { pawn = pawn };

    return match(pawn) ? "T" : "F";
}

Check("a kind the game trains: no icon on any level", GetRuleLevelLine(muffalo), "- - - -");
Check("a kind the game can't train: «not trained» and «fully trained» hold for every animal — A; the two levels between — N",
    GetRuleLevelLine(beetle), "A N N A");
Check("a def without a race: the same", GetRuleLevelLine(rock), "A N N A");
Check("no kind — no icon", GetRuleLevelLine(null), "- - - -");
Check("the levels hold as the notices say: «not trained» and «fully trained» match an animal the game can't train, the two between match none",
    string.Join("", levels.Select(type => GetMatches(GetLevel(type).Matches, beetle))), "TFFT");
Check("a skill the kind isn't given keeps its own notice, either variant",
    YesNo(new TrainingPriorityRule { trainable = obedience }.GetKindWarning(beetle) == ASMKeys.TrainingNotApplicableTip,
        new TrainingPriorityRule { trainable = obedience, has = false }.GetKindWarning(beetle) == ASMKeys.TrainingNotApplicableTip), "True/True");

Console.WriteLine("the levels of training: the condition of the special lists");
Check("a kind the game trains: no icon on any level", GetConditionLevelLine(muffalo), "- - - -");
// «Fully trained» of the condition asks the game about the animal itself, as the rule does (the owner's answer of
// 20.12.2026 in #193): an animal of a kind the game can't train has nothing to learn, and the level holds for every one.
Check("a kind the game can't train: «not trained» and «fully trained» hold for every animal — A; the two levels between — N",
    GetConditionLevelLine(beetle), "A N N A");
Check("a def without a race: the same", GetConditionLevelLine(rock), "A N N A");
Check("no kind — no icon", GetConditionLevelLine(null), "- - - -");
Check("the levels hold as the notices say: «not trained» and «fully trained» match an animal the game can't train, the two between match none — as the rule's do",
    string.Join("", levels.Select(type => GetMatches(new TrainingGeneralCondition { type = type }.Matches, beetle))) + " "
        + string.Join("", levels.Select(type => GetMatches(GetLevel(type).Matches, beetle))), "TFFT TFFT");
Check("without an animal the condition answers as the rule does: «not trained» holds, «fully trained» does not",
    string.Join("", levels.Select(type => new TrainingGeneralCondition { type = type }.Matches(null) ? "T" : "F")) + " "
        + string.Join("", levels.Select(type => GetLevel(type).Matches(null) ? "T" : "F")), "TFFF TFFF");
Check("the special rule passes on the notice of its condition",
    new ConditionCullRule { condition = new TrainingGeneralCondition { type = TrainingGeneralType.None } }.GetKindWarning(beetle), LevelsCoversAll);

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;
