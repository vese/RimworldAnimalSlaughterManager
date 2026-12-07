// The hediff groups of the priority lists, run on the real mod and integration assemblies outside the game: the kind
// of a hediff by its definition's marks — over the game's own hediff defs, taken from a table of them —, the add
// menu's options and submenus (clicked the way the player clicks them), the labels that tell same-labelled hediffs
// apart, whom the rules match, the list's validation, the V2 file form, and the special lists' add menu, which is
// built of the same options. Not here: the drawing of a row.
// The game's assembly is a stand-in (asm-stub): the Scribe the rules reach, menus that keep their options, a def
// database holding what this table lists; the integration's is a stand-in too.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...] [HEDIFF_TABLE=<another kinds.csv, as an environment variable]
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
// running — its option source and the defs it claims are registered only then.
RuntimeHelpers.RunClassConstructor(typeof(KindPrioritySettingsRegistration).TypeHandle);
RuntimeHelpers.RunClassConstructor(typeof(SpecialSettingsRegistration).TypeHandle);
ModsConfig.Active.Add(AnimalTraitsSystemRegistration.PackageId);
RuntimeHelpers.RunClassConstructor(typeof(AnimalTraitsSystemRegistration).TypeHandle);

// A def as the game loads it from XML: the marks the kind of a hediff is read from, and the class a hediff of it is
// made of (none: the game's own Hediff).
HediffDef Def(string defName, string label, bool sick = false, bool part = false, Type? hediffClass = null) =>
    GenDefDatabase.Register(new HediffDef { defName = defName, label = label, makesSickThought = sick, countsAsAddedPartOrImplant = part, hediffClass = hediffClass });

// What the def database holds: the table's list replaces the previous one, as a reload of the defs would.
void ListDefs(params HediffDef[] defs)
{
    DefDatabase<HediffDef>.AllDefsListForReading.Clear();
    DefDatabase<HediffDef>.AllDefsListForReading.AddRange(defs);
}

// A pawn carrying the hediffs, each as a hediff of its def's class.
Pawn Carrying(params HediffDef[] carries) => new()
{
    health = new() { hediffSet = new() { hediffs = [.. carries.Select(def => new Hediff { def = def })] } }
};

// The label a rule by the hediff shows it under: the rule's own, without the «has» around it.
string LabelOf(HediffDef? hediff) => new HediffPriorityRule { hediff = hediff }.Label["ASM.CondHas[".Length..^1];

string YesNo(params bool[] values) => string.Join("/", values.Select(value => value ? "True" : "False"));

