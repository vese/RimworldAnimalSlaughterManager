// The composite condition of the special rules, run on the real mod and integration assemblies outside the game:
// whom it matches, its labels, the copy, the tidying after a removal, its save tree and V2 file form (nested as the
// rules are), what a save drops, the add menu and the replace button's menu that offer it, and the editor's own
// logic — its groups, its handing the composite to the rule, its tidying — called the way its buttons call it.
// Not here: the drawing of the editor and of a row.
// The game's assembly is a stand-in (asm-stub): the Scribe the rules reach, menus that keep their options, a window
// stack; the integration's is a stand-in too.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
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

string Show(BasePriorityRule rule) => rule switch
{
    CompositePriorityRule composite => $"{(composite.mode == CompositeMode.All ? "all" : "any")}[{string.Join(", ", composite.conditions.Select(Show))}]",
    HediffPriorityRule hediff => $"hediff:{(hediff.has ? "has" : "no")}:{hediff.hediff?.defName}",
    HediffAnyPriorityRule any => $"any:{(any.has ? "has" : "no")}:{any.kind}",
    _ => rule.GetType().Name
};

string ShowSpecial(ISpecialRule rule) => rule switch
{
    ConditionProtectRule protect => $"protect[{Show(protect.condition!)} keep={protect.keepCount} {protect.ageScope}/{protect.genderScope}]",
    ConditionCullRule cull => $"cull[{Show(cull.condition!)} {cull.ageScope}/{cull.genderScope}]",
    _ => "OTHER:" + rule.GetType().Name
};

CompositePriorityRule Group(CompositeMode mode, params BasePriorityRule[] conditions) => new() { mode = mode, conditions = [.. conditions] };

HediffPriorityRule Has(HediffDef hediff) => new() { has = true, hediff = hediff };
HediffPriorityRule HasNot(HediffDef hediff) => new() { has = false, hediff = hediff };
HediffAnyPriorityRule Any(HediffKind kind, bool has = true) => new() { has = has, kind = kind };

