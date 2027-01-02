// The condition rules of the special lists, run on the real mod and integration assemblies outside the game: what a
// save of each format loads into — the current one, the branch's trait rules by their class names, main's elements
// without one — what such a rule writes back, its file form in the V2 presets (the new one, and the trait one it
// replaces), whom it matches, and how a replaced condition splits the rule. Then the rules of Specs/special-rules.md that
// the lists meet outside their own window: the slaughter list with the protection rules (the herd's list is the engine's —
// «Несколько правил», «Разные полы — разные правила», «Защищённых не бьют», «Защита сильнее»), the kind's slice of a preset
// («Срез из пресета вида»), the pregnancy entry of the add menus («Пункт «Беременность» меню условий») and the tab's two
// lists, their add menus and its notices («Общая вкладка»). Not here: the tab's drawing and the
// open menus — they are the engine's. The game's assembly is a stand-in with
// the Scribe members the rules reach (asm-stub/ScribeTree.cs); the integration's is a stand-in too.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml;
using ASM;
using Verse;

var failures = 0;
var checks = 0;

void Check(string name, object actual, object expected)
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

var nuzzle = GenDefDatabase.Register(new HediffDef { defName = "Nuzzle", label = "nuzzle" });
var flu = GenDefDatabase.Register(new HediffDef { defName = "Flu", label = "flu" });

// The registrations the game runs from the mod's static constructors: the preset converters from theirs, the rule
// converters by hand — the integration's registration asks the running mods, the core's own option sources open
// the game's menus, and the condition source draws with the engine's types.
RuntimeHelpers.RunClassConstructor(typeof(PresetsRegistration).TypeHandle);
RuleConverters.Add<IV2SpecialRuleConverter>(new V2ConditionCullRuleConverter());
RuleConverters.Add<IV2SpecialRuleConverter>(new V2ConditionProtectRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2BondRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2DiseaseRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2DiseaseAnyRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2HediffRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2HediffAnyRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2PregnancyRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2TrainingRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2TrainingGeneralRuleConverter());
ServiceRegistry.Add<ILegacySpecialRulesReader>(new LegacySpecialRules());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityTraitRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityTraitGeneralRuleConverter());
RuleConverters.Add<IV2SpecialRuleConverter>(new V2TraitProtectRuleConverter());
RuleConverters.Add<IV2SpecialRuleConverter>(new V2TraitCullRuleConverter());
RuleConverters.Add<IV2SpecialRuleConverter>(new V2TraitCullRuleConverter());
// The conditions' converters: the core registers its own from a constructor that asks no mod — it runs here as it
// does in the game; the integration's two are added by hand like its rules' ones above.
RuntimeHelpers.RunClassConstructor(typeof(SpecialSettingsRegistration).TypeHandle);
RuleConverters.Add<IV2ConditionConverter>(new V2TraitConditionConverter());
RuleConverters.Add<IV2ConditionConverter>(new V2TraitGeneralConditionConverter());

SpecialRulesSettings Load(string xml)
{
    var document = new XmlDocument();
    document.LoadXml("<save>" + xml + "</save>");
    var settings = new SpecialRulesSettings();
    ScribeTree.Load(document.DocumentElement!, settings.ExposeData);
    ScribeTree.PostLoadInit(settings.ExposeData);

    return settings;
}

string Save(SpecialRulesSettings settings) => ScribeTree.Save(settings.ExposeData).OuterXml;

string ShowCondition(SpecialListCondition? condition) => condition switch
{
    null => "null",
    TraitCondition trait => $"trait:{(trait.has ? "has" : "no")}:{trait.trait?.defName}",
    TraitGeneralCondition set => $"traitset:{(set.has ? "has" : "no")}:{set.type}/{set.inheritability}",
    DiseaseCondition disease => $"disease:{(disease.has ? "has" : "no")}:{disease.disease?.defName}",
    BondCondition bond => $"bond:{(bond.has ? "has" : "no")}",
    GeneticDiseaseCondition geneticDisease => $"geneticDisease:{(geneticDisease.has ? "has" : "no")}",
    PregnancyCondition pregnancy => $"pregnancy:{(pregnancy.has ? "has" : "no")}",
    DiseaseAnyCondition any => $"anyDisease:{(any.has ? "has" : "no")}",
    HediffCondition hediff => $"hediff:{(hediff.has ? "has" : "no")}:{hediff.hediff?.defName}",
    TrainingCondition training => $"training:{(training.has ? "has" : "no")}:{training.trainable?.defName}",
    TrainingGeneralCondition level => $"trainingLevel:{level.type}",
    UnconditionalCondition => "unconditional",
    _ => condition.GetType().Name,
};

TraitCondition HasTrait(HediffDef trait) => new() { has = true, trait = trait };


string ShowRule(ISpecialRule rule) => rule switch
{
    ConditionProtectRule protect => $"protect[{ShowCondition(protect.condition)} keep={protect.keepCount} {protect.ageScope}/{protect.genderScope}]",
    ConditionCullRule cull => $"cull[{ShowCondition(cull.condition)} {cull.ageScope}/{cull.genderScope}]",
    _ => "OTHER:" + rule.GetType().Name,
};

string ShowSettings(SpecialRulesSettings settings) => string.Join(", ", settings.protectRules.rules.Select(ShowRule)) + " || " + string.Join(", ", settings.forceCullRules.rules.Select(ShowRule));

Console.WriteLine("a save of the current format");
var saved = new SpecialRulesSettings();
saved.protectRules.Add([new ConditionProtectRule { condition = new DiseaseCondition { has = false, disease = flu }, keepCount = 3, ageScope = AgeScope.Adult, genderScope = GenderScope.Female }]);
saved.forceCullRules.Add([new ConditionCullRule { condition = HasTrait(nuzzle), ageScope = AgeScope.Young }]);
var current = "<keepTraits><li Class=\"ASM.ConditionProtectRule\"><condition Class=\"ASM.DiseaseCondition\"><has>False</has><disease>Flu</disease></condition><ageScope>Adult</ageScope><genderScope>Female</genderScope><keepCount>3</keepCount></li></keepTraits><forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.TraitCondition\"><trait>Nuzzle</trait></condition><ageScope>Young</ageScope></li></forceCullTraits>";
Check("the saved tree names the rule's class and its condition's", Save(saved), "<save>" + current + "</save>");
Check("it loads as it was saved", ShowSettings(Load(current)), "protect[disease:no:Flu keep=3 Adult/Female] || cull[trait:has:Nuzzle Young/Any]");
CheckNoErrors("without an error in the log");

Console.WriteLine("a save of main: elements without a class name");
var ofMain = Load("<keepTraits><li><trait>Nuzzle</trait><keepCount>2</keepCount><ageScope>Adult</ageScope><genderScope>Female</genderScope></li></keepTraits><forceCullTraits><li><trait>Nuzzle</trait></li></forceCullTraits>");
Check("each trait rule is the condition rule with that trait", ShowSettings(ofMain), "protect[trait:has:Nuzzle keep=2 Adult/Female] || cull[trait:has:Nuzzle Both/Any]");
CheckNoErrors("without an error in the log");
Check("saved again, it is the current format", Save(ofMain),
    "<save><keepTraits><li Class=\"ASM.ConditionProtectRule\"><condition Class=\"ASM.TraitCondition\"><trait>Nuzzle</trait></condition><ageScope>Adult</ageScope><genderScope>Female</genderScope><keepCount>2</keepCount></li></keepTraits><forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.TraitCondition\"><trait>Nuzzle</trait></condition></li></forceCullTraits></save>");

