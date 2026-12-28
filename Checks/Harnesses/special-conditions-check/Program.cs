// The condition rules of the special lists, run on the real mod and integration assemblies outside the game: what a
// save of each format loads into — the current one, the branch's trait rules by their class names, main's elements
// without one — what such a rule writes back, its file form in the V2 presets (the new one, and the trait one it
// replaces), whom it matches, and how a replaced condition splits the rule. Not here: the tab's drawing and the
// add menus — they are the engine's. The game's assembly is a stand-in with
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
    PregnancyCondition pregnancy => $"pregnancy:{(pregnancy.has ? "has" : "no")}",
    DiseaseAnyCondition any => $"anyDisease:{(any.has ? "has" : "no")}",
    HediffCondition hediff => $"hediff:{(hediff.has ? "has" : "no")}:{hediff.hediff?.defName}",
    TrainingCondition training => $"training:{(training.has ? "has" : "no")}:{training.trainable?.defName}",
    TrainingGeneralCondition level => $"trainingLevel:{level.type}",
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

TraitPriorityRule Has(HediffDef trait) => new() { has = true, trait = trait };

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

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;
