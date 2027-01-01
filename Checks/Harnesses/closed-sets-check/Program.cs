// The sets a closure message tells of — Specs/validation-rules.md, «Множества в сообщении о закрытии» — on the real
// mod and integration assemblies outside the game. A rule marked redundant or exhausting gets, on the lines after the
// message, the sets of its group: those the rules above closed («Множества, закрытые правилами выше: …») and the one
// this rule closes («Множество, закрываемое этим правилом: …»; «ничего» for a redundant rule). A set is named by the
// caption of the rule that closed it, in quotes, without its number.
// The examples of the spec in all seven groups — pregnancy, bond, training, diseases, injuries, implants, traits (ATS
// running) — are compared whole, message by message. Then random lists of every group go through the whole validation,
// and the sets lines must agree with the marks of the list: every rule above that is not redundant holds a claim and
// is named, once, by its number; a redundant rule closes nothing; a rule without a closure message has no sets line;
// the duplicate message carries none. A duplicate is told of by that message alone («Дубликат» of the spec, ASM-0070):
// whether it closed a set the marks of the list do not tell, so with a duplicate among the rules above the line of the
// closed sets is checked by inclusion.
// The game's assembly and ATS's are stand-ins (asm-stub, ats-stub): there is no language data outside the game, so the
// stand-in's Translate gives the key with its arguments in brackets. The wording is a part of the rule since the
// owner's remark of 18.12.2026 («Закрыто правилами выше» — what is closed? «Закрывает это правило» — who closes
// what?): the texts of the three keys are read from the tree's language files, both languages, and checked — a line
// names the sets first (what is closed) and the rules that close them, by their role; no name in it is a rule's.
//   dotnet run --project closed-sets-check -c Release -p:AsmDir=... [-p:GameStub=...] [-p:AtsStub=...] -- [random lists]
// The last line is `N checks, M failures`; the exit code is 0 only without failures.
#pragma warning disable CS0612, CS0618, CS8600, CS8602
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AnimalTraitExtension;
using ASM;
using RimWorld;
using Verse;

var randomCount = args.Length > 0 ? int.Parse(args[0]) : 300;
var checks = 0;
var failures = 0;

void Check(string name, object actual, object expected)
{
    checks++;
    var same = Equals(actual, expected);

    if (!same)
    {
        failures++;
    }

    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {Show(actual)}{(same ? "" : $", expected [{Show(expected)}]")}");
}

// A message on one line: its line breaks are shown, so a failure reads in the log.
string Show(object value) => value.ToString()!.Replace("\n", " \\n ");

// No language data outside the game: the stand-in shows the key and, in brackets, its arguments.
string Set(BasePriorityRule rule) => $"ASM.ValidationSetRef[{rule.Label}]";
string Above(params BasePriorityRule[] rules) => $"ASM.ValidationSetsClosedAbove[{string.Join(", ", rules.Select(Set))}]";
string Closes(params BasePriorityRule[] rules) => $"ASM.ValidationSetsCloses[{string.Join(", ", rules.Select(Set))}]";
const string ClosesNone = "ASM.ValidationSetsClosesNone";
const string RedundantHeadline = "ASM.ValidationRedundant";
const string ExhaustsHeadline = "ASM.ValidationExhausts";

// The rule as a message names it: the caption of its row and its 1-based number.
string RuleName(BasePriorityRule rule, int number) => $"ASM.ValidationRuleRef[{rule.Label}, {number}]";
string Duplicate(BasePriorityRule other, int number) => $"ASM.ValidationDuplicate[{RuleName(other, number)}]";
string Redundant(params (BasePriorityRule Rule, int Number)[] named) => $"{RedundantHeadline}[{string.Join(", ", named.Select(x => RuleName(x.Rule, x.Number)))}]";

// The closure messages whole: the headline, then the sets closed above, then the one this rule closes — or none.
string Exhausts(BasePriorityRule own, params BasePriorityRule[] above) => $"{ExhaustsHeadline}\n{Above(above)}\n{Closes(own)}";
string RedundantWith(BasePriorityRule[] above, params (BasePriorityRule Rule, int Number)[] named) => $"{Redundant(named)}\n{Above(above)}\n{ClosesNone}";

List<List<string>?> Problems(params BasePriorityRule[] rules)
{
    var settings = new KindPrioritySettings();

    foreach (var rule in rules)
    {
        settings.Add(true, true, rule);
    }

    return settings.Validate(true, true);
}