Console.WriteLine("a save of the branch: the trait rules by their class names");
var ofBranch = Load("<keepTraits><li Class=\"ASM.TraitProtectRule\"><trait>Nuzzle</trait><keepCount>2</keepCount></li></keepTraits><forceCullTraits><li Class=\"ASM.TraitCullRule\"><trait>Nuzzle</trait></li><li Class=\"ASM.TraitRule\"><trait>Flu</trait></li></forceCullTraits>");
Check("read as the old classes, they are the condition rules from here on", ShowSettings(ofBranch),
    "protect[trait:has:Nuzzle keep=2 Both/Any] || cull[trait:has:Nuzzle Both/Any], cull[trait:has:Flu Both/Any]");
CheckNoErrors("without an error in the log");
Check("a rule of the old list is of the core's rule type", ofBranch.protectRules.rules[0].GetType().Name, "ConditionProtectRule");

Console.WriteLine("what does not load");
Check("main's element with a def this game lacks is dropped", ShowSettings(Load("<keepTraits><li><trait>Gone</trait><keepCount>2</keepCount></li><li><trait>Nuzzle</trait></li></keepTraits>")),
    "protect[trait:has:Nuzzle keep=1 Both/Any] || ");
Log.Errors.Clear();
Check("an element of a class nothing has is dropped", ShowSettings(Load("<forceCullTraits><li Class=\"ASM.Nothing\"><trait>Nuzzle</trait></li></forceCullTraits>")), " || ");
Log.Errors.Clear();
Check("a rule without its condition is dropped", ShowSettings(Load("<forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition IsNull=\"True\" /><ageScope>Adult</ageScope></li></forceCullTraits>")), " || ");
CheckNoErrors("without an error in the log");
Check("a rule whose condition's def is gone is dropped", ShowSettings(Load("<forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.TraitCondition\"><trait>Gone</trait></condition></li></forceCullTraits>")), " || ");
Log.Errors.Clear();

Console.WriteLine("lists a save may miss");
Check("empty list nodes stay empty", ShowSettings(Load("<keepTraits /><forceCullTraits />")), " || ");
CheckNoErrors("without an error in the log");
Check("no nodes at all: both lists empty", ShowSettings(Load("")), " || ");
Check("a null list is an empty one", ShowSettings(Load("<keepTraits IsNull=\"True\" />")), " || ");

Console.WriteLine("the V2 file form");
string Tidy(string xml) => System.Text.RegularExpressions.Regex.Replace(xml.Replace(" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"", "").Replace(" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\"", "").Replace("<?xml version=\"1.0\" encoding=\"utf-16\"?>", ""), @"\r?\n\s*", "");
var converter = new V2SpecialListPresetConverter();
var file = converter.ToFile(ofMain.protectRules.ToPreset(), PresetScope.SpecialList);
Console.WriteLine("  " + Tidy(file.Content));
Check("the file form nests the condition under its own type name", Tidy(file.Content),
    "<SpecialList><List>Protect</List><Rules><Rule xsi:type=\"ConditionProtect\" KeepCount=\"2\" AgeScope=\"Adult\" GenderScope=\"Female\"><Condition xsi:type=\"TraitCondition\"><Has>true</Has><Trait>Nuzzle</Trait></Condition></Rule></Rules></SpecialList>");

var set = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
Check("the list preset of the file applies", set.FromPreset(converter.ToModel(file)!), true);
Check("as the rules that were saved", string.Join(", ", set.rules.Select(ShowRule)), "protect[trait:has:Nuzzle keep=2 Adult/Female]");

var kinds = new SpecialRulesSettings();
kinds.forceCullRules.Add([new ConditionCullRule { condition = new TraitGeneralCondition { has = false, type = TraitType.Negative, inheritability = TraitInheritability.Inheritable }, genderScope = GenderScope.Male }]);
var cullFile = converter.ToFile(kinds.forceCullRules.ToPreset(), PresetScope.SpecialList);
Console.WriteLine("  " + Tidy(cullFile.Content));
var cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
cullSet.FromPreset(converter.ToModel(cullFile)!);
Check("a force-cull rule with a trait-set condition: there and back", string.Join(", ", cullSet.rules.Select(ShowRule)), "cull[traitset:no:Negative/Inheritable Both/Male]");

// The condition without a trait keeps no fields: in the file and in a save it is its type alone.
var withoutTraitList = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
withoutTraitList.Add([new ConditionProtectRule { condition = new UnconditionalCondition(), genderScope = GenderScope.Male }]);
var withoutTraitFile = converter.ToFile(withoutTraitList.ToPreset(), PresetScope.SpecialList);
Console.WriteLine("  " + Tidy(withoutTraitFile.Content));
Check("the condition without a trait is a type alone in the file", Tidy(withoutTraitFile.Content),
    "<SpecialList><List>Protect</List><Rules><Rule xsi:type=\"ConditionProtect\" KeepCount=\"1\" AgeScope=\"Both\" GenderScope=\"Male\"><Condition xsi:type=\"UnconditionalCondition\" /></Rule></Rules></SpecialList>");
var withoutTraitBack = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
withoutTraitBack.FromPreset(converter.ToModel(withoutTraitFile)!);
Check("and back: the rule with its fields", string.Join(", ", withoutTraitBack.rules.Select(ShowRule)), "protect[unconditional keep=1 Both/Male]");
var anyList = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
anyList.Add([new ConditionProtectRule { condition = new UnconditionalCondition(), genderScope = GenderScope.Any }]);
var anyFile = converter.ToFile(anyList.ToPreset(), PresetScope.SpecialList);
Check("the condition without a trait keeps «Любой» in the file", Tidy(anyFile.Content),
    "<SpecialList><List>Protect</List><Rules><Rule xsi:type=\"ConditionProtect\" KeepCount=\"1\" AgeScope=\"Both\" GenderScope=\"Any\"><Condition xsi:type=\"UnconditionalCondition\" /></Rule></Rules></SpecialList>");
