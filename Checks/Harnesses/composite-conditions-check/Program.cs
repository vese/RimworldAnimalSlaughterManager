// The composite condition of the special rules, run on the real mod and integration assemblies outside the game:
// whom it matches, its labels, the age groups and sexes it lets a rule take, the copy, the tidying after a removal,
// its save tree and V2 file form (nested as the conditions are), what a save drops, the add menu and the replace
// button's menu that offer it, and the editor's own logic — its groups, its handing the composite to the rule, its
// telling the rule of an edit, its tidying — called the way its buttons call it. Not here: the drawing of the editor
// and of a row.
// The game's assembly is a stand-in (asm-stub): the Scribe the conditions reach, menus that keep their options, a
// window stack; the integration's is a stand-in too.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Serialization;
using ASM;
using RimWorld;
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

// The registrations the game runs from the mod's static constructors: the core's two, then the integration's with ATS
// running.
RuntimeHelpers.RunClassConstructor(typeof(KindPrioritySettingsRegistration).TypeHandle);
RuntimeHelpers.RunClassConstructor(typeof(SpecialSettingsRegistration).TypeHandle);
ModsConfig.Active.Add(AnimalTraitsSystemRegistration.PackageId);
RuntimeHelpers.RunClassConstructor(typeof(AnimalTraitsSystemRegistration).TypeHandle);

void ListDefs(params HediffDef[] defs)
{
    DefDatabase<HediffDef>.AllDefsListForReading.Clear();
    DefDatabase<HediffDef>.AllDefsListForReading.AddRange(defs);
}

Pawn Carrying(params HediffDef[] carries) => new()
{
    health = new() { hediffSet = new() { hediffs = [.. carries.Select(def => new Hediff { def = def })] } }
};

string YesNo(params bool[] values) => string.Join("/", values.Select(value => value ? "True" : "False"));

string Show(SpecialListCondition condition) => condition switch
{
    CompositeCondition composite => $"{(composite.mode == CompositeMode.All ? "all" : "any")}[{string.Join(", ", composite.conditions.Select(Show))}]",
    HediffCondition hediff => $"hediff:{(hediff.has ? "has" : "no")}:{hediff.hediff?.defName}",
    HediffAnyCondition any => $"any:{(any.has ? "has" : "no")}:{any.kind}",
    PregnancyCondition pregnancy => $"pregnant:{(pregnancy.has ? "has" : "no")}",
    Probe probe => probe.Name,
    _ => condition.GetType().Name
};

string ShowSpecial(ISpecialRule rule) => rule switch
{
    ConditionProtectRule protect => $"protect[{Show(protect.condition!)} keep={protect.keepCount} {protect.ageScope}/{protect.genderScope}]",
    ConditionCullRule cull => $"cull[{Show(cull.condition!)} {cull.ageScope}/{cull.genderScope}]",
    _ => "OTHER:" + rule.GetType().Name
};

// The age groups and the sexes a condition lets a rule take, joined.
string Scopes(SpecialListCondition condition) => $"{string.Join(",", condition.AgeScopes)}|{string.Join(",", condition.GenderScopes)}";

const string Every = "Both,Adult,Young|Any,Male,Female";

CompositeCondition Group(CompositeMode mode, params SpecialListCondition[] conditions) => new() { mode = mode, conditions = [.. conditions] };

HediffCondition Has(HediffDef hediff) => new() { has = true, hediff = hediff };
HediffCondition HasNot(HediffDef hediff) => new() { has = false, hediff = hediff };
HediffAnyCondition Any(HediffAnyConditionKind kind, bool has = true) => new() { has = has, kind = kind };