var cut = GenDefDatabase.Register(new HediffDef { defName = "Cut", label = "cut", hediffClass = typeof(Hediff_Injury) });
var pegLeg = GenDefDatabase.Register(new HediffDef { defName = "PegLeg", label = "peg leg", countsAsAddedPartOrImplant = true, hediffClass = typeof(Hediff_AddedPart) });
ListDefs(cut, pegLeg, GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_Nuzzle", label = "nuzzle" }));

Console.WriteLine("whom it matches");
var wounded = Carrying(cut, pegLeg);
var cutOnly = Carrying(cut);
var legOnly = Carrying(pegLeg);
var sound = Carrying();
var all = Group(CompositeMode.All, Any(HediffKind.Injury), Any(HediffKind.Implant));
Check("«all»: both, one of them, the other, none, no pawn", YesNo(all.Matches(wounded), all.Matches(cutOnly), all.Matches(legOnly), all.Matches(sound), all.Matches(null)), "True/False/False/False/False");
var any = Group(CompositeMode.Any, Any(HediffKind.Injury), Any(HediffKind.Implant));
Check("«any»: both, one of them, the other, none, no pawn", YesNo(any.Matches(wounded), any.Matches(cutOnly), any.Matches(legOnly), any.Matches(sound), any.Matches(null)), "True/True/True/False/False");
var nested = Group(CompositeMode.All, Group(CompositeMode.Any, Any(HediffKind.Injury), Any(HediffKind.Implant)), HasNot(cut));
Check("a group inside a group: «any» of two, and not the cut", YesNo(nested.Matches(legOnly), nested.Matches(cutOnly), nested.Matches(wounded)), "True/False/False");
Check("a rule by one hediff inside: «has it not» turns as anywhere", YesNo(Group(CompositeMode.All, HasNot(cut)).Matches(sound), Group(CompositeMode.All, Has(cut)).Matches(sound)), "True/False");
var empty = Group(CompositeMode.All);
Check("an empty one has no def and matches nothing", $"{empty.HasNullDef}/{empty.Matches(wounded)}/{empty.HasConditions}", "True/False/False");
var withLost = Group(CompositeMode.All, Any(HediffKind.Injury), new HediffPriorityRule());
Check("one with a condition whose def is gone is a missing def and matches nothing", $"{withLost.HasNullDef}/{withLost.Matches(cutOnly)}", "True/False");
var withEmptyGroup = Group(CompositeMode.All, Any(HediffKind.Injury), Group(CompositeMode.Any));
Check("an empty group inside means nothing: not a missing def, the other condition still decides", $"{withEmptyGroup.HasNullDef}/{withEmptyGroup.HasConditions}/{withEmptyGroup.Matches(cutOnly)}/{withEmptyGroup.Matches(sound)}", "False/True/True/False");
Check("in «any» too, and nested further", YesNo(Group(CompositeMode.Any, Any(HediffKind.Injury), Group(CompositeMode.All)).Matches(cutOnly), Group(CompositeMode.All, Any(HediffKind.Injury), Group(CompositeMode.All, Any(HediffKind.Injury), Group(CompositeMode.Any))).Matches(cutOnly)), "True/True");
Check("a special rule keeps matching while a group of its condition is still empty", new ConditionCullRule { condition = withEmptyGroup }.Matches(cutOnly), true);
var cull = new ConditionCullRule { condition = any };
Check("a lost condition inside, one that would match by itself: the composite matches nothing, whichever the mode", YesNo(Group(CompositeMode.All, new Probe("lost", lost: true)).Matches(wounded), Group(CompositeMode.Any, new Probe("lost", lost: true)).Matches(wounded)), "False/False");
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

Console.WriteLine("the copy and the duplicate");
var copy = (CompositePriorityRule)nested.Clone();
var copyGroup = (CompositePriorityRule)copy.conditions[0];
((HediffAnyPriorityRule)copyGroup.conditions[1]).kind = HediffKind.Effect;
((HediffAnyPriorityRule)copyGroup.conditions[0]).has = false;
var version = SettingsChangeTracker.Version;
copy.SetMode(CompositeMode.Any);
Check("the copy is deep: the original keeps its conditions", Show(nested), "all[any[any:has:Injury, any:has:Implant], hediff:no:Cut]");
Check("and the copy its own", Show(copy), "any[any[any:no:Injury, any:has:Effect], hediff:no:Cut]");
Check("a mode set is a change told", SettingsChangeTracker.Version - version, 1);
Check("the same conditions in the same mode are a duplicate", nested.IsDuplicate(Group(CompositeMode.All, Group(CompositeMode.Any, Any(HediffKind.Injury), Any(HediffKind.Implant)), HasNot(cut))), true);
Check("another mode is not", nested.IsDuplicate(Group(CompositeMode.Any, Group(CompositeMode.Any, Any(HediffKind.Injury), Any(HediffKind.Implant)), HasNot(cut))), false);
Check("another condition is not", nested.IsDuplicate(Group(CompositeMode.All, Group(CompositeMode.Any, Any(HediffKind.Injury), Any(HediffKind.Implant)), Has(cut))), false);
Check("a group of one condition inside is not the same as a group of two", nested.IsDuplicate(Group(CompositeMode.All, Group(CompositeMode.Any, Any(HediffKind.Injury)), HasNot(cut))), false);
Check("a plain rule is not", any.IsDuplicate(Any(HediffKind.Injury)), false);

Console.WriteLine("tidying after a removal");
Check("an emptied group goes", Show(Group(CompositeMode.All, Has(cut), Group(CompositeMode.Any)).Simplify()), "all[hediff:has:Cut]");
Check("a group left with one condition gives it", Show(Group(CompositeMode.All, Has(cut), Group(CompositeMode.Any, HasNot(pegLeg))).Simplify()), "all[hediff:has:Cut, hediff:no:PegLeg]");
Check("a group of two stays", Show(Group(CompositeMode.All, Group(CompositeMode.Any, Any(HediffKind.Injury), Any(HediffKind.Implant))).Simplify()), "all[any[any:has:Injury, any:has:Implant]]");
Check("all the way down", Show(Group(CompositeMode.All, Has(cut), Group(CompositeMode.Any, Group(CompositeMode.All, Group(CompositeMode.Any, HasNot(pegLeg))))).Simplify()), "all[hediff:has:Cut, hediff:no:PegLeg]");
Check("a group of two inside a group of two stays inside", Show(Group(CompositeMode.All, Has(cut), Group(CompositeMode.Any, HasNot(pegLeg), Group(CompositeMode.All, Any(HediffKind.Injury)))).Simplify()), "all[hediff:has:Cut, any[hediff:no:PegLeg, any:has:Injury]]");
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
    "<keepTraits /><forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.CompositePriorityRule\"><conditions><li Class=\"ASM.CompositePriorityRule\"><mode>Any</mode><conditions><li Class=\"ASM.HediffAnyPriorityRule\" /><li Class=\"ASM.HediffAnyPriorityRule\"><kind>Implant</kind></li></conditions></li><li Class=\"ASM.HediffPriorityRule\"><has>False</has><hediff>Cut</hediff></li></conditions></condition></li></forceCullTraits>");