var anyBack = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
anyBack.FromPreset(converter.ToModel(anyFile)!);
Check("and back: the rule keeps «Любой»", string.Join(", ", anyBack.rules.Select(ShowRule)), "protect[unconditional keep=1 Both/Any]");
var withoutTraitSaved = new SpecialRulesSettings();
withoutTraitSaved.protectRules.Add([new ConditionProtectRule { condition = new UnconditionalCondition(), genderScope = GenderScope.Male }]);
var withoutTraitXml = Save(withoutTraitSaved);
var withoutTraitDoc = new XmlDocument();
withoutTraitDoc.LoadXml(withoutTraitXml);
Console.WriteLine("  the save: " + withoutTraitXml);
Check("in a save: an element of its class, without elements", $"{withoutTraitDoc.SelectNodes("//condition")!.Count}/{withoutTraitDoc.SelectNodes("//condition/*")!.Count}", "1/0");
Check("and back from the save", ShowSettings(Load(withoutTraitXml["<save>".Length..^"</save>".Length])), "protect[unconditional keep=1 Both/Male] || ");
var anySaved = new SpecialRulesSettings();
anySaved.protectRules.Add([new ConditionProtectRule { condition = new UnconditionalCondition(), genderScope = GenderScope.Any }]);
var anyXml = Save(anySaved);
Check("and «Любой» back from the save", ShowSettings(Load(anyXml["<save>".Length..^"</save>".Length])), "protect[unconditional keep=1 Both/Any] || ");

Console.WriteLine("the V2 file form of before: the trait rules");
PresetFile OfContent(string content) => new() { Version = PresetFormat.CurrentVersion, Scope = PresetScope.SpecialList, Type = V2SpecialListPreset.FileTypeName, Content = content };
var oldProtect = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
oldProtect.FromPreset(converter.ToModel(OfContent("<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>Protect</List><Rules><Rule xsi:type=\"TraitProtect\" trait=\"Nuzzle\" keepCount=\"4\" ageScope=\"Young\" genderScope=\"Male\" /></Rules></SpecialList>"))!);
Check("a TraitProtect rule of a file is the condition rule with that trait", string.Join(", ", oldProtect.rules.Select(ShowRule)), "protect[trait:has:Nuzzle keep=4 Young/Male]");
var oldCull = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
oldCull.FromPreset(converter.ToModel(OfContent("<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>ForceCull</List><Rules><Rule xsi:type=\"TraitCull\" trait=\"Nuzzle\" /></Rules></SpecialList>"))!);
Check("a TraitCull rule of a file is the condition rule with that trait", string.Join(", ", oldCull.rules.Select(ShowRule)), "cull[trait:has:Nuzzle Both/Any]");
oldCull.FromPreset(converter.ToModel(OfContent("<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>ForceCull</List><Rules><Rule xsi:type=\"TraitCull\" trait=\"Gone\" /></Rules></SpecialList>"))!);
Check("a trait of a file this game lacks is skipped", oldCull.rules.Count, 0);
Log.Errors.Clear();
Console.WriteLine("  what a rule of the old file form writes now: " + Tidy(converter.ToFile(oldProtect.ToPreset(), PresetScope.SpecialList).Content));

Console.WriteLine("a rule with a condition whose def is gone, in a preset");
// The rule is left out as from a save — here of a condition by a disease, from the list's preset and from the kind's —
// and nothing goes to the log: neither an error nor a message (the log tells of a change of scope only).
Log.Messages.Clear();
var goneContent = "<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>Protect</List><Rules><Rule xsi:type=\"ConditionProtect\"><Condition xsi:type=\"DiseaseCondition\"><Disease>Gone</Disease></Condition></Rule><Rule xsi:type=\"ConditionProtect\"><Condition xsi:type=\"HediffCondition\"><Has>false</Has><Hediff>Nuzzle</Hediff></Condition></Rule></Rules></SpecialList>";
var ofGone = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
ofGone.FromPreset(converter.ToModel(OfContent(goneContent))!);
Check("the list's preset: the rule with a condition whose def is gone does not come, the one next to it does", string.Join(", ", ofGone.rules.Select(ShowRule)), "protect[hediff:no:Nuzzle keep=1 Both/Any]");
var kindOfGone = new KindSettings();
kindOfGone.FromPreset(new KindPreset { ProtectRules = converter.ToModel(OfContent(goneContent))!.Rules });
Check("the kind's preset: the same rule is left out there too", string.Join(", ", kindOfGone.specialRules.protectRules.rules.Select(ShowRule)), "protect[hediff:no:Nuzzle keep=1 Both/Any]");
Check("and neither writes an error or a warning to the log", Log.Errors.Count, 0);
Check("nor a message", Log.Messages.Count, 0);

Console.WriteLine("whom a rule matches");
Pawn PawnOf(Gender gender, bool adult, params HediffDef[] hediffs) => new()
{
    gender = gender,
    ageTracker = new() { CurLifeStage = new() { reproductive = adult } },
    health = new() { hediffSet = new() { hediffs = [.. hediffs.Select(def => new Hediff { def = def })] } }
};
var male = PawnOf(Gender.Male, true, nuzzle);
var female = PawnOf(Gender.Female, true, nuzzle);
var bareFemale = PawnOf(Gender.Female, true);
var youngFemale = PawnOf(Gender.Female, false, nuzzle);
var sickMale = PawnOf(Gender.Male, true, flu);
var kindPawns = new List<Pawn> { male, female, bareFemale, youngFemale };
string Where(IEnumerable<Pawn> kept) => string.Join(", ", kept.Select(p => kindPawns.IndexOf(p)));

var protect = new ConditionProtectRule { condition = HasTrait(nuzzle), keepCount = 1, genderScope = GenderScope.Female };
Check("keeps the first N of its sex, in the order given", Where(protect.SelectProtected(kindPawns)), "1");
protect.keepCount = 3;
Check("fewer fit than N: all that fit", Where(protect.SelectProtected(kindPawns)), "1, 3");
protect.keepCount = 0;
Check("N is 0: none", protect.SelectProtected(kindPawns).Count, 0);
protect.keepCount = 1;
protect.ageScope = AgeScope.Young;
Check("narrowed to the young", Where(protect.SelectProtected(kindPawns)), "3");

// «Условие без черты»: the rule keeps the first N of its sex, whatever traits the animals carry.
var withoutTrait = new ConditionProtectRule { condition = new UnconditionalCondition(), keepCount = 2, genderScope = GenderScope.Female };
Check("the condition without a trait: the first N of the sex, whatever traits they carry", Where(withoutTrait.SelectProtected(kindPawns)), "1, 2");
withoutTrait.keepCount = 3;
Check("the condition without a trait: fewer fit than N — all that fit", Where(withoutTrait.SelectProtected(kindPawns)), "1, 2, 3");
withoutTrait.genderScope = GenderScope.Male;
Check("the condition without a trait: the males alone", Where(withoutTrait.SelectProtected(kindPawns)), "0");
withoutTrait.genderScope = GenderScope.Female;
withoutTrait.ageScope = AgeScope.Young;
Check("the condition without a trait: narrowed to the young females", Where(withoutTrait.SelectProtected(kindPawns)), "3");
withoutTrait.keepCount = 0;
Check("the condition without a trait: N is 0 — none", withoutTrait.SelectProtected(kindPawns).Count, 0);

var cull = new ConditionCullRule { condition = HasTrait(nuzzle) };
Check("an animal with the trait matches", cull.Matches(male), true);
Check("one without it does not", cull.Matches(bareFemale), false);
Check("no pawn is no match", cull.Matches(null), false);
cull.condition!.ChangeVariant();
Check("the condition's variant turned: now the ones without the trait match", $"{cull.Matches(male)}/{cull.Matches(bareFemale)}/{cull.Matches(sickMale)}", "False/True/True");
cull.condition = new DiseaseCondition { disease = flu };
Check("a disease condition", $"{cull.Matches(sickMale)}/{cull.Matches(male)}", "True/False");
cull.ageScope = AgeScope.Adult;
cull.genderScope = GenderScope.Female;
Check("the rule's scope narrows its condition", $"{cull.Matches(sickMale)}/{cull.Matches(female)}", "False/False");
var broken = new ConditionCullRule();
Check("a rule without a condition is a missing def and matches nothing", $"{broken.HasNullDef}/{broken.Matches(male)}", "True/False");
Check("a condition without its def is too", new ConditionCullRule { condition = new TraitCondition() }.HasNullDef, true);
Check("the label is the condition's", new ConditionCullRule { condition = HasTrait(nuzzle) }.Label, "ASM.CondHasTrait[Nuzzle]");
Check("and a missing one's is the placeholder", broken.Label, "?");

Console.WriteLine("a replaced condition");
var rule = new ConditionProtectRule { condition = HasTrait(nuzzle), keepCount = 4, ageScope = AgeScope.Adult };
var taken = rule.WithConditions([new DiseaseCondition { disease = flu }, new DiseaseCondition { has = false, disease = flu }, HasTrait(nuzzle)]).ToList();

Check("a copy for each condition, each with the rule's scope", string.Join(", ", taken.Select(ShowRule)),
    "protect[disease:has:Flu keep=4 Adult/Any], protect[disease:no:Flu keep=4 Adult/Any], protect[trait:has:Nuzzle keep=4 Adult/Any]");
Check("the rule itself is left as it was", ShowRule(rule), "protect[trait:has:Nuzzle keep=4 Adult/Any]");

Console.WriteLine("«Несколько правил» — the slaughter list with the protection rules");
Console.WriteLine("«Разные полы — разные правила» — a rule takes the animals of its sex alone");
// Vanilla's stages of a kind: a baby and a juvenile that cannot breed, an adult that can; a kind without sexes, and
// the kinds the game makes as one sex. The cows are adult females of one age: nothing tells one from another but the
// hediffs, and nothing below depends on the order of equals.
ThingDef Kind(string name, bool hasGenders = true, Gender forceGender = Gender.None, params bool[] stages)
{
    var def = new ThingDef { defName = name, label = name.ToLowerInvariant() };
    def.race = new RaceProperties
    {
        hasGenders = hasGenders,
        forceGender = forceGender,
        lifeStageAges = [.. stages.Select(flag => new LifeStageAge { def = new RimWorld.LifeStageDef { reproductive = flag } })]
    };
    return def;
}

var cow = GenDefDatabase.Register(Kind("Cow", stages: [false, false, true]));
var hen = Kind("Hen", stages: [false, false, true]);
var lumen = Kind("Lumen", hasGenders: false, stages: [false, false, true]);
var insect = Kind("Insect", stages: [false, false, false]);
var queen = Kind("Queen", forceGender: Gender.Female, stages: [false, false, true]);
var stallion = Kind("Stallion", forceGender: Gender.Male, stages: [false, false, true]);
RimWorld.HediffDefOf.Pregnant = new HediffDef { defName = "Pregnant", label = "pregnant" };
RimWorld.PawnRelationDefOf.Bond = new RimWorld.PawnRelationDef { defName = "Bond", label = "bond" };
var nextId = 1;

// A colony animal of the kind, an adult of five years.
Pawn Animal(ThingDef kind, string name, Gender gender, params HediffDef[] hediffs)
{
    var pawn = new Pawn
    {
        def = kind,
        LabelShort = name,
        gender = gender,
        thingIDNumber = nextId++,
        health = new() { hediffSet = new() { hediffs = [.. hediffs.Select(hediff => new Hediff { def = hediff })] } }
    };
    pawn.ageTracker.AgeBiologicalTicks = (long)(5f * RimWorld.GenDate.TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = true;
    return pawn;
}

// The settings of a map holding one kind's settings; the kind's settings with its protection rules, or with a
// force-cull rule and its protection rules; the vanilla config of the kind (the limits, -1 — none).
SlaughterSettings SettingsOf(KindSettings kind)
{
    var settings = new SlaughterSettings();
    settings.kindSettings[cow] = kind;
    return settings;
}

KindSettings KindOf(params ConditionProtectRule[] keeping)
{
    var kind = new KindSettings();
    kind.specialRules.protectRules.Add(keeping);
    return kind;
}

KindSettings Culling(ConditionCullRule cullRule, params ConditionProtectRule[] keeping)
{
    var kind = new KindSettings();
    kind.specialRules.forceCullRules.Add([cullRule]);
    kind.specialRules.protectRules.Add(keeping);
    return kind;
}

AutoSlaughterConfig ConfigOf(int females = -1, int total = -1) => new() { animal = cow, maxFemales = females, maxTotal = total };

// The engine's list of the herd as the map component builds it, and its names whatever order equals came in.
List<Pawn> EngineList(List<Pawn> herd, SlaughterSettings settings, params AutoSlaughterConfig[] configs) =>
    SlaughterListBuilder.Build(herd, settings, new AutoSlaughterManager { configs = [.. configs] }, new SlaughterSelectionLog(false));

string Sorted(List<Pawn> list) => string.Join(", ", list.Select(pawn => pawn.LabelShort).OrderBy(label => label, StringComparer.Ordinal));

var cowP1 = Animal(cow, "P1", Gender.Female, nuzzle);
var cows = new List<Pawn> { cowP1, Animal(cow, "P2", Gender.Female), Animal(cow, "P3", Gender.Female) };
var twoRules = KindOf(new ConditionProtectRule { condition = HasTrait(nuzzle), keepCount = 1 }, new ConditionProtectRule { condition = new DiseaseCondition { has = false, disease = flu }, keepCount = 1 });
Check("two rules on one animal: it is protected once", SlaughterListBuilder.CountProtectedByRules(cows, SettingsOf(twoRules), cow), 1);
var byBucket = EngineList(cows, SettingsOf(twoRules), ConfigOf(females: 2));
Check("and it takes one place of its bucket's limit", $"{byBucket.Count}/{byBucket.Contains(cowP1)}", "1/False");

var bull = Animal(cow, "M", Gender.Male, nuzzle);
var cowF = Animal(cow, "F", Gender.Female, nuzzle);
var ofBothSexes = new List<Pawn> { bull, cowF };
var femalesOnly = new ConditionProtectRule { condition = HasTrait(nuzzle), keepCount = 2, genderScope = GenderScope.Female };
Check("a rule of the females with a free place takes no male", SlaughterListBuilder.CountProtectedByRules(ofBothSexes, SettingsOf(KindOf(femalesOnly)), cow), 1);
var onePerSex = KindOf(new ConditionProtectRule { condition = HasTrait(nuzzle), keepCount = 1, genderScope = GenderScope.Female }, new ConditionProtectRule { condition = HasTrait(nuzzle), keepCount = 1, genderScope = GenderScope.Male });
Check("two rules, one per sex, hold both", SlaughterListBuilder.CountProtectedByRules(ofBothSexes, SettingsOf(onePerSex), cow), 2);
var bareBull = Animal(cow, "M2", Gender.Male);
var malesOnly = new ConditionProtectRule { condition = HasTrait(nuzzle), keepCount = 2, genderScope = GenderScope.Male };
Check("a rule of the males alone takes no female", SlaughterListBuilder.CountProtectedByRules([bareBull, cowF], SettingsOf(KindOf(malesOnly)), cow), 0);

Console.WriteLine("«Защищённых не бьют» — a protected animal stays out of the slaughter list");
var keepNuzzle = new ConditionProtectRule { condition = HasTrait(nuzzle), keepCount = 1 };
var byRule = SettingsOf(KindOf(keepNuzzle));
byBucket = EngineList(cows, byRule, ConfigOf(females: 2));
Check("not by the limits: another animal goes in its place", byBucket.Contains(cowP1), false);
Check("it counts toward its bucket's limit", byBucket.Count, 1);
var byTotal = EngineList(cows, byRule, ConfigOf(total: 2));
Check("and toward the total limit", $"{byTotal.Count}/{byTotal.Contains(cowP1)}", "1/False");
var cullNuzzle = new ConditionCullRule { condition = HasTrait(nuzzle) };
var culledWithProtection = Sorted(EngineList([cowP1], SettingsOf(Culling(cullNuzzle, keepNuzzle))));
var culledWithoutProtection = Sorted(EngineList([cowP1], SettingsOf(Culling(cullNuzzle))));
Check("nor by a force-cull rule; without the protection rule the same animal is culled by it", $"{culledWithProtection}/{culledWithoutProtection}", "/P1");

// The same with the condition without a trait: it holds the first animal of the herd, whatever its traits.
var keepWithoutTrait = new ConditionProtectRule { condition = new UnconditionalCondition(), keepCount = 1 };
var byRuleWithoutTrait = SettingsOf(KindOf(keepWithoutTrait));
byBucket = EngineList(cows, byRuleWithoutTrait, ConfigOf(females: 2));
Check("the condition without a trait: not by the limits — another animal goes in its place", byBucket.Contains(cowP1), false);
Check("the condition without a trait: it counts toward its bucket's limit", byBucket.Count, 1);
var byTotalWithoutTrait = EngineList(cows, byRuleWithoutTrait, ConfigOf(total: 2));
Check("the condition without a trait: and toward the total limit", $"{byTotalWithoutTrait.Count}/{byTotalWithoutTrait.Contains(cowP1)}", "1/False");
Check("the condition without a trait: nor by a force-cull rule", $"{Sorted(EngineList([cowP1], SettingsOf(Culling(cullNuzzle, keepWithoutTrait))))}/{culledWithoutProtection}", "/P1");

Console.WriteLine("«Защита сильнее» — protection wins over a force-cull rule");
var ofBothRules = new List<Pawn> { Animal(cow, "P1", Gender.Female, nuzzle, flu), Animal(cow, "P2", Gender.Female, nuzzle) };
var keepFlu = new ConditionProtectRule { condition = new DiseaseCondition { has = true, disease = flu }, keepCount = 1 };
Check("an animal of both a protection and a force-cull rule is not slaughtered", Sorted(EngineList(ofBothRules, SettingsOf(Culling(cullNuzzle, keepFlu)))), "P2");
Check("without the protection rule it is culled", Sorted(EngineList(ofBothRules, SettingsOf(Culling(cullNuzzle)))), "P1, P2");
Check("the condition without a trait: an animal of both a protection and a force-cull rule is not slaughtered", Sorted(EngineList(ofBothRules, SettingsOf(Culling(cullNuzzle, keepWithoutTrait)))), "P2");

Console.WriteLine("«Срез из пресета вида» — a kind's file read as one of the lists");
// The preset files of the run are in a folder of the temporary ones, of this run alone: another run, or what a fallen
// one left, keeps its own. The folder goes at the end of the block.
var folder = Path.Combine(Path.GetTempPath(), "asm-special-conditions-check", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
PresetEntry EntryOf(string name, PresetScope scope) => new() { name = name, path = Path.Combine(folder, name + ".xml"), date = DateTime.Now, scope = scope };
void WritePreset(PresetEntry entry, PresetFile preset) => File.WriteAllText(entry.path, PresetSerializer.Serialize(preset));
// The rules a preset gives the list as the list of the kind would take them; null when it gives none.
string Readable(PresetEntry entry, ThingDef target, SpecialListKind list)
{
    var dto = PresetRepository.ReadSpecialList(entry, target, list);

    if (dto == null)
    {
        return "null";
    }

    var slice = new SpecialRulesSet<ISpecialRule>(list);
    slice.FromPreset(dto, target);
    return string.Join(", ", slice.rules.Select(ShowRule));
}

var kindOfFile = new KindSettings();
kindOfFile.specialRules.protectRules.Add([new ConditionProtectRule { condition = HasTrait(nuzzle), keepCount = 2 }]);
kindOfFile.specialRules.forceCullRules.Add([new ConditionCullRule { condition = HasTrait(flu) }]);
kindOfFile.prioritySettings.Add(RuleBucket.AdultFemale, new PregnancyPriorityRule { has = true });
var kindEntry = EntryOf("kind", PresetScope.Kind);
WritePreset(kindEntry, new V2KindPresetConverter().ToFile(kindOfFile.ToPreset(cow), PresetScope.Kind));
Check("the kind's file as the protection list: its protection rules", Readable(kindEntry, cow, SpecialListKind.Protect), "protect[trait:has:Nuzzle keep=2 Both/Any]");
Check("as the force-cull list: its force-cull rules", Readable(kindEntry, cow, SpecialListKind.ForceCull), "cull[trait:has:Flu Both/Any]");

// Applying the slice: the list it was read for is replaced, the other list and the priorities stay.
string Priorities(KindSettings kind) => string.Join(", ", kind.prioritySettings.Get(RuleBucket.AdultFemale).Select(r => $"{r.GetType().Name}:{((PregnancyPriorityRule)r).has}"));
var kindOfWindow = new KindSettings();
kindOfWindow.specialRules.protectRules.Add([new ConditionProtectRule { condition = HasTrait(flu), keepCount = 3 }]);
kindOfWindow.specialRules.forceCullRules.Add([cullNuzzle]);
kindOfWindow.prioritySettings.Add(RuleBucket.AdultFemale, new PregnancyPriorityRule { has = false });
var applied = kindOfWindow.specialRules.protectRules.FromPreset(PresetRepository.ReadSpecialList(kindEntry, cow, SpecialListKind.Protect)!, cow);
Check("applying the slice replaces that list alone", $"{applied}: {ShowSettings(kindOfWindow.specialRules)} | {Priorities(kindOfWindow)}",
    "True: protect[trait:has:Nuzzle keep=2 Both/Any] || cull[trait:has:Nuzzle Both/Any] | PregnancyPriorityRule:False");

var kindOfHen = new KindSettings();
kindOfHen.specialRules.protectRules.Add([new ConditionProtectRule { condition = new DiseaseCondition { has = true, disease = flu }, keepCount = 1 }]);
var allEntry = EntryOf("all", PresetScope.All);
WritePreset(allEntry, new V2AllKindsPresetConverter().ToFile(new AllKindsPreset { Kinds = [kindOfFile.ToPreset(cow), kindOfHen.ToPreset(hen)] }, PresetScope.All));
Check("a preset of all kinds: this kind's own slice", $"{Readable(allEntry, cow, SpecialListKind.Protect)} | {Readable(allEntry, hen, SpecialListKind.Protect)}",
    "protect[trait:has:Nuzzle keep=2 Both/Any] | protect[disease:has:Flu keep=1 Both/Any]");
Check("a kind the file doesn't know: nothing", Readable(allEntry, lumen, SpecialListKind.Protect), "null");
Check("a kind whose list is empty: nothing", Readable(allEntry, hen, SpecialListKind.ForceCull), "null");
Directory.Delete(folder, true);

Console.WriteLine("«Пункт «Беременность» меню условий» — the add menus of the lists");
// The pregnancy entry of a list's add menu for the kind, as the menu shows it: nothing when the kind gets none, gray
// or plain.
string PregnancyEntry(ThingDef? animalDef, SpecialListKind list)
{
    var options = new List<FloatMenuOption>();
    new ConditionSpecialRulesSource().AddRuleOptions(options, list, animalDef!, _ => { });
    return string.Join(", ", options.Where(option => option.Label.Contains("Pregnancy")).Select(option => $"{option.GetType().Name}: {option.Label}"));
}

Check("a kind whose animals can get pregnant: the entry", PregnancyEntry(cow, SpecialListKind.Protect), "FloatMenuOption: ASM.CondGeneralPregnancy");
Check("a kind without a sex: no entry at all, gray or plain", PregnancyEntry(lumen, SpecialListKind.Protect), "");
Check("a kind with sexes but no stage to breed at: none", PregnancyEntry(insect, SpecialListKind.Protect), "");
Check("a kind the game makes males only: none", PregnancyEntry(stallion, SpecialListKind.Protect), "");
Check("one it makes females: the entry", PregnancyEntry(queen, SpecialListKind.Protect), "FloatMenuOption: ASM.CondGeneralPregnancy");
Check("no kind: the entry", PregnancyEntry(null, SpecialListKind.Protect), "FloatMenuOption: ASM.CondGeneralPregnancy");
Check("the force-cull list offers it too", PregnancyEntry(cow, SpecialListKind.ForceCull), "FloatMenuOption: ASM.CondGeneralPregnancy");
var menuOptions = new List<FloatMenuOption>();
var addedByEntry = new List<ISpecialRule>();
new ConditionSpecialRulesSource().AddRuleOptions(menuOptions, SpecialListKind.Protect, cow, addedByEntry.AddRange);
menuOptions.Single(option => option.Label == "ASM.CondGeneralPregnancy").action!.Invoke();
Check("the entry adds a protection rule of the condition pregnant, in its variant has", string.Join(", ", addedByEntry.Select(ShowRule)), "protect[pregnancy:has keep=1 Adult/Female]");

Console.WriteLine("«Условие без черты» — the entry without a condition: the protection list alone");
// The entry of a list's add menu for the kind, as the menu shows it: nothing when the kind gets none, gray or plain.
string UnconditionalEntry(ThingDef? animalDef, SpecialListKind list)
{
    var options = new List<FloatMenuOption>();
    new ConditionSpecialRulesSource().AddRuleOptions(options, list, animalDef!, _ => { });
    return string.Join(", ", options.Where(option => option.Label.Contains("Unconditional")).Select(option => $"{option.GetType().Name}: {option.Label}"));
}

Check("a kind with sexes: the entry in the protection list", UnconditionalEntry(cow, SpecialListKind.Protect), "FloatMenuOption: ASM.CondGeneralUnconditional");
Check("no kind: the entry", UnconditionalEntry(null, SpecialListKind.Protect), "FloatMenuOption: ASM.CondGeneralUnconditional");
Check("a kind without a sex: the entry", UnconditionalEntry(lumen, SpecialListKind.Protect), "FloatMenuOption: ASM.CondGeneralUnconditional");
Check("the force-cull list offers it not", UnconditionalEntry(cow, SpecialListKind.ForceCull), "");

// The first entry of a list's add menu: what the menu offers before everything else.
string FirstEntry(ThingDef? animalDef, SpecialListKind list)
{
    var options = new List<FloatMenuOption>();
    new ConditionSpecialRulesSource().AddRuleOptions(options, list, animalDef!, _ => { });
    return options[0].Label;
}
Check("the entry is the first in the add menu of the protection list — a kind with sexes", FirstEntry(cow, SpecialListKind.Protect), "ASM.CondGeneralUnconditional");
Check("the entry is the first in the add menu of the protection list — no kind", FirstEntry(null, SpecialListKind.Protect), "ASM.CondGeneralUnconditional");
Check("the entry is the first in the add menu of the protection list — a kind without a sex", FirstEntry(lumen, SpecialListKind.Protect), "ASM.CondGeneralUnconditional");
Check("the force-cull list's first entry is another", FirstEntry(cow, SpecialListKind.ForceCull), "ASM.CondGeneralPregnancy");

var unconditionalOptions = new List<FloatMenuOption>();
var addedUnconditional = new List<ISpecialRule>();
new ConditionSpecialRulesSource().AddRuleOptions(unconditionalOptions, SpecialListKind.Protect, cow, addedUnconditional.AddRange);
unconditionalOptions.Single(option => option.Label == "ASM.CondGeneralUnconditional").action!.Invoke();
Check("the entry adds a protection rule: «Оставлять» 1, «Любой» — the first of the condition's sexes", string.Join(", ", addedUnconditional.Select(ShowRule)), "protect[unconditional keep=1 Both/Any]");

// «Любой»: the rule keeps the first N animals of the kind, whatever their sex.
var anyPawns = new List<Pawn> { PawnOf(Gender.Male, true), PawnOf(Gender.Female, true), PawnOf(Gender.Male, true) };
var anyKeeps = new ConditionProtectRule { condition = new UnconditionalCondition(), keepCount = 2 };
Check("the condition without a trait with «Любой»: the first N, whatever their sex", anyKeeps.SelectProtected(anyPawns).Count, 2);
anyKeeps.keepCount = 5;
Check("the condition without a trait with «Любой»: fewer fit than N — all that fit", anyKeeps.SelectProtected(anyPawns).Count, 3);
anyKeeps.keepCount = 2;
anyKeeps.genderScope = GenderScope.Male;
Check("the condition without a trait with «Самцами»: the males alone", anyKeeps.SelectProtected(anyPawns).Count, 2);

// The replace menu of a rule's row (OpenReplaceMenu), as the row opens it: its entries, and the rules a chosen one brings.
string OpenReplaceMenu(ConditionSpecialRule of, ThingDef? kind, List<ISpecialRule> replaced)
{
    Find.WindowStack.Windows.Clear();
    typeof(ConditionSpecialRulesSource).GetMethod("OpenReplaceMenu", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [of, kind, (Action<IEnumerable<ISpecialRule>>)replaced.AddRange]);
    return Find.WindowStack.Windows.Count > 0 ? string.Join(", ", ((FloatMenu)Find.WindowStack.Windows[^1]).Options.Select(option => option.Label)) : "";
}

var toReplace = new ConditionProtectRule { condition = HasTrait(nuzzle), keepCount = 4, ageScope = AgeScope.Adult };
Check("the replace menu of a protection rule's row offers it", OpenReplaceMenu(toReplace, cow, []).Contains("ASM.CondGeneralUnconditional"), true);
var replacedUnconditional = new List<ISpecialRule>();
OpenReplaceMenu(toReplace, cow, replacedUnconditional);
((FloatMenu)Find.WindowStack.Windows[^1]).Options.Single(option => option.Label == "ASM.CondGeneralUnconditional").action!.Invoke();
Check("a chosen entry takes a copy of the rule — its count, its age and its sex", string.Join(", ", replacedUnconditional.Select(ShowRule)), "protect[unconditional keep=4 Adult/Any]");
Check("the rule itself is left as it was", ShowRule(toReplace), "protect[trait:has:Nuzzle keep=4 Adult/Any]");
Check("the replace menu of a force-cull rule's row offers it not", OpenReplaceMenu(new ConditionCullRule { condition = HasTrait(nuzzle) }, cow, []).Contains("ASM.CondGeneralUnconditional"), false);
Check("the entry is the first in the replace menu of a protection rule's row", OpenReplaceMenu(toReplace, cow, []).Split(", ")[0], "ASM.CondGeneralUnconditional");
Check("the entry is the first in the replace menu of a protection rule's row — a kind without a sex", OpenReplaceMenu(toReplace, lumen, []).Split(", ")[0], "ASM.CondGeneralUnconditional");
Find.WindowStack.Windows.Clear();

// The label's tip (GetConditionTip): what the condition tells about itself, without the line about the click.
var unconditionalTip = typeof(ConditionSpecialRulesSource).GetMethod("GetConditionTip", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [new ConditionProtectRule { condition = new UnconditionalCondition() }]);
Check("the label's tip of the condition without a trait has no line about the click", unconditionalTip, ASMKeys.CondUnconditionalTip.Translate().Resolve());
Check("and the condition has no variant to click for", new UnconditionalCondition().HasVariant, false);

// A force-cull rule of the condition reaches the force-cull list from a file made by hand or from a save: the list
// leaves it out when it is read, with a line in the log, and reads the rules next to it as usual.
var foreignContent = "<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\"><Condition xsi:type=\"UnconditionalCondition\" /></Rule><Rule xsi:type=\"ConditionCull\"><Condition xsi:type=\"DiseaseCondition\"><Has>false</Has><Disease>Flu</Disease></Condition></Rule></Rules></SpecialList>";
Log.Messages.Clear();
Log.Errors.Clear();
var foreignList = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
foreignList.FromPreset(converter.ToModel(OfContent(foreignContent))!, cow);
Check("a force-cull rule of the condition without a trait, from a file: left out, the rule next to it read", string.Join(", ", foreignList.rules.Select(ShowRule)), "cull[disease:no:Flu Both/Any]");
Check("with a line in the log and no error", $"{Log.Messages.Count}/{Log.Errors.Count}", "1/0");
var foreignKind = new KindSettings();
foreignKind.FromPreset(new KindPreset { Priorities = new PrioritySettingsPreset(), ForceCullRules = converter.ToModel(OfContent(foreignContent))!.Rules }, cow);
Check("the kind's preset: the same", string.Join(", ", foreignKind.specialRules.forceCullRules.rules.Select(ShowRule)), "cull[disease:no:Flu Both/Any]");
var foreignSaved = new SpecialRulesSettings();
foreignSaved.forceCullRules.Add([new ConditionCullRule { condition = new UnconditionalCondition() }, new ConditionCullRule { condition = new DiseaseCondition { has = false, disease = flu } }]);
Log.Messages.Clear();
Log.Errors.Clear();
Check("from a save: the rule is left out too", ShowSettings(Load(Save(foreignSaved)["<save>".Length..^"</save>".Length])), " || cull[disease:no:Flu Both/Any]");
Check("from a save: with a line in the log and no error", $"{Log.Messages.Count}/{Log.Errors.Count}", "1/0");

Console.WriteLine("«Общая вкладка» — the lists of the tab, their add menus and the notices");
const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
var tabType = typeof(SpecialSettingsTab);
// The add menu a list's add button opens, as the section builds it.
string OpenAddMenu(object section)
{
    Find.WindowStack.Windows.Clear();
    section.GetType().GetMethod("OpenAddMenu", hidden)!.Invoke(section, null);
    return string.Join(", ", ((FloatMenu)Find.WindowStack.Windows[^1]).Options.Select(option => option.Label));
}

string NoticesOf(SpecialSettingsTab tab) => string.Join(", ", ((List<TaggedString>)tabType.GetField("missingModNotices", hidden)!.GetValue(tab)!).Select(notice => notice.RawText));

var present = new RecordingSource("Present");
ServiceRegistry.Add<ISpecialRulesSource>(present);
ServiceRegistry.Add<ISpecialRulesSource>(new ConditionSpecialRulesSource());
var firstTab = new SpecialSettingsTab(new KindSettings(), cow);
var sections = tabType.GetFields(hidden)
    .Where(field => field.FieldType.IsGenericType && field.FieldType.GetGenericTypeDefinition() == typeof(SpecialRulesListSection<>))
    .Select(field => field.FieldType.GetGenericArguments()[0].Name);
Check("the tab is two lists of the mod — protection and force cull", string.Join(", ", sections), "IProtectRule, ISpecialRule");
var protectSection = tabType.GetField("protectList", hidden)!.GetValue(firstTab)!;
var forceCullSection = tabType.GetField("forceCullList", hidden)!.GetValue(firstTab)!;
var protectMenu = OpenAddMenu(protectSection);
var forceCullMenu = OpenAddMenu(forceCullSection);
Check("the add menu of each list is the available sources' entries, for that list",
    $"{string.Join(",", present.Asked)}/{protectMenu.Contains("Present")}/{protectMenu.Contains("ASM.CondGeneralPregnancy")}/{forceCullMenu.Contains("Present")}/{forceCullMenu.Contains("ASM.CondGeneralPregnancy")}/{protectMenu.Contains("ASM.CondGeneralUnconditional")}/{forceCullMenu.Contains("ASM.CondGeneralUnconditional")}",
    "Protect,ForceCull/True/True/True/True/True/False");
Check("a tab without a source that has nothing: no notices", NoticesOf(firstTab), "");

// A source whose mod is missing joins after the first tab was built: the lists of the tab built next never ask it.
var missing = new RecordingSource("Missing", available: false);
ServiceRegistry.Add<ISpecialRulesSource>(missing);
var secondTab = new SpecialSettingsTab(new KindSettings(), cow);
OpenAddMenu(tabType.GetField("protectList", hidden)!.GetValue(secondTab)!);
OpenAddMenu(tabType.GetField("forceCullList", hidden)!.GetValue(secondTab)!);
Check("a source without content is asked for no entries", string.Join(",", missing.Asked), "");
Check("and its notice is on the tab, once", NoticesOf(secondTab), "Missing");

Console.WriteLine("the genetic disease condition (ASM-0150)");
{
    var hybridKind = new ThingDef { defName = "HybridKind" };
    hybridKind.comps.Add(new CompProperties { compClass = typeof(GeneticRim.CompApplyAgeDiseases) });
    var plainKind = new ThingDef { defName = "PlainKind" };
    var necrosis = new HediffDef { defName = "GR_MuscleNecrosis", label = "muscle necrosis", makesSickThought = true };
    DefDatabase<HediffDef>.AllDefsListForReading.Add(necrosis);
    var sick = new Pawn { gender = Gender.Female, ageTracker = new() { CurLifeStage = new() { reproductive = true } }, health = new() { hediffSet = new() { hediffs = [new Hediff { def = necrosis }] } } };
    var well = new Pawn { gender = Gender.Female, ageTracker = new() { CurLifeStage = new() { reproductive = true } } };
    var gdProtect = new ConditionProtectRule { condition = new GeneticDiseaseCondition(), keepCount = 1 };
    var gdCull = new ConditionCullRule { condition = new GeneticDiseaseCondition() };
    Check("Условие по генетическому заболеванию: in the protection list «has» keeps the sick hybrid and lets the well one go", $"{gdProtect.Matches(sick)}/{gdProtect.Matches(well)}", "True/False");
    Check("Условие по генетическому заболеванию: in the force-cull list too — one condition for both lists", $"{gdCull.Matches(sick)}/{gdCull.Matches(well)}", "True/False");
    Check("Условие по генетическому заболеванию: the rule is described by its condition's name and variant", ShowRule(gdProtect), "protect[geneticDisease:has keep=1 Both/Any]");
    gdProtect.condition.ChangeVariant();
    Check("Условие по генетическому заболеванию: a click on the label switches the variant", ShowRule(gdProtect), "protect[geneticDisease:no keep=1 Both/Any]");
    var gdSaved = new SpecialRulesSettings();
    gdSaved.protectRules.Add([new ConditionProtectRule { condition = new GeneticDiseaseCondition { has = false }, keepCount = 1 }]);
    gdSaved.forceCullRules.Add([new ConditionCullRule { condition = new GeneticDiseaseCondition() }]);
    var gdText = Save(gdSaved);
    Check("Условие по генетическому заболеванию: the save names the condition's class and writes its one attribute «has»", gdText.Contains("ASM.GeneticDiseaseCondition") && gdText.Contains("<has>False</has>"), true);
    Check("Условие по генетическому заболеванию: it loads as it was saved", ShowSettings(Load(gdText.Substring("<save>".Length, gdText.Length - "<save></save>".Length))), "protect[geneticDisease:no keep=1 Both/Any] || cull[geneticDisease:has Both/Any]");
    var gdNoAttribute = gdText.Replace("<has>False</has>", "");
    Check("Условие по генетическому заболеванию: a save without the attribute reads as «has»", ShowSettings(Load(gdNoAttribute.Substring("<save>".Length, gdNoAttribute.Length - "<save></save>".Length))), "protect[geneticDisease:has keep=1 Both/Any] || cull[geneticDisease:has Both/Any]");
    var gdConverter = new V2SpecialListPresetConverter();
    var gdFile = gdConverter.ToFile(gdSaved.protectRules.ToPreset(), PresetScope.SpecialList);
    Check("Условие по генетическому заболеванию: the file form names the type GeneticDiseaseCondition and carries the variant", Tidy(gdFile.Content).Contains("xsi:type=\"GeneticDiseaseCondition\"") && Tidy(gdFile.Content).Contains("<Has>false</Has>"), true);
    var gdSavedHas = new SpecialRulesSettings();
    gdSavedHas.protectRules.Add([new ConditionProtectRule { condition = new GeneticDiseaseCondition(), keepCount = 1 }]);
    var gdFileHas = gdConverter.ToFile(gdSavedHas.protectRules.ToPreset(), PresetScope.SpecialList);
    Check("Условие по генетическому заболеванию: the file writes the element Has for both variants of GeneticDiseaseCondition — «has» and «has not»", Tidy(gdFileHas.Content).Contains("<Has>true</Has>") && Tidy(gdFile.Content).Contains("<Has>false</Has>"), true);
    var gdSet = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
    Check("Условие по генетическому заболеванию: the list preset of the file applies", gdSet.FromPreset(gdConverter.ToModel(gdFile)!), true);
    Check("Условие по генетическому заболеванию: as the rule that was saved", string.Join(", ", gdSet.rules.Select(ShowRule)), "protect[geneticDisease:no keep=1 Both/Any]");
    var gdKindSet = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
    gdKindSet.FromPreset(gdConverter.ToModel(gdFile)!, hybridKind);
    var gdPlainSet = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
    gdPlainSet.FromPreset(gdConverter.ToModel(gdFile)!, plainKind);
    Check("Условие по генетическому заболеванию: the kind's preset brings the rule to a hybrid and not to a kind without the mod's component", $"{gdKindSet.rules.Count}/{gdPlainSet.rules.Count}", "1/0");
    var gdToReplace = new ConditionProtectRule { condition = new GeneticDiseaseCondition(), keepCount = 2, ageScope = AgeScope.Adult };
    Check("Условие по генетическому заболеванию: the replace menu of a protection rule's row offers it to a hybrid", OpenReplaceMenu(gdToReplace, hybridKind, []).Contains("ASM.CondGeneralGeneticDisease"), true);
    Check("Условие по генетическому заболеванию: …and to a kind without the component — not, gray or plain", OpenReplaceMenu(gdToReplace, plainKind, []).Contains("ASM.CondGeneralGeneticDisease"), false);
    var gdReplaced = new List<ISpecialRule>();
    OpenReplaceMenu(gdToReplace, hybridKind, gdReplaced);
    ((FloatMenu)Find.WindowStack.Windows[^1]).Options.Single(option => option.Label == "ASM.CondGeneralGeneticDisease").action!.Invoke();
    Check("Условие по генетическому заболеванию: a chosen entry brings the «has» condition and keeps the rule's count and age", string.Join(", ", gdReplaced.Select(ShowRule)), "protect[geneticDisease:has keep=2 Adult/Any]");
    Check("Условие по генетическому заболеванию: the rule itself is left as it was", ShowRule(gdToReplace), "protect[geneticDisease:has keep=2 Adult/Any]");
    Check("Условие по генетическому заболеванию: the replace menu of a force-cull rule's row offers it too", OpenReplaceMenu(new ConditionCullRule { condition = new GeneticDiseaseCondition() }, hybridKind, []).Contains("ASM.CondGeneralGeneticDisease"), true);
    Find.WindowStack.Windows.Clear();

}

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

// An integration's contribution to the lists, in place of one: remembers the lists it is asked for and brings one entry
// to each; without content it brings its notice alone.
sealed class RecordingSource(string name, bool available = true) : ISpecialRulesSource
{
    public readonly List<string> Asked = [];

    public bool Available => available;

    public TaggedString MissingModNotice => name;

    public float DrawHeader(SpecialListKind list, ThingDef animalDef, float x, float y, float width) => 0f;

    public void AddRuleOptions(List<FloatMenuOption> options, SpecialListKind list, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> add)
    {
        Asked.Add(list.ToString());
        options.Add(new FloatMenuOption(name, () => add([])));
    }

    public bool DrawRowContent(UnityEngine.Rect content, ISpecialRule rule, ThingDef animalDef, Action<IEnumerable<ISpecialRule>> replace) => false;
}

// The component class of Vanilla Genetics Expanded that applies the genetic diseases — a stand-in inside the harness: the
// mod's reader knows the class by its full name alone, so a kind's comps may name this one (ASM-0150).
namespace GeneticRim
{
    public class CompApplyAgeDiseases : ThingComp
    {
    }
}