var cut = GenDefDatabase.Register(new HediffDef { defName = "Cut", label = "cut", hediffClass = typeof(Hediff_Injury) });
var pegLeg = GenDefDatabase.Register(new HediffDef { defName = "PegLeg", label = "peg leg", countsAsAddedPartOrImplant = true, hediffClass = typeof(Hediff_AddedPart) });
ListDefs(cut, pegLeg, GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_Nuzzle", label = "nuzzle" }));

Console.WriteLine("whom it matches");
var wounded = Carrying(cut, pegLeg);
var cutOnly = Carrying(cut);
var legOnly = Carrying(pegLeg);
var sound = Carrying();
var all = Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury), Any(HediffAnyConditionKind.Implant));
Check("«all»: both, one of them, the other, none, no pawn", YesNo(all.Matches(wounded), all.Matches(cutOnly), all.Matches(legOnly), all.Matches(sound), all.Matches(null)), "True/False/False/False/False");
var any = Group(CompositeMode.Any, Any(HediffAnyConditionKind.Injury), Any(HediffAnyConditionKind.Implant));
Check("«any»: both, one of them, the other, none, no pawn", YesNo(any.Matches(wounded), any.Matches(cutOnly), any.Matches(legOnly), any.Matches(sound), any.Matches(null)), "True/True/True/False/False");
var nested = Group(CompositeMode.All, Group(CompositeMode.Any, Any(HediffAnyConditionKind.Injury), Any(HediffAnyConditionKind.Implant)), HasNot(cut));
Check("a group inside a group: «any» of two, and not the cut", YesNo(nested.Matches(legOnly), nested.Matches(cutOnly), nested.Matches(wounded)), "True/False/False");
Check("a condition by one hediff inside: «has it not» turns as anywhere", YesNo(Group(CompositeMode.All, HasNot(cut)).Matches(sound), Group(CompositeMode.All, Has(cut)).Matches(sound)), "True/False");
Check("the two states of an injury stay apart inside a composite", YesNo(
    Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury), Any(HediffAnyConditionKind.LastingInjury, false)).Matches(cutOnly),
    Group(CompositeMode.All, Any(HediffAnyConditionKind.LastingInjury), Any(HediffAnyConditionKind.Injury, false)).Matches(cutOnly)), "True/False");
var empty = Group(CompositeMode.All);
Check("an empty one has no def and matches nothing", $"{empty.HasNullDef}/{empty.Matches(wounded)}/{empty.HasConditions}", "True/False/False");
var withLost = Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury), new HediffCondition());
Check("one with a condition whose def is gone is a missing def and matches nothing", $"{withLost.HasNullDef}/{withLost.Matches(cutOnly)}", "True/False");
var withEmptyGroup = Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury), Group(CompositeMode.Any));
Check("an empty group inside means nothing: not a missing def, the other condition still decides", $"{withEmptyGroup.HasNullDef}/{withEmptyGroup.HasConditions}/{withEmptyGroup.Matches(cutOnly)}/{withEmptyGroup.Matches(sound)}", "False/True/True/False");
Check("in «any» too, and nested further", YesNo(Group(CompositeMode.Any, Any(HediffAnyConditionKind.Injury), Group(CompositeMode.All)).Matches(cutOnly), Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury), Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury), Group(CompositeMode.Any))).Matches(cutOnly)), "True/True");
Check("a special rule keeps matching while a group of its condition is still empty", new ConditionCullRule { condition = withEmptyGroup }.Matches(cutOnly), true);
var cull = new ConditionCullRule { condition = any };
Check("a lost condition inside, one that would match by itself: the composite matches nothing, whichever the mode", YesNo(Group(CompositeMode.All, new Probe("lost", "x", lost: true)).Matches(wounded), Group(CompositeMode.Any, new Probe("lost", "x", lost: true)).Matches(wounded)), "False/False");
Check("a special rule matches by its composite", YesNo(cull.Matches(legOnly), cull.Matches(sound)), "True/False");
Check("a special rule without a condition to test matches nothing", new ConditionCullRule { condition = empty }.Matches(wounded), false);

Console.WriteLine("labels");
var both = Group(CompositeMode.All, Has(cut), HasNot(pegLeg));
Check("the conditions joined by the mode", both.Label, "ASM.CondHas[Cut] ASM.CompositeAnd ASM.CondMissing[Peg leg]");
Check("a group inside in parentheses", nested.Label, "(ASM.CondInjuryAnyHas ASM.CompositeOr ASM.CondImplantAnyHas) ASM.CompositeAnd ASM.CondMissing[Cut]");
Check("what a row shows: the mode and the count", both.ShortLabel, "ASM.CompositeAllShort[2]");
Check("the other mode", any.ShortLabel, "ASM.CompositeAnyShort[2]");
Check("how many conditions there are to test, nested or not", $"{both.LeafCount}/{nested.LeafCount}/{empty.LeafCount}", "2/3/0");
Check("nothing to show yet", Group(CompositeMode.All).Label, "?");