Check("and reads as it was written", string.Join(", ", Load(savedXml).forceCullRules.rules.Select(ShowSpecial)), "cull[all[any[any:has:Injury, any:has:Implant], hediff:no:Cut] Both/Any]");
CheckNoErrors("without an error in the log");

var lostXml = "<forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.CompositePriorityRule\"><mode>Any</mode><conditions><li Class=\"ASM.HediffPriorityRule\"><has>true</has><hediff>Gone</hediff></li><li Class=\"ASM.HediffPriorityRule\"><has>true</has><hediff>Cut</hediff></li></conditions></condition></li></forceCullTraits>";
Check("a rule whose composite lost a condition's def is dropped on load", Load(lostXml).forceCullRules.rules.Count, 0);
Log.Errors.Clear();
Check("a rule whose composite is empty is dropped too", Load("<forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.CompositePriorityRule\"><mode>All</mode><conditions /></condition></li></forceCullTraits>").forceCullRules.rules.Count, 0);
Check("and one whose composite has no conditions node at all", Load("<forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.CompositePriorityRule\" /></li></forceCullTraits>").forceCullRules.rules.Count, 0);
CheckNoErrors("without an error in the log");
Check("the priority lists of a save are untouched by a composite they never hold", Save(new SpecialRulesSettings()).Contains("CompositePriorityRule"), false);

Console.WriteLine("the V2 file form");
string Tidy(string xml) => Regex.Replace(xml.Replace(" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"", "").Replace(" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\"", "").Replace("<?xml version=\"1.0\" encoding=\"utf-16\"?>", ""), @"\r?\n\s*", "");
var converter = new V2SpecialListPresetConverter();
var file = converter.ToFile(saved.forceCullRules.ToPreset(), PresetScope.SpecialList);
Console.WriteLine("  " + Tidy(file.Content));
Check("the composite as the condition of a special rule, its conditions as rules", Tidy(file.Content),
    "<SpecialList><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\" AgeScope=\"Both\" GenderScope=\"Any\"><Condition xsi:type=\"Composite\"><Mode>All</Mode><Conditions><Rule xsi:type=\"Composite\"><Mode>Any</Mode><Conditions><Rule xsi:type=\"HediffAny\"><Has>true</Has><Kind>Injury</Kind></Rule><Rule xsi:type=\"HediffAny\"><Has>true</Has><Kind>Implant</Kind></Rule></Conditions></Rule><Rule xsi:type=\"Hediff\"><Has>false</Has><Hediff>Cut</Hediff></Rule></Conditions></Condition></Rule></Rules></SpecialList>");
var forceCull = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
forceCull.FromPreset(converter.ToModel(file)!);
Check("there and back", string.Join(", ", forceCull.rules.Select(ShowSpecial)), "cull[all[any[any:has:Injury, any:has:Implant], hediff:no:Cut] Both/Any]");