// One rule's messages (1-based number), joined; "-" when it has none.
string Of(int number, params BasePriorityRule[] rules)
{
    var problems = Problems(rules)[number - 1];
    return problems is { Count: > 0 } ? string.Join(" ; ", problems) : "-";
}

string ShowRule(BasePriorityRule rule) => $"{rule.GetType().Name}[{rule.Label}]";

// A def as the game loads it from XML: the marks the kind of a hediff is read from, and the class a hediff of it is
// made of (none: the game's own Hediff). Listed for the def database, where the injury group looks a hediff's class up.
HediffDef Def(string defName, string label, bool sick = false, bool part = false, bool isBad = false, Type? hediffClass = null)
{
    var def = GenDefDatabase.Register(new HediffDef { defName = defName, label = label, makesSickThought = sick, countsAsAddedPartOrImplant = part, isBad = isBad, hediffClass = hediffClass });
    DefDatabase<HediffDef>.AllDefsListForReading.Add(def);
    return def;
}

HediffPriorityRule Has(HediffDef hediff) => new() { has = true, hediff = hediff };
HediffPriorityRule HasNot(HediffDef hediff) => new() { has = false, hediff = hediff };
HediffAnyPriorityRule Any(HediffAnyKind kind, bool has = true) => new() { has = has, kind = kind };
DiseasePriorityRule SickWith(HediffDef disease) => new() { disease = disease };
DiseasePriorityRule NotSickWith(HediffDef disease) => new() { has = false, disease = disease };
TrainingGeneralPriorityRule Train(TrainingGeneralType type) => new() { type = type };
TraitGeneralPriorityRule General(bool has, TraitType type, TraitInheritability inheritability) => new() { has = has, type = type, inheritability = inheritability };

var skillX = GenDefDatabase.Register(new TrainableDef { defName = "X", label = "X", requiredTrainability = TrainabilityDefOf.None, defaultTrainable = false, tags = ["x"] });
var skillY = GenDefDatabase.Register(new TrainableDef { defName = "Y", label = "Y", requiredTrainability = TrainabilityDefOf.None, defaultTrainable = false, tags = ["y"] });
TrainingPriorityRule Learned(TrainableDef skill, bool has = true) => new() { has = has, trainable = skill };

// ATS passes a trait to offspring: with the chances filled the class of a trait is polarity x inheritability, as in a
// game with ATS running (named-rules-check does the same).
LoadedModManager.Mods.Add(new ModContentPack { PackageId = "luved.animaltraits" });
var stubborn = Def("AnimalTrait_Stubborn", "stubborn", isBad: false);
var nasty = Def("AnimalTrait_Nasty", "nasty", isBad: true);
AnimalTraitsGameComponent.InheritanceChances[stubborn.defName] = 100;
AnimalTraitsGameComponent.InheritanceChances[nasty.defName] = 100;
TraitPriorityRule Trait(HediffDef trait, bool has = true) => new() { has = has, trait = trait };

Console.WriteLine("--- the examples of the spec, message by message");

var notTrained = Train(TrainingGeneralType.None);
var partially = Train(TrainingGeneralType.Partial);
var partiallyOrFully = Train(TrainingGeneralType.PartialOrFull);
var fully = Train(TrainingGeneralType.Full);
var trainedX = Learned(skillX);
var untrainedX = Learned(skillX, false);

Console.WriteLine("training");
Check("[not trained, partially, fully]: the third exhausts — closed above are the first two, it closes its own set", Of(3, notTrained, partially, fully), Exhausts(fully, notTrained, partially));
Check("[not trained, partially]: two blocks are no closure — no message, no sets", Of(2, notTrained, partially), "-");
Check("[not trained, partially or fully]: the second exhausts", Of(2, notTrained, partiallyOrFully), Exhausts(partiallyOrFully, notTrained));
Check("[partially or fully, trained: X]: the second is redundant — «trained: X» is closed above, it closes nothing", Of(2, partiallyOrFully, trainedX), RedundantWith([partiallyOrFully], (partiallyOrFully, 1)));
Check("[not trained, untrained: X, partially or fully]: the third exhausts; the second closed no block, but took a set of its own", Of(3, notTrained, untrainedX, partiallyOrFully), Exhausts(partiallyOrFully, notTrained, untrainedX));
Check("[not trained, partially, trained: X, untrained: X]: the third is left a block — no message", Of(3, notTrained, partially, trainedX, untrainedX), "-");
Check("[not trained, partially, trained: X, untrained: X]: the fourth exhausts; its headline names no rule, the sets lines name every rule above", Of(4, notTrained, partially, trainedX, untrainedX), Exhausts(untrainedX, notTrained, partially, trainedX));
Check("[not trained, partially or fully, fully]: the third is redundant; the second took two blocks and is one set, listed once", Of(3, notTrained, partiallyOrFully, fully), RedundantWith([notTrained, partiallyOrFully], (partiallyOrFully, 2)));
Check("[not trained, partially or fully, untrained: X]: the third is redundant — the headline needs both, and both are closed sets", Of(3, notTrained, partiallyOrFully, untrainedX), RedundantWith([notTrained, partiallyOrFully], (notTrained, 1), (partiallyOrFully, 2)));
Check("[partially, partially or fully, trained: X]: the third is redundant, the second alone is needed — and both are closed sets above", Of(3, partially, partiallyOrFully, trainedX), RedundantWith([partially, partiallyOrFully], (partiallyOrFully, 2)));