Console.WriteLine("the age groups and the sexes it lets a rule take");
var adultMales = new Probe("adult-males", "x", ages: [AgeScope.Adult], sexes: [GenderScope.Male]);
var youngFemales = new Probe("young-females", "x", ages: [AgeScope.Young], sexes: [GenderScope.Female], tip: "ASM.WhyYoungFemales");
var pregnant = new PregnancyCondition();
Check("a composite with nothing to test takes every age and sex", Scopes(Group(CompositeMode.All)), Every);
Check("an empty one in «any» too", Scopes(Group(CompositeMode.Any)), Every);
Check("«all» of conditions that narrow nothing: every age and sex", Scopes(Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury), Has(cut))), Every);
Check("«all» keeps what every condition takes", Scopes(Group(CompositeMode.All, adultMales, Any(HediffAnyConditionKind.Injury))), "Adult|Male");
Check("«all» of two that share nothing: nothing, which a rule reads as every", Scopes(Group(CompositeMode.All, adultMales, youngFemales)), "|");
Check("«any» of two: what either takes, widest first", Scopes(Group(CompositeMode.Any, adultMales, youngFemales)), "Adult,Young|Male,Female");
Check("«any» with a condition that narrows nothing beside: every age and sex", Scopes(Group(CompositeMode.Any, adultMales, Any(HediffAnyConditionKind.Injury))), Every);
Check("the order is that of the widest list, not of the condition's own", Scopes(Group(CompositeMode.Any, new Probe("young-first", "x", ages: [AgeScope.Young, AgeScope.Adult]))), "Adult,Young|Any,Male,Female");
Check("an empty group inside takes every age and sex", Scopes(Group(CompositeMode.All, adultMales, Group(CompositeMode.Any))), "Adult|Male");
Check("a nested group is one condition: «all» of «any»", Scopes(Group(CompositeMode.All, Group(CompositeMode.Any, adultMales, youngFemales), Has(cut))), "Adult,Young|Male,Female");
Check("«any» of «all» and a condition: what the group takes beside", Scopes(Group(CompositeMode.Any, Group(CompositeMode.All, adultMales, youngFemales), Has(cut))), Every);
Check("pregnancy and an injury in «all»: adult females", Scopes(Group(CompositeMode.All, pregnant, Any(HediffAnyConditionKind.Injury))), "Adult|Female");
Check("in «any»: every age and sex", Scopes(Group(CompositeMode.Any, pregnant, Any(HediffAnyConditionKind.Injury))), Every);
Check("«any» of pregnancy and not-pregnancy: adult females", Scopes(Group(CompositeMode.Any, pregnant, new PregnancyCondition { has = false })), "Adult|Female");
Check("the tip is what the first condition that narrows says", Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury), pregnant).ScopeTip, "ASM.CondPregnantScopeTip");
Check("the first of two tips", Group(CompositeMode.All, pregnant, youngFemales).ScopeTip, "ASM.CondPregnantScopeTip");
Check("the other order gives the other first", Group(CompositeMode.All, youngFemales, pregnant).ScopeTip, "ASM.WhyYoungFemales");
Check("a tip from inside a nested group", Group(CompositeMode.All, Group(CompositeMode.All, pregnant), Has(cut)).ScopeTip, "ASM.CondPregnantScopeTip");
Check("no tip when nothing narrows", Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury), Has(cut)).ScopeTip, null);
Check("a new rule by a composite gets the widest age and sex the composite takes", ShowSpecial(ConditionSpecialRule.For(SpecialListKind.Protect, Group(CompositeMode.All, pregnant, Any(HediffAnyConditionKind.Injury)))), "protect[all[pregnant:has, any:has:Injury] keep=1 Adult/Female]");
Check("in «any» every age and sex", ShowSpecial(ConditionSpecialRule.For(SpecialListKind.Protect, Group(CompositeMode.Any, pregnant, Any(HediffAnyConditionKind.Injury)))), "protect[any[pregnant:has, any:has:Injury] keep=1 Both/Any]");

Console.WriteLine("the copy");
var copy = (CompositeCondition)nested.Clone();
var copyGroup = (CompositeCondition)copy.conditions[0];
((HediffAnyCondition)copyGroup.conditions[1]).kind = HediffAnyConditionKind.LastingInjury;
((HediffAnyCondition)copyGroup.conditions[0]).has = false;
var version = SettingsChangeTracker.Version;
copy.SetMode(CompositeMode.Any);
Check("the copy is deep: the original keeps its conditions", Show(nested), "all[any[any:has:Injury, any:has:Implant], hediff:no:Cut]");
Check("and the copy its own", Show(copy), "any[any[any:no:Injury, any:has:LastingInjury], hediff:no:Cut]");
Check("a mode set is a change told", SettingsChangeTracker.Version - version, 1);