PresetFile OfContent(string content) => new() { Version = PresetFormat.CurrentVersion, Scope = PresetScope.SpecialList, Type = V2SpecialListPreset.FileTypeName, Content = content };
var protection = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
protection.FromPreset(converter.ToModel(OfContent("<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>Protect</List><Rules><Rule xsi:type=\"ConditionProtect\" KeepCount=\"3\"><Condition xsi:type=\"Composite\"><Conditions><Rule xsi:type=\"Hediff\"><Has>true</Has><Hediff>Cut</Hediff></Rule><Rule xsi:type=\"Composite\"><Mode>Weird</Mode><Conditions><Rule xsi:type=\"HediffAny\"><Kind>Implant</Kind></Rule></Conditions></Rule></Conditions></Condition></Rule></Rules></SpecialList>"))!);
Check("a hand-written file: no mode reads as «all», an unknown one too; «has» left out is «has not»", string.Join(", ", protection.rules.Select(ShowSpecial)), "protect[all[hediff:has:Cut, all[any:no:Implant]] keep=3 Both/Any]");
CheckNoErrors("without an error in the log");
var listFile = new V2PriorityListPresetConverter().ToFile(new PriorityListPreset { Rules = [Group(CompositeMode.Any, Has(cut)).ToPreset()] }, PresetScope.PriorityList);
Console.WriteLine("  " + Tidy(listFile.Content));
Check("in a priority list's file the composite is a rule like the others", Tidy(listFile.Content),
    "<PriorityList><Rules><Rule xsi:type=\"Composite\"><Mode>Any</Mode><Conditions><Rule xsi:type=\"Hediff\"><Has>true</Has><Hediff>Cut</Hediff></Rule></Conditions></Rule></Rules></PriorityList>");
string Problems(List<List<string>> problems) => string.Join("; ", problems.Select((list, i) => (list, i)).Where(x => x.list is not null).Select(x => $"rule {x.i + 1}: {string.Join("; ", x.list)}"));
var bucket = new KindPrioritySettings();
bucket.Add(true, true, Has(cut));
bucket.Add(true, true, Group(CompositeMode.Any, Any(HediffKind.Injury)));
bucket.Add(true, true, Group(CompositeMode.Any, Any(HediffKind.Injury)));
Check("two identical composites of a bucket are duplicates, by the validator another rule registers", Problems(bucket.Validate(true, true)), "rule 2: ASM.ValidationDuplicate[3]; rule 3: ASM.ValidationDuplicate[2]");
Check("and a priority list's file gives the composite back", string.Join(", ", new V2PriorityListPresetConverter().ToModel(listFile)!.Rules.Select(preset => Show(preset.ToSetting()))), "any[hediff:has:Cut]");

Console.WriteLine("the notice of the kind");
var animalDef = new ThingDef();
Check("the first notice among the conditions, as they stand", Group(CompositeMode.All, new Probe("ASM.CondHas[Cut]"), new Probe("ASM.CondHas[Peg leg]", "ASM.TraitNotApplicableTip[Peg leg]"), new Probe("ASM.CondHas[Flu]", "ASM.TraitNotApplicableTip[Flu]")).GetKindWarning(animalDef), "ASM.TraitNotApplicableTip[Peg leg]");
Check("none when no condition has one", Group(CompositeMode.All, Has(cut), Group(CompositeMode.Any, Any(HediffKind.Injury))).GetKindWarning(animalDef), null);

Console.WriteLine("the add menu and the editor");
var source = new ConditionSpecialRulesSource();
var options = new List<FloatMenuOption>();
var added = new List<IEnumerable<ISpecialRule>>();
Find.WindowStack.Windows.Clear();
source.AddRuleOptions(options, SpecialListKind.ForceCull, animalDef, added.Add);
Check("the add menu ends with the composite entry, after the conditions", $"{options.Count}: {options[0].Label} … {options[^2].Label}, {options[^1].Label}", "14: ASM.CondPregnantHas … ASM.CondTraitHas, ASM.CompositeAdd");
options[^1].action();
var dialog = Find.WindowStack.Windows.OfType<Dialog_CompositeCondition>().Single();
Check("the editor opens; the list gets nothing until there is a condition", added.Count, 0);

const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
CompositePriorityRule RootOf(Dialog_CompositeCondition editor) => (CompositePriorityRule)typeof(Dialog_CompositeCondition).GetField("root", Private)!.GetValue(editor)!;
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
Check("a condition off the root's menu", Choose("ASM.CondInjuryAnyHas"), "all[any:has:Injury]");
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
var group = (CompositePriorityRule)root.conditions[^1];
Check("a group takes the other mode than its parent, its menu opens at once, and the group is a change told", $"{Show(root)} / {Find.WindowStack.Windows.OfType<FloatMenu>().Count()} / {SettingsChangeTracker.Version - version}", "all[any:has:Injury, hediff:has:PegLeg, any[]] / 1 / 1");
Check("the group's first condition", Choose(ASMKeys.CondBondHas), "all[any:has:Injury, hediff:has:PegLeg, any[BondPriorityRule]]");