Console.WriteLine("pregnancy, bond");
var pregnant = new PregnancyPriorityRule();
var notPregnant = new PregnancyPriorityRule { has = false };
var bonded = new BondPriorityRule();
var notBonded = new BondPriorityRule { has = false };

Check("[pregnant, not pregnant]: the second exhausts", Of(2, pregnant, notPregnant), Exhausts(notPregnant, pregnant));
Check("[pregnant, pregnant]: the second is a duplicate and carries the duplicate message alone — it tells of no set", Of(2, pregnant, pregnant), Duplicate(pregnant, 1));
Check("[pregnant]: one state is no closure — no message", Of(1, pregnant), "-");
Check("[bonded, not bonded]: the second exhausts", Of(2, bonded, notBonded), Exhausts(notBonded, bonded));
Check("[not trained, partially, fully, pregnant]: the third exhausts with the training sets alone; the fourth, of another group, is not marked", string.Join(" | ", Problems(notTrained, partially, fully, pregnant).Select((problems, index) => $"{index + 1}:{(problems is { Count: > 0 } ? string.Join(" ; ", problems) : "-")}")), $"1:- | 2:- | 3:{Exhausts(fully, notTrained, partially)} | 4:-");

Console.WriteLine("diseases");
var flu = Def("Flu", "flu", sick: true);
var plague = Def("Plague", "plague", sick: true);
var sick = new DiseaseAnyPriorityRule();
var healthy = new DiseaseAnyPriorityRule { has = false };
var hasFlu = SickWith(flu);
var noFlu = NotSickWith(flu);

Check("[sick, sick with flu]: the second is redundant — «sick» is closed above", Of(2, sick, hasFlu), RedundantWith([sick], (sick, 1)));
Check("[not sick with flu, healthy]: redundant — an animal without diseases is not sick with flu either", Of(2, noFlu, healthy), RedundantWith([noFlu], (noFlu, 1)));
Check("[sick with flu, not sick with flu]: the pair takes every animal — the second exhausts", Of(2, hasFlu, noFlu), Exhausts(noFlu, hasFlu));
Check("[not sick with flu, sick with flu, healthy]: the third is redundant; one rule above is enough for the headline, both are closed sets", Of(3, noFlu, hasFlu, healthy), RedundantWith([noFlu, hasFlu], (noFlu, 1)));

Console.WriteLine("injuries");
var cut = Def("Cut", "cut", hediffClass: typeof(Hediff_Injury));
var burn = Def("Burn", "burn", hediffClass: typeof(Hediff_Injury));
var missing = Def("MissingBodyPart", "missing body part", hediffClass: typeof(Hediff_MissingPart));
var injured = Any(HediffAnyKind.Injury);
var notInjured = Any(HediffAnyKind.Injury, false);
var maimed = Any(HediffAnyKind.LastingInjury);

Check("[injured, maimed, has cut]: the third is redundant under the two rules above", Of(3, injured, maimed, Has(cut)), RedundantWith([injured, maimed], (injured, 1), (maimed, 2)));
Check("[maimed, has missing body part]: the second is redundant — a part that is gone is a lasting injury alone", Of(2, maimed, Has(missing)), RedundantWith([maimed], (maimed, 1)));
Check("[has not cut, maimed, not injured]: the third is redundant under both", Of(3, HasNot(cut), maimed, notInjured), RedundantWith([HasNot(cut), maimed], (HasNot(cut), 1), (maimed, 2)));
Check("[has not burn, injured, maimed]: the third exhausts", Of(3, HasNot(burn), injured, maimed), Exhausts(maimed, HasNot(burn), injured));
Check("[not injured, injured]: every animal is one or the other — the second exhausts", Of(2, notInjured, injured), Exhausts(injured, notInjured));
Check("[has cut, has not cut]: the pair takes every animal — the second exhausts", Of(2, Has(cut), HasNot(cut)), Exhausts(HasNot(cut), Has(cut)));
Check("[injured, has cut]: an animal with a scar of the cut is left to the second — no message at all", Of(2, injured, Has(cut)), "-");