Console.WriteLine("tidying after a removal");
Check("an emptied group goes", Show(Group(CompositeMode.All, Has(cut), Group(CompositeMode.Any)).Simplify()), "all[hediff:has:Cut]");
Check("a group left with one condition gives it", Show(Group(CompositeMode.All, Has(cut), Group(CompositeMode.Any, HasNot(pegLeg))).Simplify()), "all[hediff:has:Cut, hediff:no:PegLeg]");
Check("a group of two stays", Show(Group(CompositeMode.All, Group(CompositeMode.Any, Any(HediffAnyConditionKind.Injury), Any(HediffAnyConditionKind.Implant))).Simplify()), "all[any[any:has:Injury, any:has:Implant]]");
Check("all the way down", Show(Group(CompositeMode.All, Has(cut), Group(CompositeMode.Any, Group(CompositeMode.All, Group(CompositeMode.Any, HasNot(pegLeg))))).Simplify()), "all[hediff:has:Cut, hediff:no:PegLeg]");
Check("a group of two inside a group of two stays inside", Show(Group(CompositeMode.All, Has(cut), Group(CompositeMode.Any, HasNot(pegLeg), Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury)))).Simplify()), "all[hediff:has:Cut, any[hediff:no:PegLeg, any:has:Injury]]");
Check("the one being edited stays a group with one condition", Show(Group(CompositeMode.All, Has(cut)).Simplify()), "all[hediff:has:Cut]");

Console.WriteLine("the save");
SpecialRulesSettings Load(string xml)
{
    var document = new System.Xml.XmlDocument();
    document.LoadXml("<save>" + xml + "</save>");
    var settings = new SpecialRulesSettings();
    ScribeTree.Load(document.DocumentElement!, settings.ExposeData);
    ScribeTree.PostLoadInit(settings.ExposeData);

    return settings;
}

// What there is under the save's root: what Load takes back.
string Save(SpecialRulesSettings settings) => ScribeTree.Save(settings.ExposeData).InnerXml;

var saved = new SpecialRulesSettings();
saved.forceCullRules.Add([new ConditionCullRule { condition = nested }]);
var savedXml = Save(saved);
Console.WriteLine("  " + savedXml);
Check("a composite is written by its class, its conditions as a list, a group inside the same way", savedXml,
    "<keepTraits /><forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.CompositeCondition\"><conditions><li Class=\"ASM.CompositeCondition\"><mode>Any</mode><conditions><li Class=\"ASM.HediffAnyCondition\" /><li Class=\"ASM.HediffAnyCondition\"><kind>Implant</kind></li></conditions></li><li Class=\"ASM.HediffCondition\"><has>False</has><hediff>Cut</hediff></li></conditions></condition></li></forceCullTraits>");
Check("and reads as it was written", string.Join(", ", Load(savedXml).forceCullRules.rules.Select(ShowSpecial)), "cull[all[any[any:has:Injury, any:has:Implant], hediff:no:Cut] Both/Any]");
CheckNoErrors("without an error in the log");

Check("a rule whose composite lost a condition's def is dropped on load", Load("<forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.CompositeCondition\"><mode>Any</mode><conditions><li Class=\"ASM.HediffCondition\"><has>true</has><hediff>Gone</hediff></li><li Class=\"ASM.HediffCondition\"><has>true</has><hediff>Cut</hediff></li></conditions></condition></li></forceCullTraits>").forceCullRules.rules.Count, 0);
Log.Errors.Clear();
Check("a rule whose composite is empty is dropped too", Load("<forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.CompositeCondition\"><mode>All</mode><conditions /></condition></li></forceCullTraits>").forceCullRules.rules.Count, 0);
Check("and one whose composite has no conditions node at all", Load("<forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.CompositeCondition\" /></li></forceCullTraits>").forceCullRules.rules.Count, 0);
CheckNoErrors("without an error in the log");
var savedScope = new SpecialRulesSettings();
savedScope.protectRules.Add([new ConditionProtectRule { condition = Group(CompositeMode.All, pregnant, Any(HediffAnyConditionKind.Injury)), ageScope = AgeScope.Adult, genderScope = GenderScope.Female }]);
Check("the scope the composite made is written as any other", Save(savedScope).Contains("<ageScope>Adult</ageScope><genderScope>Female</genderScope>"), true);
Check("a rule read with an age the composite does not take is brought to the widest it takes", ShowSpecial(Load("<keepTraits><li Class=\"ASM.ConditionProtectRule\"><condition Class=\"ASM.CompositeCondition\"><conditions><li Class=\"ASM.PregnancyCondition\" /></conditions></condition><ageScope>Young</ageScope></li></keepTraits>").protectRules.rules.Single()), "protect[all[pregnant:has] keep=1 Adult/Female]");
CheckNoErrors("without an error in the log");