version = SettingsChangeTracker.Version;
root.conditions.RemoveAt(0);
Call(dialog, "Removed");
Check("after a removal a group of one condition gives it, and the removal is a change told", $"{Show(root)} / {SettingsChangeTracker.Version - version}", "all[hediff:has:PegLeg, BondPriorityRule] / 1");

Call(dialog, "AddGroup", root);
group = (CompositePriorityRule)root.conditions[^1];
CloseMenus();
group.conditions.Add(Any(HediffKind.Disease));
Call(dialog, "AddGroup", group);
Check("a group inside a group takes the other mode too", Show(root), "all[hediff:has:PegLeg, BondPriorityRule, any[any:has:Disease, all[]]]");
CloseMenus();
((CompositePriorityRule)group.conditions[^1]).conditions.Add(Any(HediffKind.Effect));
Check("with a second condition next to it the inner group is there to stay", Show(root), "all[hediff:has:PegLeg, BondPriorityRule, any[any:has:Disease, all[any:has:Effect]]]");
group.conditions.RemoveAt(0);
Call(dialog, "Removed");
Check("a group left with one group of one condition gives that one condition", Show(root), "all[hediff:has:PegLeg, BondPriorityRule, any:has:Effect]");

Call(dialog, "AddGroup", root);
CloseMenus();
Check("a group added and left empty stays while the editor is open", Show(root), "all[hediff:has:PegLeg, BondPriorityRule, any:has:Effect, any[]]");
version = SettingsChangeTracker.Version;
root.conditions.Add(new CompositePriorityRule());
dialog.PostClose();
Check("closing the editor tidies it away, and tells of it", $"{Show(root)} / {SettingsChangeTracker.Version - version}", "all[hediff:has:PegLeg, BondPriorityRule, any:has:Effect] / 1");

Console.WriteLine("the replace button's menu");
var replacements = (ConditionReplacements)typeof(ConditionSpecialRulesSource).GetField("replacements", Private)!.GetValue(source)!;
var rule = new ConditionProtectRule { condition = Has(cut), keepCount = 2 };
typeof(ConditionSpecialRulesSource).GetMethod("OpenReplaceMenu", Private)!.Invoke(source, [rule, animalDef]);
Check("it ends with the composite entry too", $"{LastMenu().Options.Count}: {LastMenu().Options[^2].Label}, {LastMenu().Options[^1].Label}", "14: ASM.CondTraitHas, ASM.CompositeAdd");
LastMenu().Options[^1].action();
var replacing = Find.WindowStack.Windows.OfType<Dialog_CompositeCondition>().Last();
var replacingRoot = RootOf(replacing);
string Queued() => replacements.Take(rule) is { } queued ? string.Join(", ", queued.Select(ShowSpecial)) : "none";
Check("it opens the editor, and the rule keeps its condition until there is a new one", $"{Show(replacingRoot)} / {Queued()}", "all[] / none");
Call(replacing, "OpenConditionMenu", replacingRoot);
LastMenu().Options.Single(option => option.Label == "ASM.CondInjuryAnyHas").action();
Check("with the editor's first condition the composite takes the rule's place", Queued(), "protect[all[any:has:Injury] keep=2 Both/Any]");
CheckNoErrors("without an error in the log");

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

// A condition of this harness's own, matching every pawn: what it shows, what it notices and whether its def is gone are given to it.
sealed class Probe(string label, string? notice = null, bool lost = false) : BasePriorityRule
{
    public override bool HasNullDef => lost;

    public override BasePriorityRulePreset ToPreset() => throw new NotSupportedException();

    public override string Label => label;

    public override BasePriorityRule Clone() => new Probe(label, notice);

    public override void ExposeData()
    {
    }

    public override bool Matches(Pawn? p) => true;

    public override string? GetKindWarning(ThingDef animalDef) => notice;
}