Console.WriteLine("implants");
var pegLeg = Def("PegLeg", "peg leg", part: true, hediffClass: typeof(Hediff_AddedPart));
var joywire = Def("Joywire", "joywire", part: true, hediffClass: typeof(Hediff_Implant));
var withImplant = Any(HediffAnyKind.Implant);
var withoutImplants = Any(HediffAnyKind.Implant, false);

Check("[with implant, has peg leg]: the second is redundant", Of(2, withImplant, Has(pegLeg)), RedundantWith([withImplant], (withImplant, 1)));
Check("[has not peg leg, without implants]: redundant — an animal without implants lacks this one too", Of(2, HasNot(pegLeg), withoutImplants), RedundantWith([HasNot(pegLeg)], (HasNot(pegLeg), 1)));
Check("[has peg leg, has not peg leg]: the second exhausts", Of(2, Has(pegLeg), HasNot(pegLeg)), Exhausts(HasNot(pegLeg), Has(pegLeg)));

Console.WriteLine("the categories by the definition");
var modInfection = Def("ModInfection", "mod infection");
modInfection.isInfection = true;
var alcohol = Def("AlcoholAddiction", "alcohol addiction", hediffClass: typeof(Hediff_Addiction));
var infected = Any(HediffAnyKind.Infection);
var notInfected = Any(HediffAnyKind.Infection, false);
var withAddiction = Any(HediffAnyKind.Addiction);
var noPart = Any(HediffAnyKind.MissingPart);
Check("[infected, has mod infection]: the second is redundant", Of(2, infected, Has(modInfection)), RedundantWith([infected], (infected, 1)));
Check("[has not mod infection, not infected]: redundant — an animal without infections lacks this one too", Of(2, HasNot(modInfection), notInfected), RedundantWith([HasNot(modInfection)], (HasNot(modInfection), 1)));
Check("[infected, not infected]: the second exhausts", Of(2, infected, notInfected), Exhausts(notInfected, infected));
Check("[with addiction, has alcohol addiction]: the second is redundant", Of(2, withAddiction, Has(alcohol)), RedundantWith([withAddiction], (withAddiction, 1)));
Check("[maimed, no part]: the second is redundant — a part that is gone is a lasting injury", Of(2, maimed, noPart), RedundantWith([maimed], (maimed, 1)));
Check("[no part, has missing body part]: the second is redundant", Of(2, noPart, Has(missing)), RedundantWith([noPart], (noPart, 1)));

Console.WriteLine("traits");
var noInheritable = General(has: false, TraitType.Both, TraitInheritability.Inheritable);
var noNonInheritablePositive = General(has: false, TraitType.Positive, TraitInheritability.NonInheritable);
var noNonInheritableNegative = General(has: false, TraitType.Negative, TraitInheritability.NonInheritable);
var noTrait = General(has: false, TraitType.Both, TraitInheritability.Both);
var hasInheritable = General(has: true, TraitType.Both, TraitInheritability.Inheritable);
var hasNonInheritablePositive = General(has: true, TraitType.Positive, TraitInheritability.NonInheritable);
var hasNonInheritableNegative = General(has: true, TraitType.Negative, TraitInheritability.NonInheritable);
var hasPositive = General(has: true, TraitType.Positive, TraitInheritability.Both);
var noPositive = General(has: false, TraitType.Positive, TraitInheritability.Both);

Check("[no inheritable, no non-inheritable positive, no non-inheritable negative, no trait]: the fourth is redundant; one rule is enough for the headline, all three are closed sets", Of(4, noInheritable, noNonInheritablePositive, noNonInheritableNegative, noTrait), RedundantWith([noInheritable, noNonInheritablePositive, noNonInheritableNegative], (noInheritable, 1)));
Check("[has inheritable, has non-inheritable positive, has non-inheritable negative, no trait]: the fourth exhausts", Of(4, hasInheritable, hasNonInheritablePositive, hasNonInheritableNegative, noTrait), Exhausts(noTrait, hasInheritable, hasNonInheritablePositive, hasNonInheritableNegative));
Check("[has positive, has stubborn]: a rule by a trait is redundant under the general rule — closed above «with positive trait»", Of(2, hasPositive, Trait(stubborn)), RedundantWith([hasPositive], (hasPositive, 1)));
Check("[has positive, no positive]: the second exhausts", Of(2, hasPositive, noPositive), Exhausts(noPositive, hasPositive));