Console.WriteLine("the V2 file form");
string Tidy(string xml) => Regex.Replace(xml.Replace(" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"", "").Replace(" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\"", "").Replace("<?xml version=\"1.0\" encoding=\"utf-16\"?>", ""), @"\r?\n\s*", "");
var converter = new V2SpecialListPresetConverter();
var file = converter.ToFile(saved.forceCullRules.ToPreset(), PresetScope.SpecialList);
Console.WriteLine("  " + Tidy(file.Content));
Check("the composite as the condition of a special rule, its conditions as conditions", Tidy(file.Content),
    "<SpecialList><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\" AgeScope=\"Both\" GenderScope=\"Any\"><Condition xsi:type=\"CompositeCondition\"><Mode>All</Mode><Conditions><Condition xsi:type=\"CompositeCondition\"><Mode>Any</Mode><Conditions><Condition xsi:type=\"HediffAnyCondition\"><Has>true</Has><Kind>Injury</Kind></Condition><Condition xsi:type=\"HediffAnyCondition\"><Has>true</Has><Kind>Implant</Kind></Condition></Conditions></Condition><Condition xsi:type=\"HediffCondition\"><Has>false</Has><Hediff>Cut</Hediff></Condition></Conditions></Condition></Rule></Rules></SpecialList>");
PresetFile OfContent(string content) => new() { Version = PresetFormat.CurrentVersion, Scope = PresetScope.SpecialList, Type = V2SpecialListPreset.FileTypeName, Content = content };
// What a special list's file comes to; one that does not read says so here instead of stopping the harness: the set
// would ask a null preset for its list.
string Read<T>(SpecialListKind list, string content) where T : class, ISpecialRule
{
    var set = new SpecialRulesSet<T>(list);

    return converter.ToModel(OfContent(content)) is { } model && set.FromPreset(model) ? string.Join(", ", set.rules.Select(ShowSpecial)) : "not read";
}
Check("there and back", Read<ISpecialRule>(SpecialListKind.ForceCull, file.Content), "cull[all[any[any:has:Injury, any:has:Implant], hediff:no:Cut] Both/Any]");
Check("a hand-written file: no mode reads as «all», an unknown one too; «has» left out is «has not»", Read<IProtectRule>(SpecialListKind.Protect, "<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>Protect</List><Rules><Rule xsi:type=\"ConditionProtect\" KeepCount=\"3\"><Condition xsi:type=\"CompositeCondition\"><Conditions><Condition xsi:type=\"HediffCondition\"><Has>true</Has><Hediff>Cut</Hediff></Condition><Condition xsi:type=\"CompositeCondition\"><Mode>Weird</Mode><Conditions><Condition xsi:type=\"HediffAnyCondition\"><Kind>Implant</Kind></Condition></Conditions></Condition></Conditions></Condition></Rule></Rules></SpecialList>"), "protect[all[hediff:has:Cut, all[any:no:Implant]] keep=3 Both/Any]");
CheckNoErrors("without an error in the log");
// A condition's file type is named «<kind>Condition» (Specs/presets.md), the composite's too: the name is the format's
// constant — on the file model and on the preset model — and it is what the file shows, fixed above.
Check("the composite's file model is one of the conditions', known to the serializer, and named as every condition's: «<kind>Condition»", $"{RuleConverters.FileTypes().Contains(typeof(V2CompositeConditionPreset))} | {(Attribute.GetCustomAttribute(typeof(V2CompositeConditionPreset), typeof(XmlTypeAttribute)) as XmlTypeAttribute)?.TypeName} | {(Attribute.GetCustomAttribute(typeof(CompositeConditionPreset), typeof(XmlRootAttribute)) as XmlRootAttribute)?.ElementName}", "True | CompositeCondition | CompositeCondition");