string Show(BasePriorityRule rule) => rule switch
{
    DiseasePriorityRule disease => $"disease:{(disease.has ? "has" : "no")}:{disease.disease?.defName}",
    DiseaseAnyPriorityRule anyDisease => anyDisease.has ? "sick" : "healthy",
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

HediffPriorityRule Has(HediffDef hediff) => new() { has = true, hediff = hediff };
HediffPriorityRule HasNot(HediffDef hediff) => new() { has = false, hediff = hediff };
HediffAnyPriorityRule Any(HediffKind kind, bool has = true) => new() { has = has, kind = kind };

// The list's validation: per rule (1-based) its problems, "-" when it has none.
string Problems(params BasePriorityRule[] rules)
{
    var settings = new KindPrioritySettings();

    foreach (var rule in rules)
    {
        settings.Add(true, true, rule);
    }

    return string.Join(" | ", settings.Validate(true, true).Select((problems, index) => $"{index + 1}:" + (problems is { Count: > 0 } ? string.Join(",", problems.Distinct()) : "-")));
}

var flu = Def("Flu", "flu", sick: true);
var plague = Def("Plague", "plague", sick: true);
var malaria = Def("Malaria", "malaria", sick: true);
var animalFlu = Def("Animal_Flu", "flu", sick: true);
var burn = Def("Burn", "burn", hediffClass: typeof(Hediff_Injury));
var cut = Def("Cut", "cut", hediffClass: typeof(Hediff_Injury));
var executionCut = Def("ExecutionCut", "cut", hediffClass: typeof(Hediff_Injury));
var missing = Def("MissingBodyPart", "missing body part", hediffClass: typeof(Hediff_MissingPart));
var psychic = Def("PsychicInjury", "psychic burn", hediffClass: typeof(Hediff_Injury));
var psychicSkin = Def("PsychicInjurySkin", "psychic burn", hediffClass: typeof(Hediff_Injury));
var psychicSolid = Def("PsychicInjurySolid", "psychic burn", hediffClass: typeof(Hediff_Injury));
var pegLeg = Def("PegLeg", "peg leg", part: true, hediffClass: typeof(Hediff_AddedPart));
var joywire = Def("Joywire", "joywire", part: true, hediffClass: typeof(Hediff_Implant));
var cutSuppression = Def("CutSuppression", "cut");
var drunk = Def("Tipsy", "alcohol", hediffClass: typeof(HediffWithComps));
var sterilized = Def("Sterilized", "sterilized");
var nuzzle = Def("AnimalTrait_Nuzzle", "nuzzle");

ListDefs(burn, cut, executionCut, missing, psychic, psychicSkin, psychicSolid, pegLeg, joywire, cutSuppression, drunk, sterilized, flu, animalFlu, nuzzle);

Console.WriteLine("the kind of a hediff");
Check("what makes a sick thought is a disease", flu.GetKind(), HediffKind.Disease);
Check("an injury class is an injury", cut.GetKind(), HediffKind.Injury);
Check("a missing body part is an injury", missing.GetKind(), HediffKind.Injury);
Check("what counts as an added part or an implant is one", pegLeg.GetKind(), HediffKind.Implant);
Check("everything else is an effect", YesNo(drunk.GetKind() == HediffKind.Effect, sterilized.GetKind() == HediffKind.Effect), "True/True");
Check("a def without a class is an effect", sterilized.GetKind(), HediffKind.Effect);
Check("the sick thought comes first", Def("SickPart", "sick part", sick: true, part: true, hediffClass: typeof(Hediff_AddedPart)).GetKind(), HediffKind.Disease);
Check("the injury class comes before the part flag", Def("PartInjury", "part injury", part: true, hediffClass: typeof(Hediff_Injury)).GetKind(), HediffKind.Injury);
Check("an implant class without the flag is not an implant", Def("BareImplant", "bare implant", hediffClass: typeof(Hediff_Implant)).GetKind(), HediffKind.Effect);
Check("the flag alone makes an implant", Def("FlagOnly", "flag only", part: true).GetKind(), HediffKind.Implant);

var animalDef = new ThingDef();
var list = new KindPrioritySettings();

// The add menu of a bucket: opened by the list itself, read from the stand-in's window stack.
List<FloatMenuOption> Menu() => Find.WindowStack.Windows.OfType<FloatMenu>().Last().Options;

List<FloatMenuOption> OpenMenu(bool male = true, bool adult = true)
{
    Find.WindowStack.Windows.Clear();
    list.OpenAddRuleMenu(male, adult, animalDef);
    return Menu();
}

string Labels(IEnumerable<FloatMenuOption> options) => string.Join(", ", options.Select(option => option.Label));

void Click(List<FloatMenuOption> menu, string label) => menu.Single(option => option.Label == label).action();

const string HediffOptions = "ASM.CondAddDisease, ASM.CondDiseaseAnyHas, ASM.CondAddInjury, ASM.CondInjuryAnyHas, ASM.CondAddImplant, ASM.CondImplantAnyHas, ASM.CondAddEffect";
const string OthersBefore = "ASM.CondPregnantHas, ASM.CondBondHas, ";
const string OthersAfter = ", ASM.CondAddTraining, ASM.CondTrainingLevel, ASM.CondAddTrait, ASM.CondTraitHas";

Console.WriteLine("the add menu");
var menu = OpenMenu(false);
Check("the adult female bucket: every source's options, the hediff ones in the middle", Labels(menu), OthersBefore + HediffOptions + OthersAfter);
Check("the adult male bucket has no pregnancy option", Labels(OpenMenu()), OthersBefore.Replace("ASM.CondPregnantHas, ", "") + HediffOptions + OthersAfter);
Check("a young bucket is the same", Labels(OpenMenu(true, false)), Labels(menu).Replace("ASM.CondPregnantHas, ", ""));

Click(menu, ASMKeys.CondDiseaseAnyHas);
Click(menu, ASMKeys.CondInjuryAnyHas);
Click(menu, ASMKeys.CondImplantAnyHas);
Check("«sick», «injured» and «with an implant» add the rules by any of the kind", string.Join(", ", list.Get(false, true).Select(Show)), "sick, any:has:Injury, any:has:Implant");
list.Clear(false, true);

Click(menu, ASMKeys.CondAddDisease);
Check("the disease submenu: the diseases by label", Labels(Menu()), "ASM.CondHasSub[Flu (Flu)], ASM.CondHasSub[Flu (Animal_Flu)]");
Click(Menu(), "ASM.CondHasSub[Flu (Animal_Flu)]");
Check("a disease adds the disease rule", string.Join(", ", list.Get(false, true).Select(Show)), "disease:has:Animal_Flu");

Click(menu, ASMKeys.CondAddInjury);
Check("the injury submenu: the injuries by label, same-labelled ones told apart by their defName", Labels(Menu()),
    "ASM.CondHasSub[Burn], ASM.CondHasSub[Cut (Cut)], ASM.CondHasSub[Cut (ExecutionCut)], ASM.CondHasSub[Missing body part], ASM.CondHasSub[Psychic burn (PsychicInjury)], ASM.CondHasSub[Psychic burn (PsychicInjurySkin)], ASM.CondHasSub[Psychic burn (PsychicInjurySolid)]");
Click(Menu(), "ASM.CondHasSub[Psychic burn (PsychicInjurySolid)]");
Check("an injury adds the rule by it", string.Join(", ", list.Get(false, true).Select(Show)), "disease:has:Animal_Flu, hediff:has:PsychicInjurySolid");

Click(menu, ASMKeys.CondAddImplant);
Check("the implant submenu", Labels(Menu()), "ASM.CondHasSub[Joywire], ASM.CondHasSub[Peg leg]");
Click(Menu(), "ASM.CondHasSub[Peg leg]");
Check("an implant adds the rule by it", string.Join(", ", list.Get(false, true).Select(Show)), "disease:has:Animal_Flu, hediff:has:PsychicInjurySolid, hediff:has:PegLeg");

Click(menu, ASMKeys.CondAddEffect);
Check("the effect submenu: an effect that shares a label with injuries is not told apart from them", Labels(Menu()), "ASM.CondHasSub[Alcohol], ASM.CondHasSub[Cut], ASM.CondHasSub[Sterilized]");
Click(Menu(), "ASM.CondHasSub[Cut]");
Check("an effect adds the rule by it", string.Join(", ", list.Get(false, true).Select(Show)), "disease:has:Animal_Flu, hediff:has:PsychicInjurySolid, hediff:has:PegLeg, hediff:has:CutSuppression");
CheckNoErrors("without an error in the log");

Console.WriteLine("the defs an integration claims");
Click(menu, ASMKeys.CondAddEffect);
ServiceRegistry.Add<IRuleDefsSource>(new Claiming(drunk));
Click(menu, ASMKeys.CondAddEffect);
Check("a claimed def leaves the menu of its kind", Labels(Menu()), "ASM.CondHasSub[Cut], ASM.CondHasSub[Sterilized]");
Check("the integration's traits are left out too: nuzzle is an effect by its marks, and not offered as one", Menu().Any(option => option.Label.Contains("Nuzzle")), false);

Console.WriteLine("labels");
Check("a label is the definition's, capitalized", LabelOf(cutSuppression), "Cut");
Check("one of two hediffs of a kind with one label gets its defName", LabelOf(executionCut), "Cut (ExecutionCut)");
Check("and the other one too", LabelOf(cut), "Cut (Cut)");
Check("an effect with the same label stays as it is", LabelOf(cutSuppression), "Cut");
Check("no hediff: the placeholder", LabelOf(null), "?");
Check("the rule's label says «has»", Has(psychic).Label, "ASM.CondHas[Psychic burn (PsychicInjury)]");
Check("and «has not»", HasNot(psychic).Label, "ASM.CondMissing[Psychic burn (PsychicInjury)]");
Check("a rule without its def shows the placeholder", new HediffPriorityRule().Label, "ASM.CondHas[?]");
Check("the disease rule's label comes through the same way", new DiseasePriorityRule { disease = animalFlu }.Label, "ASM.CondHas[Flu (Animal_Flu)]");
Check("«injured»", Any(HediffKind.Injury).Label, "ASM.CondInjuryAnyHas");
Check("«not injured»", Any(HediffKind.Injury, false).Label, "ASM.CondInjuryAnyMissing");
Check("«with an implant»", Any(HediffKind.Implant).Label, "ASM.CondImplantAnyHas");
Check("«without implants»", Any(HediffKind.Implant, false).Label, "ASM.CondImplantAnyMissing");

Console.WriteLine("whom a rule matches");
var byCut = Has(cut);
Check("«has it»: carries it, carries another, carries nothing, no pawn", YesNo(byCut.Matches(Carrying(cut, flu)), byCut.Matches(Carrying(flu)), byCut.Matches(Carrying()), byCut.Matches(null)), "True/False/False/False");
byCut.ChangeVariant();
Check("the variant turned — «has it not»", YesNo(byCut.Matches(Carrying(cut)), byCut.Matches(Carrying(sterilized)), byCut.Matches(Carrying()), byCut.Matches(null)), "False/True/True/True");
Check("a rule without its def matches nothing", YesNo(new HediffPriorityRule().Matches(Carrying(cut)), new HediffPriorityRule { has = false }.Matches(Carrying())), "False/False");

var injured = Any(HediffKind.Injury);
Check("«injured»: a cut, a missing part, an implant, an effect, nothing, no pawn",
    YesNo(injured.Matches(Carrying(cut)), injured.Matches(Carrying(missing)), injured.Matches(Carrying(pegLeg)), injured.Matches(Carrying(drunk)), injured.Matches(Carrying()), injured.Matches(null)),
    "True/True/False/False/False/False");
Check("an injury under an effect is found", injured.Matches(Carrying(drunk, burn)), true);
injured.ChangeVariant();
Check("«not injured»: a cut, an implant under an effect, nothing, no pawn",
    YesNo(injured.Matches(Carrying(cut)), injured.Matches(Carrying(pegLeg, drunk)), injured.Matches(Carrying()), injured.Matches(null)),
    "False/True/True/True");
var implanted = Any(HediffKind.Implant);
Check("«with an implant»: an added part, an implant, an injury", YesNo(implanted.Matches(Carrying(pegLeg)), implanted.Matches(Carrying(joywire)), implanted.Matches(Carrying(missing))), "True/True/False");
Check("«sick»: by the sick thought", YesNo(new DiseaseAnyPriorityRule().Matches(Carrying(flu)), new DiseaseAnyPriorityRule().Matches(Carrying(cut))), "True/False");
var noHealth = new Pawn { health = null! };
Check("a pawn without its health is matched by the negative rules only", YesNo(injured.Matches(noHealth), HasNot(cut).Matches(noHealth), Has(cut).Matches(noHealth)), "True/True/False");
CheckNoErrors("without an error in the log");

Console.WriteLine("validation");
// The list's model: every animal may carry a hediff of the kind that no rule mentions, so a rule by one hediff never
// covers the rule by any of the kind, and «has none» never covers «has it not».
Check("«injured» above «has it»: the lower rule is redundant", Problems(Any(HediffKind.Injury), Has(cut)), "1:- | 2:ASM.ValidationRedundant[1]");
Check("«has it» above «injured»: an animal with another injury is left to the lower rule", Problems(Has(cut), Any(HediffKind.Injury)), "1:- | 2:-");
Check("«not injured» above «has it not»: an animal with another injury is left to the lower rule", Problems(Any(HediffKind.Injury, false), HasNot(cut)), "1:- | 2:-");
Check("«has it not» above «not injured»: an animal without injuries has no cut either", Problems(HasNot(cut), Any(HediffKind.Injury, false)), "1:- | 2:ASM.ValidationRedundant[1]");
Check("the same injury twice: a duplicate, and the second one redundant as well", Problems(Has(cut), Has(cut)), "1:ASM.ValidationDuplicate[2] | 2:ASM.ValidationDuplicate[1],ASM.ValidationRedundant[1]");
Check("«injured» twice: a duplicate, and the second one redundant as well", Problems(Any(HediffKind.Injury), Any(HediffKind.Injury)), "1:ASM.ValidationDuplicate[2] | 2:ASM.ValidationDuplicate[1],ASM.ValidationRedundant[1]");
Check("«has it» and «has it not»: nothing is left for the rules below", Problems(Has(cut), HasNot(cut)), "1:- | 2:ASM.ValidationExhausts");
Check("«not injured» and «injured»: the same", Problems(Any(HediffKind.Injury, false), Any(HediffKind.Injury)), "1:- | 2:ASM.ValidationExhausts");
Check("an injury and an implant are of different groups", Problems(Has(cut), Has(pegLeg)), "1:- | 2:-");
Check("two injuries do not cover each other", Problems(Has(cut), Has(burn)), "1:- | 2:-");
Check("every injury of the table above «injured»: the validation does not know there are no others, and finds nothing",
    Problems(Has(burn), Has(cut), Has(executionCut), Has(missing), Has(psychic), Has(psychicSkin), Has(psychicSolid), Any(HediffKind.Injury)),
    "1:- | 2:- | 3:- | 4:- | 5:- | 6:- | 7:- | 8:-");
Check("«has it» and «has it not» above «injured»: they leave nothing", Problems(Has(burn), HasNot(burn), Any(HediffKind.Injury)), "1:- | 2:ASM.ValidationExhausts | 3:ASM.ValidationRedundant[1, 2]");
Check("«has it» and «has it not» above «not injured»: they leave nothing either", Problems(Has(burn), HasNot(burn), Any(HediffKind.Injury, false)), "1:- | 2:ASM.ValidationExhausts | 3:ASM.ValidationRedundant[2]");
Check("an implant above «with an implant»: an animal with another implant is left to the lower rule", Problems(Has(pegLeg), Any(HediffKind.Implant)), "1:- | 2:-");
Check("«has it not» above «without implants»: every animal without implants lacks this one too", Problems(HasNot(pegLeg), Any(HediffKind.Implant, false)), "1:- | 2:ASM.ValidationRedundant[1]");
Check("a lone «with an implant»: nothing is found", Problems(Any(HediffKind.Implant)), "1:-");
Check("a lone «not injured»: nothing is found", Problems(Any(HediffKind.Injury, false)), "1:-");
Check("«with an implant» above an implant", Problems(Any(HediffKind.Implant), Has(pegLeg)), "1:- | 2:ASM.ValidationRedundant[1]");
Check("an injury above «with an implant»: nothing to find", Problems(Has(cut), Any(HediffKind.Implant)), "1:- | 2:-");
Check("an implant above «injured»: nothing to find", Problems(Has(pegLeg), Any(HediffKind.Injury)), "1:- | 2:-");
Check("effects have no rule by any of them: two effects are both kept", Problems(Has(drunk), Has(sterilized)), "1:- | 2:-");
Check("the same effect twice", Problems(Has(drunk), Has(drunk)), "1:ASM.ValidationDuplicate[2] | 2:ASM.ValidationDuplicate[1]");
Check("diseases: «sick» above «sick with it»: the lower rule is redundant", Problems(new DiseaseAnyPriorityRule(), new DiseasePriorityRule { disease = flu }), "1:- | 2:ASM.ValidationRedundant[1]");
Check("diseases: «has it» above «sick»: an animal with another disease is left to «sick»", Problems(new DiseasePriorityRule { disease = flu }, new DiseaseAnyPriorityRule()), "1:- | 2:-");
Check("diseases: «healthy» above «not sick with it»: an animal with another disease is left to the lower rule", Problems(new DiseaseAnyPriorityRule { has = false }, new DiseasePriorityRule { has = false, disease = flu }), "1:- | 2:-");
Check("diseases: «not sick with it» above «healthy»: an animal without diseases is not sick with it either", Problems(new DiseasePriorityRule { has = false, disease = flu }, new DiseaseAnyPriorityRule { has = false }), "1:- | 2:ASM.ValidationRedundant[1]");
Check("diseases: «healthy» under two «not sick with it»: redundant, both claimers named", Problems(new DiseasePriorityRule { has = false, disease = flu }, new DiseasePriorityRule { has = false, disease = plague }, new DiseaseAnyPriorityRule { has = false }), "1:- | 2:- | 3:ASM.ValidationRedundant[1],ASM.ValidationRedundant[2]");
Check("diseases: three claimers, two needed", Problems(new DiseasePriorityRule { disease = flu }, new DiseasePriorityRule { disease = plague }, new DiseasePriorityRule { has = false, disease = flu }, new DiseasePriorityRule { disease = malaria }),
    "1:- | 2:- | 3:ASM.ValidationExhausts | 4:ASM.ValidationRedundant[1, 3]");
Check("diseases are not injuries: a disease above «injured»", Problems(new DiseasePriorityRule { disease = flu }, Any(HediffKind.Injury)), "1:- | 2:-");
Check("«injured» above an implant: the implant is of another group", Problems(Any(HediffKind.Injury), Has(pegLeg)), "1:- | 2:-");
Check("«with an implant» above an injury: the injury is of another group", Problems(Any(HediffKind.Implant), Has(cut)), "1:- | 2:-");
Check("the groups do not see one another: an injury does not close an implant rule", Problems(HasNot(cut), Any(HediffKind.Implant, false)), "1:- | 2:-");
Check("and an implant does not close an injury one", Problems(Has(pegLeg), Any(HediffKind.Injury)), "1:- | 2:-");
Check("a lone «sick»: nothing is found", Problems(new DiseaseAnyPriorityRule()), "1:-");
CheckNoErrors("without an error in the log");

Console.WriteLine("the V2 file form");
string Tidy(string xml) => Regex.Replace(xml.Replace(" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"", "").Replace(" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\"", "").Replace("<?xml version=\"1.0\" encoding=\"utf-16\"?>", ""), @"\r?\n\s*", "");
var converter = new V2PriorityListPresetConverter();
list.Clear(false, true);
list.Add(true, true, HasNot(cut));
list.Add(true, true, Any(HediffKind.Implant));
var file = converter.ToFile(new PriorityListPreset { Rules = list.ToPreset((true, true)) }, PresetScope.PriorityList);
Console.WriteLine("  " + Tidy(file.Content));
Check("a rule by a hediff and one by any of a kind", Tidy(file.Content),
    "<PriorityList><Rules><Rule xsi:type=\"Hediff\"><Has>false</Has><Hediff>Cut</Hediff></Rule><Rule xsi:type=\"HediffAny\"><Has>true</Has><Kind>Implant</Kind></Rule></Rules></PriorityList>");
// The entries of the file as their fields: type, «has», and the hediff's or the kind's name.
string ShowDto(BasePriorityRulePreset dto) => dto switch
{
    HediffRulePreset hediff => $"Hediff({hediff.Has}, {hediff.Hediff})",
    HediffAnyRulePreset any => $"HediffAny({any.Has}, {any.Kind})",
    _ => dto.GetType().Name
};
var read = converter.ToModel(file)!;
Check("there and back", string.Join(", ", read.Rules.Select(ShowDto)), "Hediff(False, Cut), HediffAny(True, Implant)");

PresetFile OfContent(string content) => new() { Version = PresetFormat.CurrentVersion, Scope = PresetScope.PriorityList, Type = V2PriorityListPreset.FileTypeName, Content = content };
var written = converter.ToModel(OfContent("<PriorityList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Rules><Rule xsi:type=\"Hediff\"><Has>false</Has><Hediff>Cut</Hediff></Rule><Rule xsi:type=\"HediffAny\"><Kind>Implant</Kind></Rule></Rules></PriorityList>"))!;
Check("a hand-written file: the entries as written — no «has» is «has not»", string.Join(", ", written.Rules.Select(ShowDto)), "Hediff(False, Cut), HediffAny(False, Implant)");
var fromFile = new KindPrioritySettings();
fromFile.FromPreset(written.Rules, (true, true));
Check("and the rules they make", string.Join(", ", fromFile.Get(true, true).Select(Show)), "hediff:no:Cut, any:no:Implant");
// An entry whose def this game lacks is left to PR #48 (feature/preset-skip-dead-rules): the base of this branch keeps it.
fromFile.FromPreset([new HediffRulePreset { Hediff = "Gone" }, new HediffRulePreset { Hediff = "Cut", Has = false }], (true, true));
Console.WriteLine("  an entry whose def this game lacks: " + string.Join(", ", fromFile.Get(true, true).Select(Show)) + " (skipped from PR #48 on)");
Log.Errors.Clear();
Check("«any» by a kind that has no such rule reads as the injury one", string.Join(", ", new[] { "Disease", "Effect", "Forgotten", "" }.Select(kind => Show(new HediffAnyRulePreset { Kind = kind }.ToSetting()))), "any:no:Injury, any:no:Injury, any:no:Injury, any:no:Injury");
Check("and one without the kind at all", Show(new V2HediffAnyRuleConverter().ToModel(new V2HediffAnyRulePreset()).ToSetting()), "any:no:Injury");
CheckNoErrors("without an error in the log");

var specialConverter = new V2SpecialListPresetConverter();
var forceCull = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
forceCull.Add([new ConditionCullRule { condition = HasNot(cut) }]);
var specialFile = specialConverter.ToFile(forceCull.ToPreset(), PresetScope.SpecialList);
Console.WriteLine("  " + Tidy(specialFile.Content));
Check("a special rule by a hediff condition", Tidy(specialFile.Content),
    "<SpecialList><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\" AgeScope=\"Both\" GenderScope=\"Any\"><Condition xsi:type=\"Hediff\"><Has>false</Has><Hediff>Cut</Hediff></Condition></Rule></Rules></SpecialList>");
forceCull.Clear();
forceCull.FromPreset(specialConverter.ToModel(specialFile)!);
Check("there and back", string.Join(", ", forceCull.rules.Select(ShowSpecial)), "cull[hediff:no:Cut Both/Any]");

Console.WriteLine("the special lists' add menu");
// The priority lists' options, and the composite's entry after them: it is made in its editor (composite-conditions-check).
const string SpecialOptions = OthersBefore + HediffOptions + OthersAfter + ", ASM.CompositeAdd";
var source = new ConditionSpecialRulesSource();
Check("the condition source is always available", source.Available, true);

foreach (var specialList in Enum.GetValues<SpecialListKind>())
{
    var name = specialList == SpecialListKind.Protect ? "protection" : "force-cull";
    var options = new List<FloatMenuOption>();
    var added = new List<IEnumerable<ISpecialRule>>();
    Find.WindowStack.Windows.Clear();
    source.AddRuleOptions(options, specialList, animalDef, added.Add);
    Check($"the {name} list's menu holds the priority lists' options, then the composite's entry", Labels(options), SpecialOptions);

    Click(options, ASMKeys.CondInjuryAnyHas);
    Check($"«injured» brings one {name} rule by it", string.Join(", ", added.SelectMany(rules => rules).Select(ShowSpecial)),
        specialList == SpecialListKind.Protect ? "protect[any:has:Injury keep=1 Both/Any]" : "cull[any:has:Injury Both/Any]");
    added.Clear();

    Click(options, ASMKeys.CondAddImplant);
    Click(Menu(), "ASM.CondHasSub[Peg leg]");
    Check($"an implant of the submenu brings one {name} rule by it", string.Join(", ", added.SelectMany(rules => rules).Select(ShowSpecial)),
        specialList == SpecialListKind.Protect ? "protect[hediff:has:PegLeg keep=1 Both/Any]" : "cull[hediff:has:PegLeg Both/Any]");
    Check("one rule per choice", added.SelectMany(rules => rules).Count(), 1);
}

var cullByInjury = new ConditionCullRule { condition = Any(HediffKind.Injury) };
Check("the special rule matches by its condition", YesNo(cullByInjury.Matches(Carrying(missing)), cullByInjury.Matches(Carrying(pegLeg))), "True/False");
var protectByHediff = new ConditionProtectRule { condition = HasNot(cut), keepCount = 2 };
var herd = new List<Pawn> { Carrying(cut), Carrying(), Carrying(burn), Carrying(sterilized) };
Check("the protection keeps the first N the condition matches", string.Join(", ", protectByHediff.SelectProtected(herd).Select(pawn => herd.IndexOf(pawn))), "1, 2");
var replacements = new ConditionReplacements();
replacements.Queue(cullByInjury, Has(cut));
replacements.Queue(cullByInjury, Any(HediffKind.Implant));
Check("conditions picked for the replace button split the rule", string.Join(", ", replacements.Take(cullByInjury)!.Select(ShowSpecial)), "cull[hediff:has:Cut Both/Any], cull[any:has:Implant Both/Any]");
CheckNoErrors("without an error in the log");

Console.WriteLine("the game's own hediff defs");
// The survey table of the game's defs: defName, label, class and the flags, with the kind read by its own rule.
var tablePath = Environment.GetEnvironmentVariable("HEDIFF_TABLE") ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Data/hediffs/kinds.csv"));

if (!File.Exists(tablePath))
{
    Console.WriteLine($"  no table at {tablePath}: skipped");
}
else
{
    var rows = File.ReadAllLines(tablePath).Select(line => Regex.Matches(line, "\"((?:[^\"]|\"\")*)\"").Select(match => match.Groups[1].Value.Replace("\"\"", "\"")).ToArray()).Skip(1).ToArray();
    Type? ClassOf(string name) => name switch
    {
        "" => null,
        "Hediff_Injury" => typeof(Hediff_Injury),
        "Hediff_MissingPart" => typeof(Hediff_MissingPart),
        // Every other class of the game's descends from HediffWithComps, and none from an injury's.
        _ => typeof(HediffWithComps)
    };
    var gameDefs = rows.Select(row => Def(row[0], row[1], sick: row[3] == "true", part: row[4] == "true", hediffClass: ClassOf(row[2]))).ToArray();
    ListDefs(gameDefs);

    var wrongKind = rows.Where((row, index) => gameDefs[index].GetKind().ToString() != row[5]).Select(row => row[0]).ToArray();
    Check("the kind of each of the game's defs", $"{gameDefs.Length} defs, wrong: {wrongKind.Length}{(wrongKind.Length > 0 ? " (" + string.Join(", ", wrongKind) + ")" : "")}", $"{rows.Length} defs, wrong: 0");
    Console.WriteLine("  " + string.Join(", ", Enum.GetNames<HediffKind>().Select(kind => $"{kind}: {gameDefs.Count(def => def.GetKind().ToString() == kind)}")));

    // The label a def is shown under: its own, and the defName in parentheses when another def of its kind has the
    // same label — read from the table by its own count.
    var ofOneLabel = gameDefs.ToDictionary(def => def.defName!, def => def.LabelCap.ToString() + (rows.Count(row => row[1] == def.label && row[5] == def.GetKind().ToString()) > 1 ? $" ({def.defName})" : ""));
    var wrongLabel = gameDefs.Where(def => LabelOf(def) != ofOneLabel[def.defName!]).Select(def => def.defName).ToArray();
    Check("the label of each of them", string.Join(", ", wrongLabel), "");
    var toldApart = gameDefs.Where(def => ofOneLabel[def.defName!].Contains('(')).ToArray();
    Check("those told apart", string.Join("; ", toldApart.Select(LabelOf)), string.Join("; ", toldApart.Select(def => ofOneLabel[def.defName!])));

    // The add menu's submenus, as the player opens them.
    int SubmenuCount(string opener)
    {
        Find.WindowStack.Windows.Clear();
        list.OpenAddRuleMenu(false, true, animalDef);
        Click(Menu(), opener);
        return Menu().Count;
    }

    Console.WriteLine("  told apart by their defName: " + string.Join("; ", toldApart.Take(10).Select(def => LabelOf(def) + " = " + def.defName)) + ", ...");
    Check("the disease submenu", SubmenuCount(ASMKeys.CondAddDisease), 21);
    Check("the injury submenu", SubmenuCount(ASMKeys.CondAddInjury), 27);
    Check("the implant submenu", SubmenuCount(ASMKeys.CondAddImplant), 68);
    Check("the effect submenu: none of them is a claimed one", SubmenuCount(ASMKeys.CondAddEffect), 208);
    CheckNoErrors("without an error in the log");
}

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

// A source that claims defs for an integration's own rules.
class Claiming(params HediffDef[] defs) : IRuleDefsSource
{
    public IEnumerable<HediffDef> Defs => defs;
}