Console.WriteLine("--- the lines after the headline");
var exhaustsMessage = Problems(notTrained, partially, fully)[2]![0];
var redundantMessage = Problems(sick, hasFlu)[1]![0];

// The lines after the headline name sets by their captions alone: a caption with a number is a rule's name, which the
// message about exhausting gives for no rule (Specs/validation-rules.md, «Имена правил в сообщениях»).
Check("the exhausting message is three lines: the headline, the sets closed above, the set this rule closes", exhaustsMessage.Split('\n').Length, 3);
Check("the redundant message is three lines: the headline, the sets closed above, nothing closed by the rule", redundantMessage.Split('\n').Length, 3);
Check("the sets lines of the exhausting message name no rule: no caption with a number", exhaustsMessage.Split('\n').Skip(1).Any(line => line.Contains("ValidationRuleRef")), false);
Check("the sets lines of the redundant message name no rule either", redundantMessage.Split('\n').Skip(1).Any(line => line.Contains("ValidationRuleRef")), false);
Check("the first line of the exhausting message is the message as it was", exhaustsMessage.Split('\n')[0], ExhaustsHeadline);
Check("the first line of the redundant message is the message as it was: the needed rule, by caption and number", redundantMessage.Split('\n')[0], Redundant((sick, 1)));
Check("one problem for the rule: the sets lines are the message's own, not a problem of their own", Problems(notTrained, partially, fully)[2]!.Count, 1);

Console.WriteLine("--- the wording of the sets lines: the language files of the tree");

// «Спека 12: группа порога возраста» (ASM-0145): two half-lines of the age, «under N» and «not less than N»; an age exactly at N
// is «not less than». The closers are the rules of the group that claimed — a rule of another group names no set.
Console.WriteLine("age threshold");
AgeThresholdPriorityRule Age(bool atLeast, int years) => new() { atLeast = atLeast, years = years };
var ageUnder2 = Age(false, 2);
var ageUnder3 = Age(false, 3);
var ageAtLeast1 = Age(true, 1);
var ageAtLeast2 = Age(true, 2);
var ageAtLeast3 = Age(true, 3);
var ageAtLeast4 = Age(true, 4);
Check("[under 3, not less than 3]: the second exhausts — closed above is the first, it closes its own set", Of(2, ageUnder3, ageAtLeast3), Exhausts(ageAtLeast3, ageUnder3));
Check("[not less than 3, under 3]: the same the other way round", Of(2, ageAtLeast3, ageUnder3), Exhausts(ageUnder3, ageAtLeast3));
Check("[under 2, not less than 1]: no threshold stays open — the second exhausts", Of(2, ageUnder2, ageAtLeast1), Exhausts(ageAtLeast1, ageUnder2));
Check("[under 3, not less than 4]: the ages from 3 to 4 stay open — no message", Of(2, ageUnder3, ageAtLeast4), "-");
Check("[under 2, not less than 3]: no closure either", Of(2, ageUnder2, ageAtLeast3), "-");
Check("[not less than 2, not less than 3]: the second is redundant — «not less than 2» is the set closed above, it closes nothing", Of(2, ageAtLeast2, ageAtLeast3), RedundantWith([ageAtLeast2], (ageAtLeast2, 1)));
Check("[under 3, under 2]: the second is redundant — the same", Of(2, ageUnder3, Age(false, 2)), RedundantWith([ageUnder3], (ageUnder3, 1)));
Check("[not less than 3, not less than 2]: the lower takes the animals of two and three years — no message", Of(2, ageAtLeast3, ageAtLeast2), "-");
Check("[under 3, bond, not less than 2]: a rule of another group between them is no closer — the third exhausts, the sets name the first alone", Of(3, ageUnder3, new BondPriorityRule(), ageAtLeast2), Exhausts(ageAtLeast2, ageUnder3));
Check("[under 3, not less than 2, not less than 1]: the third lies inside the closed list — redundant, both closers named and both closed sets", Of(3, ageUnder3, ageAtLeast2, ageAtLeast1), RedundantWith([ageUnder3, ageAtLeast2], (ageUnder3, 1), (ageAtLeast2, 2)));
Check("[under 3, not less than 3, not less than 3]: a twin among the closers — the first of the pair closes the list and carries the duplicate message too", Of(2, ageUnder3, ageAtLeast3, ageAtLeast3), $"{Duplicate(ageAtLeast3, 3)} ; {Exhausts(ageAtLeast3, ageUnder3)}");
Check("[not less than 2, not less than 2, not less than 3]: a twin above a redundant — the third is redundant still, the first of the pair its one closer and the one set closed above", Of(3, ageAtLeast2, ageAtLeast2, ageAtLeast3), RedundantWith([ageAtLeast2], (ageAtLeast2, 1)));