// Two heads of this branch named the composite's file type «Composite»: the one before the rework — a rule with rules
// inside, in a priority list; the one pushed before the review's fix — the condition of a rule of a special list. Neither
// format was released and no such file exists, so neither is read now: the serializer reports each with an error in the
// log, and what such a file comes to is fixed here. A file is read by the converter of its own type only — a priority
// list in a special list's envelope would be refused before the reading — so the priority list gets an envelope of its own.
Log.Errors.Clear();
var formerPriority = new V2PriorityListPresetConverter().ToModel(new() { Version = PresetFormat.CurrentVersion, Scope = PresetScope.PriorityList, Type = V2PriorityListPreset.FileTypeName, Content = "<PriorityList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Rules><Rule xsi:type=\"Composite\"><Mode>All</Mode><Conditions><Rule xsi:type=\"Hediff\"><Has>true</Has><Hediff>Cut</Hediff></Rule></Conditions></Rule></Rules></PriorityList>" });
Check("a priority list's file with the composite as a rule in it does not read", formerPriority == null, true);
Check("nor a special list's file that names the composite's type as the head before the fix did", Read<ISpecialRule>(SpecialListKind.ForceCull, "<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\"><Condition xsi:type=\"Composite\"><Mode>All</Mode><Conditions><Condition xsi:type=\"HediffAnyCondition\"><Has>true</Has><Kind>Injury</Kind></Condition></Conditions></Condition></Rule></Rules></SpecialList>"), "not read");
Check("each reported as unreadable: an error in the log for each, the type not recognised", Log.Errors.Count, 2);
Log.Errors.Clear();

Console.WriteLine("the notice of the kind");
var animalDef = new ThingDef();
Check("the first notice among the conditions, as they stand", Group(CompositeMode.All, new Probe("a", "ASM.CondHas[Cut]"), new Probe("b", "ASM.CondHas[Peg leg]", "ASM.TraitNotApplicableTip[Peg leg]"), new Probe("c", "ASM.CondHas[Flu]", "ASM.TraitNotApplicableTip[Flu]")).GetKindWarning(animalDef), "ASM.TraitNotApplicableTip[Peg leg]");
Check("none when no condition has one", Group(CompositeMode.All, Has(cut), Group(CompositeMode.Any, Any(HediffAnyConditionKind.Injury))).GetKindWarning(animalDef), null);

Console.WriteLine("the add menu and the editor");
var source = new ConditionSpecialRulesSource();
var options = new List<FloatMenuOption>();
var added = new List<IEnumerable<ISpecialRule>>();
Find.WindowStack.Windows.Clear();
source.AddRuleOptions(options, SpecialListKind.ForceCull, animalDef, added.Add);
Console.WriteLine("  " + string.Join(" | ", options.Select(option => option.Label)));
// The options of the general conditions are named by the common name of what the condition checks since ASM-0027, as the add menus' are.
Check("the add menu ends with the composite entry, after the conditions", $"{options.Count}: {options[0].Label} … {options[^2].Label}, {options[^1].Label}", $"15: {ASMKeys.CondGeneralPregnancy} … {ASMKeys.CondGeneralAnyTrait}, ASM.CompositeAdd");
Check("the conditions stand in the order their sources registered, «injured» and «maimed» among them", string.Join(" | ", options.Take(10).Select(option => option.Label)),
    $"{ASMKeys.CondGeneralPregnancy} | {ASMKeys.CondGeneralBond} | {ASMKeys.CondAddDisease} | {ASMKeys.CondGeneralAnyDisease} | {ASMKeys.CondAddInjury} | {ASMKeys.CondGeneralAnyInjury} | {ASMKeys.CondGeneralAnyLastingInjury} | {ASMKeys.CondAddImplant} | {ASMKeys.CondGeneralAnyImplant} | {ASMKeys.CondAddEffect}");
options[^1].action();
var dialog = Find.WindowStack.Windows.OfType<Dialog_CompositeCondition>().Single();
Check("the editor opens; the list gets nothing until there is a condition", added.Count, 0);

const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
CompositeCondition RootOf(Dialog_CompositeCondition editor) => (CompositeCondition)typeof(Dialog_CompositeCondition).GetField("root", Private)!.GetValue(editor)!;
void Call(Dialog_CompositeCondition editor, string method, params object[] arguments) => typeof(Dialog_CompositeCondition).GetMethod(method, Private)!.Invoke(editor, arguments);
FloatMenu LastMenu() => Find.WindowStack.Windows.OfType<FloatMenu>().Last();
void CloseMenus() => Find.WindowStack.Windows.RemoveAll(window => window is FloatMenu);
var root = RootOf(dialog);

// A choice, and its menu closes with it as the game's menus do; the stand-in's stay where they are otherwise.
string Choose(string label)
{
    var menu = LastMenu();
    menu.Options.Single(option => option.Label == label).action();
    Find.WindowStack.Windows.Remove(menu);

    return Show(root);
}

version = SettingsChangeTracker.Version;
Call(dialog, "OpenConditionMenu", root);
Check("a condition off the root's menu", Choose($"{ASMKeys.CondGeneralAnyInjury}"), "all[any:has:Injury]");
Check("an added condition is a change told", SettingsChangeTracker.Version - version, 1);
Check("with the first condition the rule joins the list — once", $"{added.Count}: {string.Join(", ", added.SelectMany(rules => rules).Select(ShowSpecial))}", "1: cull[all[any:has:Injury] Both/Any]");
Check("the rule holds the very composite being edited", (added.SelectMany(rules => rules).Single() as ConditionCullRule)!.condition == root, true);

Call(dialog, "OpenConditionMenu", root);
LastMenu().Options.Single(option => option.Label == ASMKeys.CondAddImplant).action();
Choose("ASM.CondHasSub[Peg leg]");
Check("a condition off a sub-menu joins the root; the list still has the one rule", $"{Show(root)} / {added.Count}", "all[any:has:Injury, hediff:has:PegLeg] / 1");

// The menu the sub-menu was opened from is still in the stand-in's stack; the game's closed with the choice.
CloseMenus();
version = SettingsChangeTracker.Version;
Call(dialog, "AddGroup", root);
var group = (CompositeCondition)root.conditions[^1];
Check("a group takes the other mode than its parent, its menu opens at once, and the group is a change told", $"{Show(root)} / {Find.WindowStack.Windows.OfType<FloatMenu>().Count()} / {SettingsChangeTracker.Version - version}", "all[any:has:Injury, hediff:has:PegLeg, any[]] / 1 / 1");
Check("the group's first condition", Choose($"{ASMKeys.CondGeneralBond}"), "all[any:has:Injury, hediff:has:PegLeg, any[BondCondition]]");

version = SettingsChangeTracker.Version;
root.conditions.RemoveAt(0);
Call(dialog, "Removed");
Check("after a removal a group of one condition gives it, and the removal is a change told", $"{Show(root)} / {SettingsChangeTracker.Version - version}", "all[hediff:has:PegLeg, BondCondition] / 1");

Call(dialog, "AddGroup", root);
group = (CompositeCondition)root.conditions[^1];
CloseMenus();
group.conditions.Add(new DiseaseAnyCondition());
Call(dialog, "AddGroup", group);
Check("a group inside a group takes the other mode too", Show(root), "all[hediff:has:PegLeg, BondCondition, any[DiseaseAnyCondition, all[]]]");
CloseMenus();
((CompositeCondition)group.conditions[^1]).conditions.Add(Any(HediffAnyConditionKind.Implant));
Check("with a second condition next to it the inner group is there to stay", Show(root), "all[hediff:has:PegLeg, BondCondition, any[DiseaseAnyCondition, all[any:has:Implant]]]");
group.conditions.RemoveAt(0);
Call(dialog, "Removed");
Check("a group left with one group of one condition gives that one condition", Show(root), "all[hediff:has:PegLeg, BondCondition, any:has:Implant]");

Call(dialog, "AddGroup", root);
CloseMenus();
Check("a group added and left empty stays while the editor is open", Show(root), "all[hediff:has:PegLeg, BondCondition, any:has:Implant, any[]]");
version = SettingsChangeTracker.Version;
root.conditions.Add(new CompositeCondition());
dialog.PostClose();
Check("closing the editor tidies it away, and tells of it", $"{Show(root)} / {SettingsChangeTracker.Version - version}", "all[hediff:has:PegLeg, BondCondition, any:has:Implant] / 1");