// The stand-in gives keys; the texts are taken where the game takes them — Languages/<language>/Keyed/ASM.xml of the
// tree whose assemblies are under test. The rule (Specs/validation-rules.md, «Множества в сообщении о закрытии»): a line
// names what is closed — the sets, the first word of the line — and what closes them — the rules, by their role
// («правилами выше», «этим правилом»), so that no name after the colon reads as a rule; a rule's name carries its
// number, a set's does not. The texts are checked word for word, in both languages.
string Meta(string key) => Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == key)?.Value ?? "";
string Text(string language, string key) => XDocument.Load(Path.Combine(Meta("AsmDir"), "..", "..", "Languages", language, "Keyed", "ASM.xml")).Descendants(key).Single().Value;

var wording = new (string Language, string Above, string Own, string None, string Sets, string Rules, string Number)[]
{
    ("Russian", "Множества, закрытые правилами выше: {0}", "Множество, закрываемое этим правилом: {0}", "Множество, закрываемое этим правилом: ничего", "множеств", "правил", "(№ "),
    ("English", "Sets closed by the rules above: {0}", "Set closed by this rule: {0}", "Set closed by this rule: nothing", "set", "rule", "(#"),
};

string Placeholders(string text) => string.Join(", ", Regex.Matches(text, @"\{\d+\}").Select(match => match.Value));

foreach (var (language, above, own, none, sets, rules, number) in wording)
{
    var textAbove = Text(language, ASMKeys.ValidationSetsClosedAbove);
    var textOwn = Text(language, ASMKeys.ValidationSetsCloses);
    var textNone = Text(language, ASMKeys.ValidationSetsClosesNone);
    var lines = new[] { textAbove, textOwn, textNone };
    // A line names the sets first when the word of the sets stands before the word of the rules and both before the
    // colon that precedes the names.
    bool SetsFirst(string text) => text.IndexOf(sets, StringComparison.OrdinalIgnoreCase) is var at && text.IndexOf(rules, StringComparison.OrdinalIgnoreCase) > at && at >= 0 && text.IndexOf(':') > text.IndexOf(rules, StringComparison.OrdinalIgnoreCase);

    Console.WriteLine(language);
    Check($"{language}: the line of the sets closed above is word for word as the spec quotes it", textAbove, above);
    Check($"{language}: the line of the set this rule closes is word for word as the spec quotes it", textOwn, own);
    Check($"{language}: the line of a redundant rule — it closes nothing — is word for word as the spec quotes it", textNone, none);
    Check($"{language}: every line names the sets first — the sets, then the rules that close them, then the colon", string.Join(" | ", lines.Select(text => SetsFirst(text) ? "sets, rules, colon" : $"NOT: at {text.IndexOf(sets, StringComparison.OrdinalIgnoreCase)}, {text.IndexOf(rules, StringComparison.OrdinalIgnoreCase)}, {text.IndexOf(':')}")), "sets, rules, colon | sets, rules, colon | sets, rules, colon");
    Check($"{language}: the line of a redundant rule is the other line with «nothing» in place of the set", textNone, textOwn.Replace("{0}", language == "Russian" ? "ничего" : "nothing"));
    Check($"{language}: the two lines with a list take one argument each, the line without a list takes none", string.Join(" | ", lines.Select(Placeholders)), "{0} | {0} | ");
    Check($"{language}: no line carries a rule's number — the number is what tells a rule's name from a set's", lines.Any(text => text.Contains(number)), false);
    Check($"{language}: a set is named by its caption in quotes without a number, a rule — with it", $"{Text(language, ASMKeys.ValidationSetRef)} | {Text(language, ASMKeys.ValidationRuleRef).Contains(number)}", $"{(language == "Russian" ? "«{0}»" : "\"{0}\"")} | True");
}