Console.WriteLine("the editor tells the rule that holds the composite of an edit");
var held = new ConditionProtectRule { condition = Group(CompositeMode.All, Any(HediffAnyConditionKind.Injury), Has(cut)), keepCount = 2 };
var editing = new Dialog_CompositeCondition((CompositeCondition)held.condition, animalDef, onEdited: () => held.FitScope());
var editingRoot = RootOf(editing);
Call(editing, "OpenConditionMenu", editingRoot);
LastMenu().Options.Single(option => option.Label == $"{ASMKeys.CondGeneralPregnancy}").action();
Check("a pregnancy added narrows the rule to what the composite takes now", ShowSpecial(held), "protect[all[any:has:Injury, hediff:has:Cut, pregnant:has] keep=2 Adult/Female]");
editingRoot.conditions.RemoveAt(2);
Call(editing, "Removed");
Check("its removal does not widen the rule back", ShowSpecial(held), "protect[all[any:has:Injury, hediff:has:Cut] keep=2 Adult/Female]");
Check("the composite itself takes every age and sex again", Scopes((CompositeCondition)held.condition), Every);
var wide = new ConditionCullRule { condition = Group(CompositeMode.Any, pregnant, Any(HediffAnyConditionKind.Injury)) };
var switching = new Dialog_CompositeCondition((CompositeCondition)wide.condition, animalDef, onEdited: () => wide.FitScope());
Call(switching, "SwitchMode", wide.condition);
Check("a switch of the mode to «all» narrows the rule at once", ShowSpecial(wide), "cull[all[pregnant:has, any:has:Injury] Adult/Female]");
version = SettingsChangeTracker.Version;
Call(switching, "SwitchMode", wide.condition);
Check("a switch back to «any» leaves the rule the narrow scope it got", $"{ShowSpecial(wide)} / {SettingsChangeTracker.Version - version}", "cull[any[pregnant:has, any:has:Injury] Adult/Female] / 1");
version = SettingsChangeTracker.Version;
Call(switching, "SwitchVariant", ((CompositeCondition)wide.condition).conditions[0]);
Check("a click on a condition's label switches its variant and tells of it", $"{ShowSpecial(wide)} / {SettingsChangeTracker.Version - version}", "cull[any[pregnant:no, any:has:Injury] Adult/Female] / 1");
var toggle = new Probe("toggle", "x");
var varied = new ConditionCullRule { condition = Group(CompositeMode.All, toggle, Any(HediffAnyConditionKind.Injury)) };
var varying = new Dialog_CompositeCondition((CompositeCondition)varied.condition, animalDef, onEdited: () => varied.FitScope());
Call(varying, "SwitchVariant", toggle);
Check("a variant that makes its condition narrow the scope narrows the rule at once", $"{toggle.Narrowed}/{varied.ageScope}", "True/Adult");
CheckNoErrors("without an error in the log");

Console.WriteLine("the replace button's menu");
var rule = new ConditionProtectRule { condition = Has(cut), keepCount = 2 };
var replaced = new List<IEnumerable<ISpecialRule>>();
typeof(ConditionSpecialRulesSource).GetMethod("OpenReplaceMenu", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [rule, animalDef, (Action<IEnumerable<ISpecialRule>>)replaced.Add]);
Check("it ends with the composite entry too", $"{LastMenu().Options.Count}: {LastMenu().Options[^2].Label}, {LastMenu().Options[^1].Label}", $"15: {ASMKeys.CondGeneralAnyTrait}, ASM.CompositeAdd");
LastMenu().Options[^1].action();
var replacing = Find.WindowStack.Windows.OfType<Dialog_CompositeCondition>().Last();
var replacingRoot = RootOf(replacing);
Check("it opens the editor, and the rule keeps its condition until there is a new one", $"{Show(replacingRoot)} / {replaced.Count}", "all[] / 0");
Call(replacing, "OpenConditionMenu", replacingRoot);
LastMenu().Options.Single(option => option.Label == $"{ASMKeys.CondGeneralAnyInjury}").action();
Check("with the editor's first condition the composite takes the rule's place", string.Join(", ", replaced.SelectMany(rules => rules).Select(ShowSpecial)), "protect[all[any:has:Injury] keep=2 Both/Any]");
CheckNoErrors("without an error in the log");

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

// A condition of this harness's own, matching every pawn: what it is called here, what it shows, what it notices,
// why it narrows and whether its def is gone are given to it. Its other variant narrows the rule to adults.
sealed class Probe(string name, string label, string? notice = null, bool lost = false, string? tip = null, AgeScope[]? ages = null, GenderScope[]? sexes = null) : SpecialListCondition
{
    private static readonly AgeScope[] adultOnly = [AgeScope.Adult];

    public string Name => name;

    // Whether the condition is on its other variant — the one that narrows the rule to adults.
    public bool Narrowed { get; private set; }

    public override bool HasNullDef => lost;

    public override string Label => label;

    // No lists given: the condition narrows nothing.
    public override IReadOnlyList<AgeScope> AgeScopes => Narrowed ? adultOnly : ages ?? [];

    public override IReadOnlyList<GenderScope> GenderScopes => sexes ?? [];

    public override string? ScopeTip => tip;

    protected override void ChangeVariantInternal() => Narrowed = !Narrowed;

    public override SpecialListCondition Clone() => new Probe(name, label, notice, lost, tip, ages, sexes);

    public override SpecialListConditionPreset ToPreset() => throw new NotSupportedException();

    public override void ExposeData()
    {
    }

    public override bool Matches(Pawn? pawn) => true;

    public override string? GetKindWarning(ThingDef animalDef) => notice;
}