// The same two messages as the game would show them, from the language files — for the log and the descriptions.
string RealSet(string language, BasePriorityRule rule) => string.Format(Text(language, ASMKeys.ValidationSetRef), rule.Label);
string RealLine(string language, string key, params BasePriorityRule[] rules) => string.Format(Text(language, key), string.Join(", ", rules.Select(rule => RealSet(language, rule))));
Console.WriteLine("the examples as the texts of the tree show them");

(string Title, BasePriorityRule[] Above, BasePriorityRule Own, bool Closes)[] shown =
[
    ("exhausting: [not trained, partially, fully], the third", [notTrained, partially], fully, true),
    ("redundant: [sick, sick with flu], the second", [sick], hasFlu, false),
];

foreach (var (title, above, own, closes) in shown)
{
    foreach (var language in new[] { "Russian", "English" })
    {
        Console.WriteLine($"      {title} ({language}): {RealLine(language, ASMKeys.ValidationSetsClosedAbove, above)} \\n {(closes ? RealLine(language, ASMKeys.ValidationSetsCloses, own) : Text(language, ASMKeys.ValidationSetsClosesNone))}");
    }
}

Console.WriteLine("--- random lists, the sets lines against the marks of the list");

// Random lists of one group through the whole validation. The sets lines must agree with the marks of the list:
// a rule above that is not redundant has closed a set and is named once, by its number; a redundant rule closes
// nothing; a rule without a closure message has no sets line; a duplicate message stays its headline. A duplicate
// is told of by the duplicate message alone («Дубликат» of the spec): whether it closed a set the marks of the list do
// not tell — a duplicate under its twin took nothing, the first of a pair takes as any rule does unless other rules
// above closed it. So with a duplicate among the rules above, the line must be the one of the closed sets with some
// of such duplicates above or without them.
void World(string title, int seed, int maxLength, params Func<BasePriorityRule>[] kinds)
{
    var random = new Random(seed);
    var compared = 0;
    var byInclusion = 0;
    var wrong = new List<string>();

    for (int n = 0; n < randomCount; n++)
    {
        var list = Enumerable.Range(0, random.Next(2, maxLength + 1)).Select(_ => kinds[random.Next(kinds.Length)]()).ToArray();
        var problems = Problems(list);

        for (int i = 0; i < list.Length; i++)
        {
            foreach (var message in problems[i] ?? [])
            {
                var lines = message.Split('\n');

                if (message.StartsWith(ASMKeys.ValidationDuplicate))
                {
                    if (lines.Length != 1)
                    {
                        wrong.Add($"[{string.Join(", ", list.Select(ShowRule))}] rule {i + 1}: the duplicate message has more than its headline: {message}");
                    }

                    continue;
                }

                var isRedundant = message.StartsWith(ASMKeys.ValidationRedundant);
                var isExhausting = message.StartsWith(ASMKeys.ValidationExhausts);

                if (!isRedundant && !isExhausting)
                {
                    if (message.Contains("ValidationSets"))
                    {
                        wrong.Add($"[{string.Join(", ", list.Select(ShowRule))}] rule {i + 1}: a message that is not about closing tells of sets: {message}");
                    }

                    continue;
                }

                var above = list.Take(i).Select((rule, j) => (rule, j)).ToArray();
                Func<int, List<string>> GetMessagesOf = j => problems[j] ?? [];
                // A rule above that is exhausting closes its set whatever else it says: it is among the closed sets without
                // a choice and is checked exactly, even when it carries a duplicate message too (ASM-0093, row 97 of #218 —
                // until 30.12.2026 such a rule was left to the subsets, and the check passed with or without its set).
                var exhaustingAbove = above.Where(x => GetMessagesOf(x.j).Any(other => other.StartsWith(ASMKeys.ValidationExhausts))).ToArray();
                var duplicatesAbove = above.Where(x => !exhaustingAbove.Contains(x) && GetMessagesOf(x.j).Any(other => other.StartsWith(ASMKeys.ValidationDuplicate))).ToArray();
                var closedAbove = above.Where(x => exhaustingAbove.Contains(x) || !GetMessagesOf(x.j).Any(other => other.StartsWith(ASMKeys.ValidationRedundant) || other.StartsWith(ASMKeys.ValidationDuplicate))).ToArray();
                Func<bool, string> GetOwnLines = closes => lines[0] + "\n" + Above(closedAbove.Select(x => x.rule).ToArray()) + "\n" + (closes ? Closes(list[i]) : ClosesNone);
                compared++;

                if (duplicatesAbove.Length == 0)
                {
                    if (message != GetOwnLines(isExhausting))
                    {
                        wrong.Add($"[{string.Join(", ", list.Select(ShowRule))}] rule {i + 1}: {message} — expected {GetOwnLines(isExhausting)}");
                    }

                    continue;
                }

                // With a duplicate above: the line of any closed sets with it or without it, the rules in list order.
                byInclusion++;

                if (!GetSubsets(duplicatesAbove).Any(taken => message == lines[0] + "\n" + Above(closedAbove.Select(x => (x.rule, x.j)).Concat(taken.Select(x => (x.rule, x.j))).OrderBy(x => x.j).Select(x => x.rule).ToArray()) + "\n" + (isExhausting ? Closes(list[i]) : ClosesNone)))
                {
                    wrong.Add($"[{string.Join(", ", list.Select(ShowRule))}] rule {i + 1}: {message} — expected the closed sets {Above(closedAbove.Select(x => x.rule).ToArray())} and, or not, the duplicates above");
                }
            }
        }
    }

    if (compared == 0)
    {
        wrong.Add("the random lists met no closure message");
    }

    Console.WriteLine($"      {title}: {byInclusion} of them with a duplicate among the rules above — checked by inclusion");
    Check($"{title}: {compared} closure messages — the sets lines agree with the marks of the list", wrong.Count, 0);

    foreach (var line in wrong.Take(4))
    {
        Console.WriteLine("      " + line);
    }
}

// Every way to take some of the rules — the empty choice among them.
IEnumerable<T[]> GetSubsets<T>(T[] items)
{
    for (var mask = 0; mask < 1 << items.Length; mask++)
    {
        yield return [.. items.Where((_, bit) => (mask & (1 << bit)) != 0)];
    }
}

// The general rules by every filter: has or not, polarity, inheritability.
Func<BasePriorityRule>[] traitKinds =
[
    .. from has in new[] { true, false }
       from type in new[] { TraitType.Both, TraitType.Positive, TraitType.Negative }
       from inheritability in new[] { TraitInheritability.Both, TraitInheritability.Inheritable, TraitInheritability.NonInheritable }
       select new Func<BasePriorityRule>(() => General(has, type, inheritability)),
    () => Trait(stubborn),
    () => Trait(stubborn, false),
    () => Trait(nasty),
    () => Trait(nasty, false),
];

World("training", 11, 6,
    () => Train(TrainingGeneralType.None), () => Train(TrainingGeneralType.Partial), () => Train(TrainingGeneralType.PartialOrFull), () => Train(TrainingGeneralType.Full),
    () => Learned(skillX), () => Learned(skillX, false), () => Learned(skillY), () => Learned(skillY, false));
World("pregnancy", 12, 5, () => new PregnancyPriorityRule(), () => new PregnancyPriorityRule { has = false });
World("bond", 13, 5, () => new BondPriorityRule(), () => new BondPriorityRule { has = false });
World("diseases", 14, 6, () => new DiseaseAnyPriorityRule(), () => new DiseaseAnyPriorityRule { has = false },
    () => SickWith(flu), () => NotSickWith(flu), () => SickWith(plague), () => NotSickWith(plague));
World("injuries", 15, 6, () => Any(HediffAnyKind.Injury), () => Any(HediffAnyKind.Injury, false), () => Any(HediffAnyKind.LastingInjury), () => Any(HediffAnyKind.LastingInjury, false),
    () => Has(cut), () => HasNot(cut), () => Has(burn), () => HasNot(burn), () => Has(missing), () => HasNot(missing));
World("implants", 16, 6, () => Any(HediffAnyKind.Implant), () => Any(HediffAnyKind.Implant, false),
    () => Has(pegLeg), () => HasNot(pegLeg), () => Has(joywire), () => HasNot(joywire));
World("traits", 17, 6, traitKinds);
World("age threshold", 18, 6,
    () => new AgeThresholdPriorityRule { atLeast = true, years = 1 }, () => new AgeThresholdPriorityRule { atLeast = false, years = 1 },
    () => new AgeThresholdPriorityRule { atLeast = true, years = 2 }, () => new AgeThresholdPriorityRule { atLeast = false, years = 2 },
    () => new AgeThresholdPriorityRule { atLeast = true, years = 3 }, () => new AgeThresholdPriorityRule { atLeast = false, years = 3 });

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;
