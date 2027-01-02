// The hediff groups of the priority lists, run on the real mod and integration assemblies outside the game: the kind
// of a hediff by its definition's marks — over the game's own hediff defs, taken from a table of them —, the add
// menu's options and submenus (clicked the way the player clicks them), the labels that tell same-labelled hediffs
// apart, whom the rules match, the list's validation, the V2 file form; and the hediff conditions of the special
// lists, which hold code of their own: their add-condition menu's options and submenus, the labels, whom the
// conditions match, the rules by them, the save and file forms. Not here: the drawing of a row.
// The game's assembly is a stand-in (asm-stub): the Scribe the rules reach, menus that keep their options, a def
// database holding what this table lists; the integration's is a stand-in too.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...] [-p:HediffTable=...]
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
HediffDef Def(string defName, string label, bool sick = false, bool part = false, Type? hediffClass = null, bool infection = false) =>
    GenDefDatabase.Register(new HediffDef { defName = defName, label = label, makesSickThought = sick, countsAsAddedPartOrImplant = part, hediffClass = hediffClass, isInfection = infection });

// What the def database holds: the table's list replaces the previous one, as a reload of the defs would.
void ListDefs(params HediffDef[] defs)
{
    DefDatabase<HediffDef>.AllDefsListForReading.Clear();
    DefDatabase<HediffDef>.AllDefsListForReading.AddRange(defs);
}

// A hediff of the def as the game makes it: of the def's class, when it names one.
Hediff Make(HediffDef def)
{
    var hediff = def.hediffClass is { } hediffClass && typeof(Hediff).IsAssignableFrom(hediffClass) ? (Hediff)Activator.CreateInstance(hediffClass) : new Hediff();
    hediff.def = def;
    return hediff;
}

// A scar of the def: the injury healed and stayed, as the game marks it — permanent.
Hediff Scar(HediffDef def)
{
    var injury = (Hediff_Injury)Make(def);
    injury.AddComp<HediffComp_GetsPermanent>().IsPermanent = true;
    return injury;
}

// A pawn carrying the hediffs, each as a hediff of its def's class.
Pawn Carrying(params HediffDef[] carries) => CarryingHediffs([.. carries.Select(Make)]);

// A pawn carrying hediffs as they are — a scar among the wounds, say.
Pawn CarryingHediffs(params Hediff[] carried) => new()
{
    health = new() { hediffSet = new() { hediffs = [.. carried] } }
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

string ShowCondition(SpecialListCondition condition) => condition switch
{
    HediffCondition hediff => $"hediff:{(hediff.has ? "has" : "no")}:{hediff.hediff?.defName}",
    HediffAnyCondition any => $"any:{(any.has ? "has" : "no")}:{any.kind}",
    _ => condition.GetType().Name
};
string ShowSpecial(ISpecialRule rule) => rule switch
{
    ConditionProtectRule protect => $"protect[{ShowCondition(protect.condition!)} keep={protect.keepCount} {protect.ageScope}/{protect.genderScope}]",
    ConditionCullRule cull => $"cull[{ShowCondition(cull.condition!)} {cull.ageScope}/{cull.genderScope}]",
    _ => "OTHER:" + rule.GetType().Name
};

HediffPriorityRule Has(HediffDef hediff) => new() { has = true, hediff = hediff };
HediffPriorityRule HasNot(HediffDef hediff) => new() { has = false, hediff = hediff };
HediffAnyPriorityRule Any(HediffAnyKind kind, bool has = true) => new() { has = has, kind = kind };

HediffCondition HasCond(HediffDef hediff) => new() { has = true, hediff = hediff };
HediffCondition HasNotCond(HediffDef hediff) => new() { has = false, hediff = hediff };
HediffAnyCondition AnyCond(HediffAnyConditionKind kind, bool has = true) => new() { has = has, kind = kind };

// The label a condition by the hediff shows it under: the condition's own, without the «has» around it.
string LabelOfCondition(HediffDef? hediff) => new HediffCondition { hediff = hediff }.Label["ASM.CondHas[".Length..^1];

// The list's validation: per rule (1-based) its problems, "-" when it has none. The first line of a message alone —
// its headline: a closure message tells of the group's sets on the lines after it, and those are checked whole by
// closed-sets-check.
string Problems(params BasePriorityRule[] rules)
{
    var settings = new KindPrioritySettings();

    foreach (var rule in rules)
    {
        settings.Add(true, true, rule);
    }

    return string.Join(" | ", settings.Validate(true, true).Select((problems, index) => $"{index + 1}:" + (problems is { Count: > 0 } ? string.Join(",", problems.Distinct().Select(message => message.Split('\n')[0])) : "-")));
}

// The rule as a message names it: the caption of its row and its 1-based number. No language data outside the game,
// so the stand-in shows the key of the name and its two arguments; the number is the rule's place in the list.
string Ref(BasePriorityRule rule, int number) => $"ASM.ValidationRuleRef[{rule.Label}, {number}]";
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
// The categories by the definition: a wound infection is an injury, a disease and an infection at once; a disease
// infection; an infection of a mod that makes no sick thought; addictions of the game's addiction class; drunkenness
// is none; another body part that is gone, which no rule names.
var woundInfection = Def("WoundInfection", "wound infection", sick: true, hediffClass: typeof(Hediff_Injury), infection: true);
var malariaInfection = Def("MalariaInfection", "malaria infection", sick: true, infection: true);
var modInfection = Def("ModInfection", "mod infection", infection: true);
var alcohol = Def("AlcoholAddiction", "alcohol addiction", hediffClass: typeof(Hediff_Addiction));
var luciferium = Def("LuciferiumAddiction", "luciferium addiction", hediffClass: typeof(Hediff_Addiction));
var otherAddiction = Def("GoJuiceAddiction", "go-juice addiction", hediffClass: typeof(Hediff_Addiction));
var otherMissing = Def("OtherMissingBodyPart", "other missing body part", hediffClass: typeof(Hediff_MissingPart));
var sterilized = Def("Sterilized", "sterilized");
var nuzzle = Def("AnimalTrait_Nuzzle", "nuzzle");
var pregnant = Def("Pregnant", "pregnant", hediffClass: typeof(Hediff_Pregnant));

ListDefs(burn, cut, executionCut, missing, psychic, psychicSkin, psychicSolid, pegLeg, joywire, cutSuppression, drunk, sterilized, flu, animalFlu, nuzzle, pregnant);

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

// The label of an option of a general rule — one with a «has» and a «has not» variant — under the stand-in's
// translation, which gives the key for the text: the key of the common name of what the rule checks (ASM-0027). The
// keys are written as they are, not through ASMKeys: so the harness builds against a build without them and names
// the options that are wrong there. The names are the conditions' too — the two menus read alike.
const string PregnancyName = "ASM.CondGeneralPregnancy";
const string BondName = "ASM.CondGeneralBond";
const string AnyDiseaseName = "ASM.CondGeneralAnyDisease";
const string AnyInjuryName = "ASM.CondGeneralAnyInjury";
const string AnyLastingInjuryName = "ASM.CondGeneralAnyLastingInjury";
const string AnyImplantName = "ASM.CondGeneralAnyImplant";
const string AnyTraitName = "ASM.CondGeneralAnyTrait";

string HediffOptions = string.Join(", ", ASMKeys.CondAddDisease, AnyDiseaseName, ASMKeys.CondAddInjury,
    AnyInjuryName, AnyLastingInjuryName, ASMKeys.CondAddImplant,
    AnyImplantName, ASMKeys.CondAddEffect);
string OthersBefore = $"{PregnancyName}, {BondName}, ";
string OthersAfter = $", {ASMKeys.CondAddTraining}, {ASMKeys.CondTrainingLevel}, {ASMKeys.CondAddTrait}, {AnyTraitName}";

Console.WriteLine("the add menu");
var menu = OpenMenu(false);
Check("the adult female bucket: every source's options, the hediff ones in the middle", Labels(menu), OthersBefore + HediffOptions + OthersAfter);
Check("the adult male bucket has no pregnancy option", Labels(OpenMenu()), OthersBefore.Replace($"{PregnancyName}, ", "") + HediffOptions + OthersAfter);
Check("a young bucket is the same", Labels(OpenMenu(true, false)), Labels(menu).Replace($"{PregnancyName}, ", ""));

Console.WriteLine("the names of the general rules' options — the spec rule «Названия пунктов общих правил» (ASM-0027)");
// A general option — of a rule by no concrete hediff, trainable or trait — is named by the common name of what the
// rule checks, neither by a variant nor by both: a variant alone hides the other one, the two together are a list.
// What the option does is apart: it adds the «has» variant, one click on the row's label makes it «has not».
string GetNamesByVariants(List<FloatMenuOption> options, string label)
{
    list.Clear(false, true);
    Click(options, label);
    var added = list.Get(false, true).Single().Label;
    list.ChangeVariant(RuleBuckets.GetBucket(false, true), 0);
    var clicked = list.Get(false, true).Single().Label;
    list.Clear(false, true);

    return $"{added} / {clicked}";
}

// The fault of a general option's name: it is one of the rule's two variants, or it names both of them.
string NameFault(string label, string hasKey, string missingKey) =>
    label == hasKey || label == missingKey ? "a variant" : label.Contains(hasKey) && label.Contains(missingKey) ? "both variants named" : "none";

// The general rules of both families, by the keys of their two variants and of the common name of their option: the
// same seven in the priority lists and in the special lists.
var general = new[]
{
    ("pregnancy", ASMKeys.CondPregnantHas, ASMKeys.CondPregnantMissing, PregnancyName),
    ("bond", ASMKeys.CondBondHas, ASMKeys.CondBondMissing, BondName),
    ("any disease", ASMKeys.CondDiseaseAnyHas, ASMKeys.CondDiseaseAnyMissing, AnyDiseaseName),
    ("any injury", ASMKeys.CondInjuryAnyHas, ASMKeys.CondInjuryAnyMissing, AnyInjuryName),
    ("any lasting injury", ASMKeys.CondInjuryLastingHas, ASMKeys.CondInjuryLastingMissing, AnyLastingInjuryName),
    ("any implant", ASMKeys.CondImplantAnyHas, ASMKeys.CondImplantAnyMissing, AnyImplantName),
    ("any trait", ASMKeys.CondTraitHas, ASMKeys.CondTraitMissing, AnyTraitName)
};

foreach (var (rule, hasKey, missingKey, nameKey) in general)
{
    var option = menu.FirstOrDefault(candidate => candidate.Label == nameKey);
    var byVariants = menu.Where(candidate => candidate.Label.ToString().Contains(hasKey) || candidate.Label.ToString().Contains(missingKey))
        .Select(candidate => candidate.Label.ToString()).ToArray();

    Check($"«{rule}»: the option is named by the common name of what the rule checks — neither a variant nor both; it adds the «has» variant, one click on the row's label makes it «has not»",
        option is null
            ? $"no option named «{nameKey}»; named by the rule's variants: {(byVariants.Length == 0 ? "none" : string.Join("; ", byVariants))}"
            : $"{option.Label} | fault: {NameFault(option.Label, hasKey, missingKey)} | {GetNamesByVariants(menu, nameKey)}",
        $"{nameKey} | fault: none | {hasKey} / {missingKey}");
}

Check("«training level»: the option is named by its common name, not by the one level it adds — the rule it adds is «untrained»",
    $"{menu.Single(option => option.Label == ASMKeys.CondTrainingLevel).Label} | the rule added: {GetNamesByVariants(menu, ASMKeys.CondTrainingLevel).Split(" / ")[0]}",
    $"{ASMKeys.CondTrainingLevel} | the rule added: {ASMKeys.CondTrainingNone}");
Check("the options of the concrete rules keep their names", string.Join(", ", menu.Where(option => option.Label.ToString().StartsWith("ASM.CondAdd")).Select(option => option.Label)),
    "ASM.CondAddDisease, ASM.CondAddInjury, ASM.CondAddImplant, ASM.CondAddEffect, ASM.CondAddTraining, ASM.CondAddTrait");
list.Clear(false, true);

Click(menu, AnyDiseaseName);
Click(menu, AnyInjuryName);
Click(menu, AnyLastingInjuryName);
Click(menu, AnyImplantName);
Check("«sick», «injured», «maimed» and «with an implant» add the rules by any of the kind", string.Join(", ", list.Get(false, true).Select(Show)), "sick, any:has:Injury, any:has:LastingInjury, any:has:Implant");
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

Click(menu, ASMKeys.CondAddEffect);
Check("the effect submenu leaves the pregnancy out: the pregnancy rule has an option of its own", Labels(Menu()), "ASM.CondHasSub[Alcohol], ASM.CondHasSub[Cut], ASM.CondHasSub[Sterilized]");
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
Check("the disease rule's label names it a disease", new DiseasePriorityRule { disease = animalFlu }.Label, "ASM.CondHasDisease[Flu (Animal_Flu)]");
Check("«injured»", Any(HediffAnyKind.Injury).Label, "ASM.CondInjuryAnyHas");
Check("«not injured»", Any(HediffAnyKind.Injury, false).Label, "ASM.CondInjuryAnyMissing");
Check("«with an implant»", Any(HediffAnyKind.Implant).Label, "ASM.CondImplantAnyHas");
Check("«without implants»", Any(HediffAnyKind.Implant, false).Label, "ASM.CondImplantAnyMissing");
Check("«maimed»", Any(HediffAnyKind.LastingInjury).Label, "ASM.CondInjuryLastingHas");
Check("«not maimed»", Any(HediffAnyKind.LastingInjury, false).Label, "ASM.CondInjuryLastingMissing");
Check("«infected»", Any(HediffAnyKind.Infection).Label, "ASM.CondInfectionHas");
Check("«not infected»", Any(HediffAnyKind.Infection, false).Label, "ASM.CondInfectionMissing");
Check("«missing body part»", Any(HediffAnyKind.MissingPart).Label, "ASM.CondMissingPartHas");
Check("«all parts intact»", Any(HediffAnyKind.MissingPart, false).Label, "ASM.CondMissingPartMissing");
Check("«with addiction»", Any(HediffAnyKind.Addiction).Label, "ASM.CondAddictionHas");
Check("«without addictions»", Any(HediffAnyKind.Addiction, false).Label, "ASM.CondAddictionMissing");

Console.WriteLine("whom a rule matches");
var byCut = Has(cut);
Check("«has it»: carries it, carries another, carries nothing, no pawn", YesNo(byCut.Matches(Carrying(cut, flu)), byCut.Matches(Carrying(flu)), byCut.Matches(Carrying()), byCut.Matches(null)), "True/False/False/False");
byCut.ChangeVariant();
Check("the variant turned — «has it not»", YesNo(byCut.Matches(Carrying(cut)), byCut.Matches(Carrying(sterilized)), byCut.Matches(Carrying()), byCut.Matches(null)), "False/True/True/True");
Check("a rule without its def matches nothing", YesNo(new HediffPriorityRule().Matches(Carrying(cut)), new HediffPriorityRule { has = false }.Matches(Carrying())), "False/False");

var injured = Any(HediffAnyKind.Injury);
Check("«injured»: a cut, a scar, a missing part, an implant, an effect, nothing, no pawn",
    YesNo(injured.Matches(Carrying(cut)), injured.Matches(CarryingHediffs(Scar(cut))), injured.Matches(Carrying(missing)), injured.Matches(Carrying(pegLeg)), injured.Matches(Carrying(drunk)), injured.Matches(Carrying()), injured.Matches(null)),
    "True/False/False/False/False/False/False");
var maimed = Any(HediffAnyKind.LastingInjury);
Check("«maimed»: a cut, a scar, a missing part, an implant, an effect, nothing, no pawn",
    YesNo(maimed.Matches(Carrying(cut)), maimed.Matches(CarryingHediffs(Scar(cut))), maimed.Matches(Carrying(missing)), maimed.Matches(Carrying(pegLeg)), maimed.Matches(Carrying(drunk)), maimed.Matches(Carrying()), maimed.Matches(null)),
    "False/True/True/False/False/False/False");
Check("an animal with a wound and a scar is both", YesNo(injured.Matches(CarryingHediffs(Make(burn), Scar(cut))), maimed.Matches(CarryingHediffs(Make(burn), Scar(cut)))), "True/True");
Check("and the rule by one injury does not tell them apart: a scar of the cut is the cut", YesNo(Has(cut).Matches(CarryingHediffs(Scar(cut))), HasNot(cut).Matches(CarryingHediffs(Scar(cut)))), "True/False");
Check("an injury under an effect is found", injured.Matches(Carrying(drunk, burn)), true);
injured.ChangeVariant();
Check("«not injured»: a cut, a scar, an implant under an effect, nothing, no pawn",
    YesNo(injured.Matches(Carrying(cut)), injured.Matches(CarryingHediffs(Scar(cut))), injured.Matches(Carrying(pegLeg, drunk)), injured.Matches(Carrying()), injured.Matches(null)),
    "False/True/True/True/True");
var implanted = Any(HediffAnyKind.Implant);
Check("«with an implant»: an added part, an implant, an injury", YesNo(implanted.Matches(Carrying(pegLeg)), implanted.Matches(Carrying(joywire)), implanted.Matches(Carrying(missing))), "True/True/False");
Check("«sick»: by the sick thought", YesNo(new DiseaseAnyPriorityRule().Matches(Carrying(flu)), new DiseaseAnyPriorityRule().Matches(Carrying(cut))), "True/False");
var noHealth = new Pawn { health = null! };
Check("a pawn without its health is matched by the negative rules only", YesNo(injured.Matches(noHealth), HasNot(cut).Matches(noHealth), Has(cut).Matches(noHealth)), "True/True/False");

Console.WriteLine("the variants by the categories of hediffs — the spec rule «Варианты по категориям хедиффов»");
var infected = Any(HediffAnyKind.Infection);
Check("«infected»: a wound infection, a disease infection, an infection without a sick thought, a cut, an addiction, an implant, nothing, no pawn",
    YesNo(infected.Matches(Carrying(woundInfection)), infected.Matches(Carrying(malariaInfection)), infected.Matches(Carrying(modInfection)), infected.Matches(Carrying(cut)), infected.Matches(Carrying(alcohol)), infected.Matches(Carrying(pegLeg)), infected.Matches(Carrying()), infected.Matches(null)),
    "True/True/True/False/False/False/False/False");
var withoutPart = Any(HediffAnyKind.MissingPart);
Check("«missing body part»: a missing part, another one, a scar, a cut, an implant, nothing, no pawn",
    YesNo(withoutPart.Matches(Carrying(missing)), withoutPart.Matches(Carrying(otherMissing)), withoutPart.Matches(CarryingHediffs(Scar(cut))), withoutPart.Matches(Carrying(cut)), withoutPart.Matches(Carrying(pegLeg)), withoutPart.Matches(Carrying()), withoutPart.Matches(null)),
    "True/True/False/False/False/False/False");
Check("an animal without a part is «missing body part» and maimed both; the infection and the addiction are no injuries",
    YesNo(withoutPart.Matches(Carrying(missing)), Any(HediffAnyKind.LastingInjury).Matches(Carrying(missing)), Any(HediffAnyKind.Injury).Matches(Carrying(woundInfection)), Any(HediffAnyKind.LastingInjury).Matches(Carrying(alcohol))),
    "True/True/False/False");
var addicted = Any(HediffAnyKind.Addiction);
Check("«with addiction»: alcohol, luciferium, drunkenness, an implant, nothing, no pawn",
    YesNo(addicted.Matches(Carrying(alcohol)), addicted.Matches(Carrying(luciferium)), addicted.Matches(Carrying(drunk)), addicted.Matches(Carrying(pegLeg)), addicted.Matches(Carrying()), addicted.Matches(null)),
    "True/True/False/False/False/False");
Check("«no» of each category on an animal without the hediffs, and on one without its health",
    YesNo(Any(HediffAnyKind.Infection, false).Matches(Carrying(cut, drunk)), Any(HediffAnyKind.MissingPart, false).Matches(CarryingHediffs(Scar(cut))), Any(HediffAnyKind.Addiction, false).Matches(Carrying(pegLeg)), Any(HediffAnyKind.Infection, false).Matches(noHealth)),
    "True/True/True/True");
Check("the preset's Kind names the category: the six are read, another name is the injury",
    string.Join("/", new[] { "Injury", "LastingInjury", "Implant", "Infection", "MissingPart", "Addiction", "Nonsense" }.Select(name => new HediffAnyPriorityRule(new HediffAnyRulePreset { Kind = name }).kind.ToString())),
    "Injury/LastingInjury/Implant/Infection/MissingPart/Addiction/Injury");
var round = Any(HediffAnyKind.Injury);
Check("a click on the row's caption turns «has» to «missing» of the category, then «has» of the next one, round the five: injured → not injured → maimed → not maimed → infected → not infected → missing body part → all parts intact → with addiction → without addictions → injured",
    string.Join(" → ", Enumerable.Range(0, 11).Select(_ => { var caption = round.Label; round.ChangeVariant(); return caption; })),
    "ASM.CondInjuryAnyHas → ASM.CondInjuryAnyMissing → ASM.CondInjuryLastingHas → ASM.CondInjuryLastingMissing → ASM.CondInfectionHas → ASM.CondInfectionMissing → ASM.CondMissingPartHas → ASM.CondMissingPartMissing → ASM.CondAddictionHas → ASM.CondAddictionMissing → ASM.CondInjuryAnyHas");
var implantRound = Any(HediffAnyKind.Implant);
Check("the implant is outside the round: its click turns «has» alone",
    string.Join(" → ", Enumerable.Range(0, 4).Select(_ => { var caption = implantRound.Label; implantRound.ChangeVariant(); return caption; })),
    "ASM.CondImplantAnyHas → ASM.CondImplantAnyMissing → ASM.CondImplantAnyHas → ASM.CondImplantAnyMissing");
CheckNoErrors("without an error in the log");

Console.WriteLine("validation");
// The list's model: every animal may carry a hediff of the kind that no rule mentions, so a rule by one hediff never
// covers the rule by any of the kind, and «has none» never covers «has it not».
// An injury is in one of two states — a wound that still heals, or a lasting one (a scar, a body part that is gone) —
// and the rule by one injury does not tell them apart: one «any» alone does not cover such a rule, and «not injured»
// still holds for an animal with a scar.
Check("«injured» above «has it»: the rule by one injury stays — the animal may carry a scar of it", Problems(Any(HediffAnyKind.Injury), Has(cut)), "1:- | 2:-");
Check("«maimed» above «has it»: the same — the animal may carry a wound of it", Problems(Any(HediffAnyKind.LastingInjury), Has(cut)), "1:- | 2:-");
Check("«has it» above «injured»: an animal with another injury is left to the lower rule", Problems(Has(cut), Any(HediffAnyKind.Injury)), "1:- | 2:-");
Check("«injured» and «maimed» above «has it»: every animal with the injury is taken", Problems(Any(HediffAnyKind.Injury), Any(HediffAnyKind.LastingInjury), Has(cut)), $"1:- | 2:- | 3:ASM.ValidationRedundant[{Ref(Any(HediffAnyKind.Injury), 1)}, {Ref(Any(HediffAnyKind.LastingInjury), 2)}]");
Check("«not injured» above «has it not»: an animal with another injury is left to the lower rule", Problems(Any(HediffAnyKind.Injury, false), HasNot(cut)), "1:- | 2:-");
// The user's list of 2026-12-11: «Нет: ожог вакуумом», «Ранено». An animal without the hediff goes to the first rule, one
// with a wound of it to the second; one with a scar of it — to neither, so nothing is closed here.
Check("«has it not» above «injured»: nothing, another wound, a wound of the hediff, a scar of it — the scar is taken by neither",
    YesNo(new Pawn[] { Carrying(), Carrying(cut), Carrying(burn), CarryingHediffs(Scar(burn)) }
        .Select(pawn => HasNot(burn).Matches(pawn) || Any(HediffAnyKind.Injury).Matches(pawn)).ToArray()),
    "True/True/True/False");
Check("«has it not» above «injured»: nothing to mark", Problems(HasNot(burn), Any(HediffAnyKind.Injury)), "1:- | 2:-");
Check("«has it not» above «injured» and «maimed»: without the hediff, with another wound, with a wound of it, with a scar of it — every animal is taken",
    YesNo(new Pawn[] { Carrying(), Carrying(cut), Carrying(burn), CarryingHediffs(Scar(burn)) }
        .Select(pawn => HasNot(burn).Matches(pawn) || Any(HediffAnyKind.Injury).Matches(pawn) || Any(HediffAnyKind.LastingInjury).Matches(pawn)).ToArray()),
    "True/True/True/True");
Check("and the last of them closes the list", Problems(HasNot(burn), Any(HediffAnyKind.Injury), Any(HediffAnyKind.LastingInjury)), "1:- | 2:- | 3:ASM.ValidationExhausts");
Check("the other way round: «maimed» above «injured»", Problems(Any(HediffAnyKind.LastingInjury), Any(HediffAnyKind.Injury), HasNot(burn)), "1:- | 2:- | 3:ASM.ValidationExhausts");
Check("«has it» above «injured» and «has it not» below: the last one closes the list, «injured» does not", Problems(Has(cut), Any(HediffAnyKind.Injury), HasNot(cut)), "1:- | 2:- | 3:ASM.ValidationExhausts");
Check("«has it not» above «not injured»: an animal with a scar of the hediff is not taken by the first", Problems(HasNot(cut), Any(HediffAnyKind.Injury, false)), "1:- | 2:-");
Check("«has it not» and «maimed» above «not injured»: without injuries, or with a scar — taken by one of them", Problems(HasNot(cut), Any(HediffAnyKind.LastingInjury), Any(HediffAnyKind.Injury, false)), $"1:- | 2:- | 3:ASM.ValidationRedundant[{Ref(HasNot(cut), 1)}, {Ref(Any(HediffAnyKind.LastingInjury), 2)}]");
Check("«maimed» alone above «not injured»: an animal without injuries at all is left to the lower rule", Problems(Any(HediffAnyKind.LastingInjury), Any(HediffAnyKind.Injury, false)), "1:- | 2:-");
Check("«has it not» and «injured» above «not maimed»", Problems(HasNot(cut), Any(HediffAnyKind.Injury), Any(HediffAnyKind.LastingInjury, false)), $"1:- | 2:- | 3:ASM.ValidationRedundant[{Ref(HasNot(cut), 1)}, {Ref(Any(HediffAnyKind.Injury), 2)}]");
// A duplicate carries the duplicate message alone: the closure does not mark it redundant as well (the spec's «Дубликат»).
Check("the same injury twice: a duplicate — the duplicate message alone, no redundant one", Problems(Has(cut), Has(cut)), $"1:ASM.ValidationDuplicate[{Ref(Has(cut), 2)}] | 2:ASM.ValidationDuplicate[{Ref(Has(cut), 1)}]");
Check("«injured» twice: a duplicate — the duplicate message alone, no redundant one", Problems(Any(HediffAnyKind.Injury), Any(HediffAnyKind.Injury)), $"1:ASM.ValidationDuplicate[{Ref(Any(HediffAnyKind.Injury), 2)}] | 2:ASM.ValidationDuplicate[{Ref(Any(HediffAnyKind.Injury), 1)}]");
Check("«maimed» twice: the same", Problems(Any(HediffAnyKind.LastingInjury), Any(HediffAnyKind.LastingInjury)), $"1:ASM.ValidationDuplicate[{Ref(Any(HediffAnyKind.LastingInjury), 2)}] | 2:ASM.ValidationDuplicate[{Ref(Any(HediffAnyKind.LastingInjury), 1)}]");
Check("«not injured» and «injured»: every animal is one or the other — the list is closed", Problems(Any(HediffAnyKind.Injury, false), Any(HediffAnyKind.Injury)), "1:- | 2:ASM.ValidationExhausts");
Check("«has it not», «not injured» and «injured»: the last one closes the list", Problems(HasNot(cut), Any(HediffAnyKind.Injury, false), Any(HediffAnyKind.Injury)), "1:- | 2:- | 3:ASM.ValidationExhausts");
Check("«has it not», «not injured», «injured» and «maimed»: the third closes the list, the fourth has no animal left", Problems(HasNot(cut), Any(HediffAnyKind.Injury, false), Any(HediffAnyKind.Injury), Any(HediffAnyKind.LastingInjury)), $"1:- | 2:- | 3:ASM.ValidationExhausts | 4:ASM.ValidationRedundant[{Ref(Any(HediffAnyKind.Injury, false), 2)}, {Ref(Any(HediffAnyKind.Injury), 3)}]");
// A body part that is gone is lasting for good, unlike a cut or a burn, that may be a wound or a scar: «maimed» above
// takes every animal with it, «injured» takes none of them.
Check("«maimed» above «has it» by a body part that is gone: every animal with it is taken, the rule is redundant", Problems(Any(HediffAnyKind.LastingInjury), Has(missing)), $"1:- | 2:ASM.ValidationRedundant[{Ref(Any(HediffAnyKind.LastingInjury), 1)}]");
Check("«injured» above «has it» by a body part that is gone: no animal with it is taken, the rule stays", Problems(Any(HediffAnyKind.Injury), Has(missing)), "1:- | 2:-");
Check("«has it» by a body part that is gone above «maimed»: an animal with a scar is left to the lower rule", Problems(Has(missing), Any(HediffAnyKind.LastingInjury)), "1:- | 2:-");
Check("«has it» by a body part that is gone above «injured»: an animal with a wound is left to the lower rule", Problems(Has(missing), Any(HediffAnyKind.Injury)), "1:- | 2:-");
Check("«not maimed» above «has it» by a body part that is gone: an animal with it is not taken by the first", Problems(Any(HediffAnyKind.LastingInjury, false), Has(missing)), "1:- | 2:-");
Check("«not injured» above «has it» by a body part that is gone: the rule stays as well", Problems(Any(HediffAnyKind.Injury, false), Has(missing)), "1:- | 2:-");
Check("«has it not» by a body part that is gone above «not maimed»: an animal without a lasting injury has no part gone — the lower rule is redundant", Problems(HasNot(missing), Any(HediffAnyKind.LastingInjury, false)), $"1:- | 2:ASM.ValidationRedundant[{Ref(HasNot(missing), 1)}]");
Check("«has it not» by a body part that is gone above «not injured»: an animal with a scar is left to the lower rule", Problems(HasNot(missing), Any(HediffAnyKind.Injury, false)), "1:- | 2:-");
Check("«injured» and «maimed» above «has it» by a body part that is gone: «maimed» alone is the claimer needed", Problems(Any(HediffAnyKind.Injury), Any(HediffAnyKind.LastingInjury), Has(missing)), $"1:- | 2:- | 3:ASM.ValidationRedundant[{Ref(Any(HediffAnyKind.LastingInjury), 2)}]");
Check("«maimed» and «injured» above it: the first alone", Problems(Any(HediffAnyKind.LastingInjury), Any(HediffAnyKind.Injury), Has(missing)), $"1:- | 2:- | 3:ASM.ValidationRedundant[{Ref(Any(HediffAnyKind.LastingInjury), 1)}]");
Check("«not injured» and «not maimed» above «has it» by a body part that is gone: an animal with it and a wound is taken by neither — the rule stays", Problems(Any(HediffAnyKind.Injury, false), Any(HediffAnyKind.LastingInjury, false), Has(missing)), "1:- | 2:- | 3:-");
Check("«not maimed», «has it» by a body part that is gone, «maimed»: the last one closes the list", Problems(Any(HediffAnyKind.LastingInjury, false), Has(missing), Any(HediffAnyKind.LastingInjury)), "1:- | 2:- | 3:ASM.ValidationExhausts");
Check("«not injured», «not maimed», «injured» and «maimed»: the third closes the list, the fourth has no animal left", Problems(Any(HediffAnyKind.Injury, false), Any(HediffAnyKind.LastingInjury, false), Any(HediffAnyKind.Injury), Any(HediffAnyKind.LastingInjury)), $"1:- | 2:- | 3:ASM.ValidationExhausts | 4:ASM.ValidationRedundant[{Ref(Any(HediffAnyKind.Injury, false), 1)}, {Ref(Any(HediffAnyKind.Injury), 3)}]");
Check("an injury and an implant are of different groups", Problems(Has(cut), Has(pegLeg)), "1:- | 2:-");
Check("two injuries do not cover each other", Problems(Has(cut), Has(burn)), "1:- | 2:-");
Check("every injury of the table above «injured»: the validation does not know there are no others, and finds nothing",
    Problems(Has(burn), Has(cut), Has(executionCut), Has(missing), Has(psychic), Has(psychicSkin), Has(psychicSolid), Any(HediffAnyKind.Injury)),
    "1:- | 2:- | 3:- | 4:- | 5:- | 6:- | 7:- | 8:-");
Check("«has it» and «has it not» above «injured»: they leave nothing", Problems(Has(burn), HasNot(burn), Any(HediffAnyKind.Injury)), $"1:- | 2:ASM.ValidationExhausts | 3:ASM.ValidationRedundant[{Ref(Has(burn), 1)}, {Ref(HasNot(burn), 2)}]");
Check("«has it» and «has it not» above «not injured»: they leave nothing either", Problems(Has(burn), HasNot(burn), Any(HediffAnyKind.Injury, false)), $"1:- | 2:ASM.ValidationExhausts | 3:ASM.ValidationRedundant[{Ref(Has(burn), 1)}, {Ref(HasNot(burn), 2)}]");
Check("an implant above «with an implant»: an animal with another implant is left to the lower rule", Problems(Has(pegLeg), Any(HediffAnyKind.Implant)), "1:- | 2:-");
Check("«has it not» above «without implants»: every animal without implants lacks this one too", Problems(HasNot(pegLeg), Any(HediffAnyKind.Implant, false)), $"1:- | 2:ASM.ValidationRedundant[{Ref(HasNot(pegLeg), 1)}]");
Check("a lone «with an implant»: nothing is found", Problems(Any(HediffAnyKind.Implant)), "1:-");
Check("a lone «not injured»: nothing is found", Problems(Any(HediffAnyKind.Injury, false)), "1:-");
Check("«with an implant» above an implant", Problems(Any(HediffAnyKind.Implant), Has(pegLeg)), $"1:- | 2:ASM.ValidationRedundant[{Ref(Any(HediffAnyKind.Implant), 1)}]");
Check("an injury above «with an implant»: nothing to find", Problems(Has(cut), Any(HediffAnyKind.Implant)), "1:- | 2:-");
Check("an implant above «injured»: nothing to find", Problems(Has(pegLeg), Any(HediffAnyKind.Injury)), "1:- | 2:-");
Check("effects have no rule by any of them: two effects are both kept", Problems(Has(drunk), Has(sterilized)), "1:- | 2:-");
Check("the same effect twice", Problems(Has(drunk), Has(drunk)), $"1:ASM.ValidationDuplicate[{Ref(Has(drunk), 2)}] | 2:ASM.ValidationDuplicate[{Ref(Has(drunk), 1)}]");
Check("diseases: «sick» above «sick with it»: the lower rule is redundant", Problems(new DiseaseAnyPriorityRule(), new DiseasePriorityRule { disease = flu }), $"1:- | 2:ASM.ValidationRedundant[{Ref(new DiseaseAnyPriorityRule(), 1)}]");
Check("diseases: «has it» above «sick»: an animal with another disease is left to «sick»", Problems(new DiseasePriorityRule { disease = flu }, new DiseaseAnyPriorityRule()), "1:- | 2:-");
Check("diseases: «healthy» above «not sick with it»: an animal with another disease is left to the lower rule", Problems(new DiseaseAnyPriorityRule { has = false }, new DiseasePriorityRule { has = false, disease = flu }), "1:- | 2:-");
Check("diseases: «not sick with it» above «healthy»: an animal without diseases is not sick with it either", Problems(new DiseasePriorityRule { has = false, disease = flu }, new DiseaseAnyPriorityRule { has = false }), $"1:- | 2:ASM.ValidationRedundant[{Ref(new DiseasePriorityRule { has = false, disease = flu }, 1)}]");
Check("diseases: «healthy» under two «not sick with it»: redundant, one claimer is enough", Problems(new DiseasePriorityRule { has = false, disease = flu }, new DiseasePriorityRule { has = false, disease = plague }, new DiseaseAnyPriorityRule { has = false }), $"1:- | 2:- | 3:ASM.ValidationRedundant[{Ref(new DiseasePriorityRule { has = false, disease = flu }, 1)}]");
Check("diseases: three claimers, two needed", Problems(new DiseasePriorityRule { disease = flu }, new DiseasePriorityRule { disease = plague }, new DiseasePriorityRule { has = false, disease = flu }, new DiseasePriorityRule { disease = malaria }),
    $"1:- | 2:- | 3:ASM.ValidationExhausts | 4:ASM.ValidationRedundant[{Ref(new DiseasePriorityRule { disease = flu }, 1)}, {Ref(new DiseasePriorityRule { has = false, disease = flu }, 3)}]");
Check("diseases are not injuries: a disease above «injured»", Problems(new DiseasePriorityRule { disease = flu }, Any(HediffAnyKind.Injury)), "1:- | 2:-");
Check("«injured» above an implant: the implant is of another group", Problems(Any(HediffAnyKind.Injury), Has(pegLeg)), "1:- | 2:-");
Check("«with an implant» above an injury: the injury is of another group", Problems(Any(HediffAnyKind.Implant), Has(cut)), "1:- | 2:-");
Check("the groups do not see one another: an injury does not close an implant rule", Problems(HasNot(cut), Any(HediffAnyKind.Implant, false)), "1:- | 2:-");
Check("and an implant does not close an injury one", Problems(Has(pegLeg), Any(HediffAnyKind.Injury)), "1:- | 2:-");

Console.WriteLine("the categories by the definition — the spec rule «Хедиффы одного вида»");
var anyMaimed = Any(HediffAnyKind.LastingInjury);
var anyNotMaimed = Any(HediffAnyKind.LastingInjury, false);
var anyNoPart = Any(HediffAnyKind.MissingPart);
var anyAllParts = Any(HediffAnyKind.MissingPart, false);
var anyInfected = Any(HediffAnyKind.Infection);
var anyNotInfected = Any(HediffAnyKind.Infection, false);
var anyAddicted = Any(HediffAnyKind.Addiction);
var anyNotAddicted = Any(HediffAnyKind.Addiction, false);
Check("«maimed» above «missing body part»: every animal without a part is maimed — the lower rule is redundant", Problems(anyMaimed, anyNoPart), $"1:- | 2:ASM.ValidationRedundant[{Ref(anyMaimed, 1)}]");
Check("«missing body part» above «maimed»: an animal with a scar alone is left to the lower rule", Problems(anyNoPart, anyMaimed), "1:- | 2:-");
Check("«missing body part» above «has it» by a body part that is gone: every animal with it is taken, the rule is redundant", Problems(anyNoPart, Has(missing)), $"1:- | 2:ASM.ValidationRedundant[{Ref(anyNoPart, 1)}]");
Check("«has it» by a body part that is gone above «missing body part»: an animal without another part is left to the lower rule", Problems(Has(missing), anyNoPart), "1:- | 2:-");
Check("«all parts intact» above «not maimed»: every animal left after the first has a part gone and is maimed — the lower rule is redundant", Problems(anyAllParts, anyNotMaimed), $"1:- | 2:ASM.ValidationRedundant[{Ref(anyAllParts, 1)}]");
Check("«not maimed» above «all parts intact»: an animal with a scar alone is left to the lower rule", Problems(anyNotMaimed, anyAllParts), "1:- | 2:-");
Check("«not maimed» above «missing body part»: an animal without a part is not taken by the first — the rule stays", Problems(anyNotMaimed, anyNoPart), "1:- | 2:-");
Check("«all parts intact» above «not injured»: an animal without a part and without a wound is left to the lower rule", Problems(anyAllParts, Any(HediffAnyKind.Injury, false)), "1:- | 2:-");
Check("«all parts intact», «not injured», «not maimed»: every animal left after the first has a part gone and is maimed — the third is redundant", Problems(anyAllParts, Any(HediffAnyKind.Injury, false), anyNotMaimed), $"1:- | 2:- | 3:ASM.ValidationRedundant[{Ref(anyAllParts, 1)}]");
Check("«all parts intact», «missing body part»: the second takes every animal left — the list is closed", Problems(anyAllParts, anyNoPart), $"1:- | 2:ASM.ValidationExhausts");
Check("«not maimed», «missing body part», «maimed»: the third closes the list", Problems(anyNotMaimed, anyNoPart, anyMaimed), $"1:- | 2:- | 3:ASM.ValidationExhausts");
Check("«infected» above «has it» by one infection: every animal with it is taken, the rule is redundant", Problems(anyInfected, Has(modInfection)), $"1:- | 2:ASM.ValidationRedundant[{Ref(anyInfected, 1)}]");
Check("«infected» above «has it» by an infection added as a disease: the rule joins the axis whatever item added it", Problems(anyInfected, new DiseasePriorityRule { disease = malariaInfection }), $"1:- | 2:ASM.ValidationRedundant[{Ref(anyInfected, 1)}]");
Check("«has it» by one infection above «infected»: an animal with another infection is left to the lower rule", Problems(Has(modInfection), anyInfected), "1:- | 2:-");
Check("«has it not» by one infection above «not infected»: every animal without infections lacks this one too — the lower rule is redundant", Problems(HasNot(modInfection), anyNotInfected), $"1:- | 2:ASM.ValidationRedundant[{Ref(HasNot(modInfection), 1)}]");
Check("«not infected» above «has it not» by one infection: an animal with another infection is left to the lower rule", Problems(anyNotInfected, HasNot(modInfection)), "1:- | 2:-");
Check("«infected» and «not infected» are one axis: the second closes the list", Problems(anyInfected, anyNotInfected), $"1:- | 2:ASM.ValidationExhausts");
Check("«sick» above «infected»: another axis — nothing to find", Problems(new DiseaseAnyPriorityRule(), anyInfected), "1:- | 2:-");
Check("«infected» above «sick»: the same the other way round", Problems(anyInfected, new DiseaseAnyPriorityRule()), "1:- | 2:-");
Check("«infected» above an injury and «with addiction» above an implant: the axes do not see one another", Problems(anyInfected, Has(cut)) + " / " + Problems(anyAddicted, Any(HediffAnyKind.Implant)), "1:- | 2:- / 1:- | 2:-");
Check("«with addiction» above «has it» by one addiction: every animal with it is taken, the rule is redundant", Problems(anyAddicted, Has(alcohol)), $"1:- | 2:ASM.ValidationRedundant[{Ref(anyAddicted, 1)}]");
Check("«with addiction» above «has it» by a dependency added as a disease rule: the rule joins the axis whatever item added it — the lower one is redundant", Problems(anyAddicted, new DiseasePriorityRule { disease = alcohol }), $"1:- | 2:ASM.ValidationRedundant[{Ref(anyAddicted, 1)}]");
Check("«has it» by one addiction above «with addiction»: an animal with another addiction is left to the lower rule", Problems(Has(alcohol), anyAddicted), "1:- | 2:-");
Check("«has it not» by one addiction above «without addictions»: every animal without addictions lacks this one too — the lower rule is redundant", Problems(HasNot(alcohol), anyNotAddicted), $"1:- | 2:ASM.ValidationRedundant[{Ref(HasNot(alcohol), 1)}]");
Check("«has it» by an addiction above «maimed»: an addiction is no injury — nothing to find", Problems(Has(alcohol), anyMaimed), "1:- | 2:-");
Check("a lone «sick»: nothing is found", Problems(new DiseaseAnyPriorityRule()), "1:-");
CheckNoErrors("without an error in the log");

Console.WriteLine("rule names in messages");
// A message that speaks of another rule — the twin of a duplicate, the rules that closed the states — names it by the
// caption of its row and its number (the spec's «Имена правил в сообщениях»): the caption alone does not tell
// duplicates apart, the number alone says nothing of the rule. «Exhausts» names no rule. The groups each keep their
// own books, so each is asked: pregnancy, bond, training and traits here, the hediff kinds above.
Check("the name: the caption of the rule's row and its number in the list", Ref(Any(HediffAnyKind.Injury), 1), "ASM.ValidationRuleRef[ASM.CondInjuryAnyHas, 1]");
Check("the number is the rule's own: the third rule is named with three", Ref(HasNot(cut), 3), "ASM.ValidationRuleRef[ASM.CondMissing[Cut (Cut)], 3]");
Check("pregnancy: the same rule twice — each names the other, and no redundant message: the captions are alike, the numbers differ",
    Problems(new PregnancyPriorityRule(), new PregnancyPriorityRule()),
    $"1:ASM.ValidationDuplicate[{Ref(new PregnancyPriorityRule(), 2)}] | 2:ASM.ValidationDuplicate[{Ref(new PregnancyPriorityRule(), 1)}]");
Check("pregnancy: «pregnant» and «not pregnant» — the last closes the list and names no rule", Problems(new PregnancyPriorityRule(), new PregnancyPriorityRule { has = false }), "1:- | 2:ASM.ValidationExhausts");
Check("bond: the same rule twice — each names the other, and no redundant message",
    Problems(new BondPriorityRule(), new BondPriorityRule()),
    $"1:ASM.ValidationDuplicate[{Ref(new BondPriorityRule(), 2)}] | 2:ASM.ValidationDuplicate[{Ref(new BondPriorityRule(), 1)}]");
Check("bond: «not bonded» and «bonded» — the last closes the list", Problems(new BondPriorityRule { has = false }, new BondPriorityRule()), "1:- | 2:ASM.ValidationExhausts");
Check("training: «trained, partially or fully» above «trained partially» — the lower is redundant, the upper is named",
    Problems(new TrainingGeneralPriorityRule(), new TrainingGeneralPriorityRule { type = TrainingGeneralType.Partial }),
    $"1:- | 2:ASM.ValidationRedundant[{Ref(new TrainingGeneralPriorityRule(), 1)}]");
Check("traits: «has any trait» above «has a positive one» — the lower is redundant, the upper is named",
    Problems(new TraitGeneralPriorityRule(), new TraitGeneralPriorityRule { type = TraitType.Positive }),
    $"1:- | 2:ASM.ValidationRedundant[{Ref(new TraitGeneralPriorityRule(), 1)}]");
Check("traits: the same rule twice — each names the other, and no redundant message",
    Problems(new TraitGeneralPriorityRule { type = TraitType.Negative }, new TraitGeneralPriorityRule { type = TraitType.Negative }),
    $"1:ASM.ValidationDuplicate[{Ref(new TraitGeneralPriorityRule { type = TraitType.Negative }, 2)}] | 2:ASM.ValidationDuplicate[{Ref(new TraitGeneralPriorityRule { type = TraitType.Negative }, 1)}]");
CheckNoErrors("without an error in the log");
Console.WriteLine("the V2 file form");
string Tidy(string xml) => Regex.Replace(xml.Replace(" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"", "").Replace(" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\"", "").Replace("<?xml version=\"1.0\" encoding=\"utf-16\"?>", ""), @"\r?\n\s*", "");
var converter = new V2PriorityListPresetConverter();
list.Clear(false, true);
list.Add(true, true, HasNot(cut));
list.Add(true, true, Any(HediffAnyKind.Implant));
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
list.Clear(true, true);
list.Add(true, true, Any(HediffAnyKind.LastingInjury));
Check("a rule by the lasting injuries names its kind in the file", Tidy(converter.ToFile(new PriorityListPreset { Rules = list.ToPreset((true, true)) }, PresetScope.PriorityList).Content),
    "<PriorityList><Rules><Rule xsi:type=\"HediffAny\"><Has>true</Has><Kind>LastingInjury</Kind></Rule></Rules></PriorityList>");
var read = converter.ToModel(file)!;
Check("there and back", string.Join(", ", read.Rules.Select(ShowDto)), "Hediff(False, Cut), HediffAny(True, Implant)");

PresetFile OfContent(string content) => new() { Version = PresetFormat.CurrentVersion, Scope = PresetScope.PriorityList, Type = V2PriorityListPreset.FileTypeName, Content = content };
var written = converter.ToModel(OfContent("<PriorityList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Rules><Rule xsi:type=\"Hediff\"><Has>false</Has><Hediff>Cut</Hediff></Rule><Rule xsi:type=\"HediffAny\"><Kind>Implant</Kind></Rule></Rules></PriorityList>"))!;
Check("a hand-written file: the entries as written — no «has» is «has not»", string.Join(", ", written.Rules.Select(ShowDto)), "Hediff(False, Cut), HediffAny(False, Implant)");
var fromFile = new KindPrioritySettings();
fromFile.FromPreset(written.Rules, (true, true));
Check("and the rules they make", string.Join(", ", fromFile.Get(true, true).Select(Show)), "hediff:no:Cut, any:no:Implant");
fromFile.FromPreset([new HediffRulePreset { Hediff = "Gone" }, new HediffRulePreset { Hediff = "Cut", Has = false }], (true, true));
Check("an entry whose def this game lacks makes no rule: the entry is skipped", string.Join(", ", fromFile.Get(true, true).Select(Show)), "hediff:no:Cut");
fromFile.FromPreset([new HediffRulePreset { Hediff = "Flu" }, new HediffRulePreset { Hediff = "Cut", Has = false }], (true, true));
Check("a disease named in the hediff file type makes no rule by a hediff: the entry is skipped", string.Join(", ", fromFile.Get(true, true).Select(Show)), "hediff:no:Cut");
Check("with one error in the log", Log.Errors.Count, 1);
Console.WriteLine("  " + Log.Errors[0]);
Log.Errors.Clear();
Check("«any» by a kind that has no such rule reads as the injury one", string.Join(", ", new[] { "Disease", "Effect", "Forgotten", "" }.Select(kind => Show(new HediffAnyRulePreset { Kind = kind }.ToSetting()))), "any:no:Injury, any:no:Injury, any:no:Injury, any:no:Injury");
Check("and one without the kind at all", Show(new V2HediffAnyRuleConverter().ToModel(new V2HediffAnyRulePreset()).ToSetting()), "any:no:Injury");
Check("a kind number that is no kind reads as the injury one too", Show(new HediffAnyRulePreset { Kind = "99" }.ToSetting()), "any:no:Injury");
Check("«maimed» in the file and back", Show(new V2HediffAnyRuleConverter().ToModel(new V2HediffAnyRulePreset { Has = true, Kind = "LastingInjury" }).ToSetting()), "any:has:LastingInjury");
CheckNoErrors("without an error in the log");

var specialConverter = new V2SpecialListPresetConverter();
var forceCull = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
forceCull.Add([new ConditionCullRule { condition = HasNotCond(cut) }]);
var specialFile = specialConverter.ToFile(forceCull.ToPreset(), PresetScope.SpecialList);
Console.WriteLine("  " + Tidy(specialFile.Content));
Check("a special rule by a hediff condition: the condition's own file type", Tidy(specialFile.Content),
    "<SpecialList><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\" AgeScope=\"Both\" GenderScope=\"Any\"><Condition xsi:type=\"HediffCondition\"><Has>false</Has><Hediff>Cut</Hediff></Condition></Rule></Rules></SpecialList>");
forceCull.Clear();
forceCull.FromPreset(specialConverter.ToModel(specialFile)!);
Check("there and back", string.Join(", ", forceCull.rules.Select(ShowSpecial)), "cull[hediff:no:Cut Both/Any]");

var protection = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
protection.Add([new ConditionProtectRule { condition = AnyCond(HediffAnyConditionKind.Implant), keepCount = 2 }]);
var protectFile = specialConverter.ToFile(protection.ToPreset(), PresetScope.SpecialList);
Console.WriteLine("  " + Tidy(protectFile.Content));
Check("a protection rule by «with an implant»", Tidy(protectFile.Content),
    "<SpecialList><List>Protect</List><Rules><Rule xsi:type=\"ConditionProtect\" KeepCount=\"2\" AgeScope=\"Both\" GenderScope=\"Any\"><Condition xsi:type=\"HediffAnyCondition\"><Has>true</Has><Kind>Implant</Kind></Condition></Rule></Rules></SpecialList>");
protection.Clear();
protection.FromPreset(specialConverter.ToModel(protectFile)!);
Check("there and back", string.Join(", ", protection.rules.Select(ShowSpecial)), "protect[any:has:Implant keep=2 Both/Any]");

PresetFile OfSpecialContent(string content) => new() { Version = PresetFormat.CurrentVersion, Scope = PresetScope.SpecialList, Type = V2SpecialListPreset.FileTypeName, Content = content };
forceCull.Clear();
forceCull.FromPreset(specialConverter.ToModel(OfSpecialContent("<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\"><Condition xsi:type=\"HediffAnyCondition\"><Kind>Forgotten</Kind></Condition></Rule></Rules></SpecialList>"))!);
Check("a hand-written file: «any» by a kind that has no such condition reads as the injury one, and no «has» is «has none»", string.Join(", ", forceCull.rules.Select(ShowSpecial)), "cull[any:no:Injury Both/Any]");

Check("«any» by a kind that has no such condition reads as the injury one", string.Join(", ", new[] { "Effect", "Forgotten", "" }.Select(groupName => ShowSpecial(new ConditionCullRule { condition = new HediffAnyConditionPreset { Kind = groupName }.ToCondition() }))), "cull[any:no:Injury Both/Any], cull[any:no:Injury Both/Any], cull[any:no:Injury Both/Any]");
Check("and one without the kind at all", ShowSpecial(new ConditionCullRule { condition = new V2HediffAnyConditionConverter().ToModel(new V2HediffAnyConditionPreset()).ToCondition() }), "cull[any:no:Injury Both/Any]");
CheckNoErrors("without an error in the log");

// A disease named in the hediff condition's file type: the rule with that condition does not come from the file, the
// rule next to it does, and the log has one line about it.
var sickConditionSet = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
sickConditionSet.FromPreset(specialConverter.ToModel(OfSpecialContent("<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>Protect</List><Rules><Rule xsi:type=\"ConditionProtect\"><Condition xsi:type=\"HediffCondition\"><Has>true</Has><Hediff>Flu</Hediff></Condition></Rule><Rule xsi:type=\"ConditionProtect\"><Condition xsi:type=\"HediffCondition\"><Has>false</Has><Hediff>Cut</Hediff></Condition></Rule></Rules></SpecialList>"))!);
Check("a disease named in the hediff condition's file type makes no rule: the rule with it does not come, the one next to it does", string.Join(", ", sickConditionSet.rules.Select(ShowSpecial)), "protect[hediff:no:Cut keep=1 Both/Any]");
Check("with one error in the log", Log.Errors.Count, 1);
Console.WriteLine("  " + Log.Errors[0]);
Log.Errors.Clear();
// A disease named in its own file type is read as any rule is.
var diseaseFile = new KindPrioritySettings();
diseaseFile.FromPreset(converter.ToModel(OfContent("<PriorityList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Rules><Rule xsi:type=\"Disease\"><Has>true</Has><Disease>Flu</Disease></Rule></Rules></PriorityList>"))!.Rules, (true, true));
Check("a disease named in its own file type is read as any rule is", string.Join(", ", diseaseFile.Get(true, true).Select(Show)), "disease:has:Flu");

Console.WriteLine("the special lists' add menu: the hediff conditions");
// The conditions' options stand where the priority lists' hediff options do — after the diseases, before the training.
// The protection list's menu alone holds the entry without a condition (IProtectOnlyConditionSource): the core's
// last entry, before the trait ones — the integration's registration runs after the core's, as in the game's menu
// order it is not fixed by the mod.
string HediffConditions = string.Join(", ", ASMKeys.CondAddInjury, AnyInjuryName, AnyLastingInjuryName,
    ASMKeys.CondAddImplant, AnyImplantName, ASMKeys.CondAddEffect);

// From PR #60 on, the menu ends with the composite entry: the build has the composite condition then. What the entry
// does is checked by composite-conditions-check.
var compositeEntry = typeof(ASMKeys).Assembly.GetType("ASM.CompositeCondition") == null ? "" : ", ASM.CompositeAdd";
var source = new ConditionSpecialRulesSource();
Check("the condition source is always available", source.Available, true);

foreach (var specialList in Enum.GetValues<SpecialListKind>())
{
    var name = specialList == SpecialListKind.Protect ? "protection" : "force-cull";
    var options = new List<FloatMenuOption>();
    var added = new List<IEnumerable<ISpecialRule>>();
    Find.WindowStack.Windows.Clear();
    source.AddRuleOptions(options, specialList, animalDef, added.Add);
    Check($"the {name} list's menu holds every condition source's options, the condition without a trait first on protection, the hediff ones after the diseases", Labels(options),
        (specialList == SpecialListKind.Protect ? ASMKeys.CondGeneralUnconditional + ", " : "") + OthersBefore + ASMKeys.CondAddDisease + ", " + AnyDiseaseName + ", " + HediffConditions + ", " + ASMKeys.CondAddTraining + ", " + ASMKeys.CondTrainingLevel
        + ", " + ASMKeys.CondAddTrait + ", " + AnyTraitName + compositeEntry);

    Click(options, AnyInjuryName);
    Check($"«injured» brings one {name} rule by the condition", string.Join(", ", added.SelectMany(rules => rules).Select(ShowSpecial)),
        specialList == SpecialListKind.Protect ? "protect[any:has:Injury keep=1 Both/Any]" : "cull[any:has:Injury Both/Any]");
    added.Clear();

    Click(options, AnyLastingInjuryName);
    Check($"«maimed» brings one {name} rule by the condition", string.Join(", ", added.SelectMany(rules => rules).Select(ShowSpecial)),
        specialList == SpecialListKind.Protect ? "protect[any:has:LastingInjury keep=1 Both/Any]" : "cull[any:has:LastingInjury Both/Any]");
    added.Clear();
    Click(options, ASMKeys.CondAddImplant);
    Click(Menu(), "ASM.CondHasSub[Peg leg]");
    Check($"an implant of the submenu brings one {name} rule by the condition", string.Join(", ", added.SelectMany(rules => rules).Select(ShowSpecial)),
        specialList == SpecialListKind.Protect ? "protect[hediff:has:PegLeg keep=1 Both/Any]" : "cull[hediff:has:PegLeg Both/Any]");
    Check("one rule per choice", added.SelectMany(rules => rules).Count(), 1);
    added.Clear();

    Click(options, ASMKeys.CondAddEffect);
    Click(Menu(), "ASM.CondHasSub[Alcohol]");
    Check($"an effect of the submenu brings one {name} rule by the condition", string.Join(", ", added.SelectMany(rules => rules).Select(ShowSpecial)),
        specialList == SpecialListKind.Protect ? "protect[hediff:has:Tipsy keep=1 Both/Any]" : "cull[hediff:has:Tipsy Both/Any]");
}

Console.WriteLine("the names of the general conditions' options — the spec rule «Названия пунктов общих условий» (ASM-0027)");
// The same for a general condition of the special lists: the common name is the rule's, the two menus read alike.
var namedAdded = new List<IEnumerable<ISpecialRule>>();
var namedOptions = new List<FloatMenuOption>();
source.AddRuleOptions(namedOptions, SpecialListKind.ForceCull, animalDef, namedAdded.Add);

string GetConditionNamesByVariants(string label)
{
    namedAdded.Clear();
    namedOptions.Single(option => option.Label == label).action();
    var condition = namedAdded.SelectMany(rules => rules).Cast<ConditionSpecialRule>().Single().condition!;
    var asAdded = condition.Label;
    condition.ChangeVariant();

    return $"{asAdded} / {condition.Label}";
}

foreach (var (rule, hasKey, missingKey, nameKey) in general)
{
    var option = namedOptions.FirstOrDefault(candidate => candidate.Label == nameKey);
    var byVariants = namedOptions.Where(candidate => candidate.Label.ToString().Contains(hasKey) || candidate.Label.ToString().Contains(missingKey))
        .Select(candidate => candidate.Label.ToString()).ToArray();

    Check($"«{rule}»: the option is named by the common name of what the condition checks — neither a variant nor both; it adds the «has» variant, one click on the row's label makes it «has not»",
        option is null
            ? $"no option named «{nameKey}»; named by the condition's variants: {(byVariants.Length == 0 ? "none" : string.Join("; ", byVariants))}"
            : $"{option.Label} | fault: {NameFault(option.Label, hasKey, missingKey)} | {GetConditionNamesByVariants(nameKey)}",
        $"{nameKey} | fault: none | {hasKey} / {missingKey}");
}

Check("«training level»: the option is named by its common name, not by the one level it adds — the condition it adds is «untrained»",
    $"{namedOptions.Single(option => option.Label == ASMKeys.CondTrainingLevel).Label} | the condition added: {GetConditionNamesByVariants(ASMKeys.CondTrainingLevel).Split(" / ")[0]}",
    $"{ASMKeys.CondTrainingLevel} | the condition added: {ASMKeys.CondTrainingNone}");
Check("the options of the concrete conditions keep their names", string.Join(", ", namedOptions.Where(option => option.Label.ToString().StartsWith("ASM.CondAdd")).Select(option => option.Label)),
    "ASM.CondAddDisease, ASM.CondAddInjury, ASM.CondAddImplant, ASM.CondAddEffect, ASM.CondAddTraining, ASM.CondAddTrait");
Check("the conditions' options are named as the rules' are", Labels(namedOptions), Labels(menu) + compositeEntry);

var specialOptions = new List<FloatMenuOption>();
source.AddRuleOptions(specialOptions, SpecialListKind.ForceCull, animalDef, _ => { });

Find.WindowStack.Windows.Clear();
Click(specialOptions, ASMKeys.CondAddInjury);
Check("the injury submenu: same-labelled ones told apart by their defName", Labels(Menu()),
    "ASM.CondHasSub[Burn], ASM.CondHasSub[Cut (Cut)], ASM.CondHasSub[Cut (ExecutionCut)], ASM.CondHasSub[Missing body part], ASM.CondHasSub[Psychic burn (PsychicInjury)], ASM.CondHasSub[Psychic burn (PsychicInjurySkin)], ASM.CondHasSub[Psychic burn (PsychicInjurySolid)]");

// The def claimed for the rules alone (IRuleDefsSource, above) is still offered to the conditions: the claims of the
// two are apart. The integration's traits are left out through the conditions' own claim.
Find.WindowStack.Windows.Clear();
Click(specialOptions, ASMKeys.CondAddEffect);
Check("the effect submenu: the integration's traits are left out, the def claimed for the rules alone is offered", Labels(Menu()), "ASM.CondHasSub[Alcohol], ASM.CondHasSub[Cut], ASM.CondHasSub[Sterilized]");
Check("the pregnancy is left out: its condition has an option of its own", Menu().Any(option => option.Label.Contains("Pregnant")), false);
ServiceRegistry.Add<IConditionDefsSource>(new ClaimingConditions(drunk));
Click(specialOptions, ASMKeys.CondAddEffect);
Check("a def an integration claims for its conditions leaves the submenu", Labels(Menu()), "ASM.CondHasSub[Cut], ASM.CondHasSub[Sterilized]");
CheckNoErrors("without an error in the log");

Console.WriteLine("the labels of the conditions");
Check("a label is the definition's, capitalized", LabelOfCondition(cutSuppression), "Cut");
Check("one of two hediffs of a group with one label gets its defName", LabelOfCondition(executionCut), "Cut (ExecutionCut)");
Check("the conditions read the kind by the marks the rules do: a disease with an injury class is a disease", YesNo(HediffConditionKinds.GetKind(Def("SickInjury", "sick injury", sick: true, hediffClass: typeof(Hediff_Injury))) == HediffConditionKind.Disease, HediffConditionKinds.GetKind(Def("SickPart", "sick part", sick: true, part: true)) == HediffConditionKind.Disease), "True/True");
Check("and a missing body part is an injury", HediffConditionKinds.GetKind(missing), HediffConditionKind.Injury);
Check("and the other one too", LabelOfCondition(cut), "Cut (Cut)");
Check("an effect with the same label stays as it is", LabelOfCondition(cutSuppression), "Cut");
Check("no hediff: the placeholder", LabelOfCondition(null), "?");
Check("the condition's label says «has»", HasCond(psychic).Label, "ASM.CondHas[Psychic burn (PsychicInjury)]");
Check("and «has not»", HasNotCond(psychic).Label, "ASM.CondMissing[Psychic burn (PsychicInjury)]");
Check("a condition without its def shows the placeholder", new HediffCondition().Label, "ASM.CondHas[?]");
Check("«injured»", AnyCond(HediffAnyConditionKind.Injury).Label, "ASM.CondInjuryAnyHas");
Check("«not injured»", AnyCond(HediffAnyConditionKind.Injury, false).Label, "ASM.CondInjuryAnyMissing");
Check("«with an implant»", AnyCond(HediffAnyConditionKind.Implant).Label, "ASM.CondImplantAnyHas");
Check("«without implants»", AnyCond(HediffAnyConditionKind.Implant, false).Label, "ASM.CondImplantAnyMissing");
Check("«maimed»", AnyCond(HediffAnyConditionKind.LastingInjury).Label, "ASM.CondInjuryLastingHas");
Check("«not maimed»", AnyCond(HediffAnyConditionKind.LastingInjury, false).Label, "ASM.CondInjuryLastingMissing");
Check("the condition «infected» shares the rule's key", AnyCond(HediffAnyConditionKind.Infection).Label, "ASM.CondInfectionHas");
Check("«not infected»", AnyCond(HediffAnyConditionKind.Infection, false).Label, "ASM.CondInfectionMissing");
Check("the condition «missing body part»", AnyCond(HediffAnyConditionKind.MissingPart).Label, "ASM.CondMissingPartHas");
Check("«all parts intact»", AnyCond(HediffAnyConditionKind.MissingPart, false).Label, "ASM.CondMissingPartMissing");
Check("the condition «with addiction»", AnyCond(HediffAnyConditionKind.Addiction).Label, "ASM.CondAddictionHas");
Check("«without addictions»", AnyCond(HediffAnyConditionKind.Addiction, false).Label, "ASM.CondAddictionMissing");
CheckNoErrors("without an error in the log");

Console.WriteLine("whom a condition matches");
var condByCut = HasCond(cut);
Check("«has it»: carries it, carries another, carries nothing, no pawn", YesNo(condByCut.Matches(Carrying(cut, flu)), condByCut.Matches(Carrying(flu)), condByCut.Matches(Carrying()), condByCut.Matches(null)), "True/False/False/False");
condByCut.ChangeVariant();
Check("the variant turned — «has it not»", YesNo(condByCut.Matches(Carrying(cut)), condByCut.Matches(Carrying(sterilized)), condByCut.Matches(Carrying()), condByCut.Matches(null)), "False/True/True/True");
Check("a condition without its def matches nothing", YesNo(new HediffCondition().Matches(Carrying(cut)), new HediffCondition { has = false }.Matches(Carrying())), "False/False");
var condInjured = AnyCond(HediffAnyConditionKind.Injury);
Check("«injured»: a cut, a scar, a missing part, an implant, an effect, nothing, no pawn",
    YesNo(condInjured.Matches(Carrying(cut)), condInjured.Matches(CarryingHediffs(Scar(cut))), condInjured.Matches(Carrying(missing)), condInjured.Matches(Carrying(pegLeg)), condInjured.Matches(Carrying(drunk)), condInjured.Matches(Carrying()), condInjured.Matches(null)),
    "True/False/False/False/False/False/False");
var condMaimed = AnyCond(HediffAnyConditionKind.LastingInjury);
Check("«maimed»: a cut, a scar, a missing part, an implant, an effect, nothing, no pawn",
    YesNo(condMaimed.Matches(Carrying(cut)), condMaimed.Matches(CarryingHediffs(Scar(cut))), condMaimed.Matches(Carrying(missing)), condMaimed.Matches(Carrying(pegLeg)), condMaimed.Matches(Carrying(drunk)), condMaimed.Matches(Carrying()), condMaimed.Matches(null)),
    "False/True/True/False/False/False/False");
Check("an animal with a wound and a scar is both", YesNo(condInjured.Matches(CarryingHediffs(Make(burn), Scar(cut))), condMaimed.Matches(CarryingHediffs(Make(burn), Scar(cut)))), "True/True");
Check("and the condition by one injury does not tell them apart", YesNo(HasCond(cut).Matches(CarryingHediffs(Scar(cut))), HasNotCond(cut).Matches(CarryingHediffs(Scar(cut)))), "True/False");
Check("an injury under an effect is found", condInjured.Matches(Carrying(drunk, burn)), true);
condInjured.ChangeVariant();
Check("«not injured»: a cut, a scar, an implant under an effect, nothing, no pawn",
    YesNo(condInjured.Matches(Carrying(cut)), condInjured.Matches(CarryingHediffs(Scar(cut))), condInjured.Matches(Carrying(pegLeg, drunk)), condInjured.Matches(Carrying()), condInjured.Matches(null)),
    "False/True/True/True/True");
var condImplanted = AnyCond(HediffAnyConditionKind.Implant);
var condInfected = AnyCond(HediffAnyConditionKind.Infection);
Check("the condition «infected»: a wound infection, an infection without a sick thought, a cut, an addiction, nothing, no pawn",
    YesNo(condInfected.Matches(Carrying(woundInfection)), condInfected.Matches(Carrying(modInfection)), condInfected.Matches(Carrying(cut)), condInfected.Matches(Carrying(alcohol)), condInfected.Matches(Carrying()), condInfected.Matches(null)),
    "True/True/False/False/False/False");
var condNoPart = AnyCond(HediffAnyConditionKind.MissingPart);
Check("the condition «missing body part»: a missing part, a scar, nothing, no pawn", YesNo(condNoPart.Matches(Carrying(missing)), condNoPart.Matches(CarryingHediffs(Scar(cut))), condNoPart.Matches(Carrying()), condNoPart.Matches(null)), "True/False/False/False");
var condAddicted = AnyCond(HediffAnyConditionKind.Addiction);
Check("the condition «with addiction»: alcohol, drunkenness, nothing, no pawn", YesNo(condAddicted.Matches(Carrying(alcohol)), condAddicted.Matches(Carrying(drunk)), condAddicted.Matches(Carrying()), condAddicted.Matches(null)), "True/False/False/False");
var condRound = AnyCond(HediffAnyConditionKind.Injury);
Check("a click on the condition's caption goes the same round: injured → not injured → maimed → not maimed → infected → not infected → missing body part → all parts intact → with addiction → without addictions → injured",
    string.Join(" → ", Enumerable.Range(0, 11).Select(_ => { var caption = condRound.Label; condRound.ChangeVariant(); return caption; })),
    "ASM.CondInjuryAnyHas → ASM.CondInjuryAnyMissing → ASM.CondInjuryLastingHas → ASM.CondInjuryLastingMissing → ASM.CondInfectionHas → ASM.CondInfectionMissing → ASM.CondMissingPartHas → ASM.CondMissingPartMissing → ASM.CondAddictionHas → ASM.CondAddictionMissing → ASM.CondInjuryAnyHas");
var condImplantRound = AnyCond(HediffAnyConditionKind.Implant);
Check("the implant condition is outside the round: its click turns «has» alone",
    string.Join(" → ", Enumerable.Range(0, 4).Select(_ => { var caption = condImplantRound.Label; condImplantRound.ChangeVariant(); return caption; })),
    "ASM.CondImplantAnyHas → ASM.CondImplantAnyMissing → ASM.CondImplantAnyHas → ASM.CondImplantAnyMissing");
Check("«with an implant»: an added part, an implant, an injury", YesNo(condImplanted.Matches(Carrying(pegLeg)), condImplanted.Matches(Carrying(joywire)), condImplanted.Matches(Carrying(missing))), "True/True/False");
Check("a pawn without its health is matched by the negative conditions only", YesNo(condInjured.Matches(noHealth), HasNotCond(cut).Matches(noHealth), HasCond(cut).Matches(noHealth)), "True/True/False");
var cloneSource = HasCond(cut);
var clone = (HediffCondition)cloneSource.Clone();
clone.ChangeVariant();
Check("a clone changes on its own", YesNo(cloneSource.has, clone.has), "True/False");
CheckNoErrors("without an error in the log");

Console.WriteLine("the rules by the conditions");
var cullByInjury = new ConditionCullRule { condition = AnyCond(HediffAnyConditionKind.Injury) };
Check("the special rule matches by its condition", YesNo(cullByInjury.Matches(Carrying(cut)), cullByInjury.Matches(Carrying(pegLeg))), "True/False");
Check("a rule without a condition matches nothing", new ConditionCullRule().Matches(Carrying(missing)), false);
var lostDef = new ConditionCullRule { condition = new HediffCondition() };
Check("a rule whose condition lost its def matches nothing and is marked to be dropped", YesNo(lostDef.Matches(Carrying()), lostDef.HasNullDef), "False/True");
var protectByHediff = new ConditionProtectRule { condition = HasNotCond(cut), keepCount = 2 };
var herd = new List<Pawn> { Carrying(cut), Carrying(), Carrying(burn), Carrying(sterilized) };
Check("the protection keeps the first N the condition matches", string.Join(", ", protectByHediff.SelectProtected(herd).Select(pawn => herd.IndexOf(pawn))), "1, 2");
Check("conditions chosen for the replace button take the rule's place, each with a copy of the rule", string.Join(", ", cullByInjury.WithConditions([HasCond(cut), AnyCond(HediffAnyConditionKind.Implant)]).Select(ShowSpecial)), "cull[hediff:has:Cut Both/Any], cull[any:has:Implant Both/Any]");
Check("and the rule itself stays as it is", ShowSpecial(cullByInjury), "cull[any:has:Injury Both/Any]");
CheckNoErrors("without an error in the log");

Console.WriteLine("the save form of the conditions");
var savedProtect = new ConditionProtectRule { condition = HasNotCond(cut), keepCount = 2, ageScope = AgeScope.Adult, genderScope = GenderScope.Female };
var loadedProtect = new ConditionProtectRule();
ScribeTree.Load(ScribeTree.Save(() => savedProtect.ExposeData()), () => loadedProtect.ExposeData());
Check("a rule by a hediff condition writes it and reads it back", ShowSpecial(loadedProtect), "protect[hediff:no:Cut keep=2 Adult/Female]");
var savedAny = new ConditionCullRule { condition = AnyCond(HediffAnyConditionKind.Implant, false) };
var loadedAny = new ConditionCullRule();
ScribeTree.Load(ScribeTree.Save(() => savedAny.ExposeData()), () => loadedAny.ExposeData());
Check("and one by «without implants»", ShowSpecial(loadedAny), "cull[any:no:Implant Both/Any]");
var savedMaimed = new ConditionCullRule { condition = AnyCond(HediffAnyConditionKind.LastingInjury) };
var loadedMaimed = new ConditionCullRule();
ScribeTree.Load(ScribeTree.Save(() => savedMaimed.ExposeData()), () => loadedMaimed.ExposeData());
Check("and one by «maimed»", ShowSpecial(loadedMaimed), "cull[any:has:LastingInjury Both/Any]");
var presetMaimed = new ConditionCullRule { condition = new V2HediffAnyConditionConverter().ToModel(new V2HediffAnyConditionPreset { Has = true, Kind = "LastingInjury" }).ToCondition() };
Check("«maimed» in the file and back", ShowSpecial(presetMaimed), "cull[any:has:LastingInjury Both/Any]");
Check("a kind number that is no kind reads as the injury one too", ShowSpecial(new ConditionCullRule { condition = new HediffAnyConditionPreset { Kind = "99" }.ToCondition() }), "cull[any:no:Injury Both/Any]");
forceCull.Clear();
forceCull.FromPreset(specialConverter.ToModel(OfSpecialContent("<SpecialList xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\"><Condition xsi:type=\"HediffCondition\"><Hediff>Flu</Hediff></Condition></Rule></Rules></SpecialList>"))!);
Check("a disease named in the hediff file type makes no condition by a hediff: the rule is dropped", forceCull.rules.Count, 0);
Check("with one error in the log", Log.Errors.Count, 1);
Log.Errors.Clear();
var treeOfGone = ScribeTree.Save(() => new ConditionCullRule { condition = HasCond(cut) }.ExposeData());
GenDefDatabase.Forget("Cut");
Log.Errors.Clear();
var loadedGone = new ConditionCullRule();
ScribeTree.Load(treeOfGone, () => loadedGone.ExposeData());
Check("a condition whose def the game no longer has does not read: the rule is marked to be dropped", YesNo(loadedGone.HasNullDef, loadedGone.Matches(Carrying(burn))), "True/False");
Console.WriteLine($"  errors in the log for it: {Log.Errors.Count}");
Log.Errors.Clear();
GenDefDatabase.Register(cut);

Console.WriteLine("the game's own hediff defs");
// The survey table of the game's defs: defName, label, class and the flags, with the kind read by its own rule.
// Five folders up from the build is Checks/ of the tree: the table lies in Data/hediffs (the kit keeps it at its root).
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
        "Hediff_Pregnant" => typeof(Hediff_Pregnant),
        "Hediff_MissingPart" => typeof(Hediff_MissingPart),
        "Hediff_Addiction" => typeof(Hediff_Addiction),
        // Every other class of the game's descends from HediffWithComps, and none from an injury's.
        _ => typeof(HediffWithComps)
    };
    var gameDefs = rows.Select(row => Def(row[0], row[1], sick: row[3] == "true", part: row[4] == "true", hediffClass: ClassOf(row[2]), infection: row.Length > 6 && row[6] == "true")).ToArray();
    ListDefs(gameDefs);

    var wrongKind = rows.Where((row, index) => gameDefs[index].GetKind().ToString() != row[5]).Select(row => row[0]).ToArray();
    Check("the kind of each of the game's defs", $"{gameDefs.Length} defs, wrong: {wrongKind.Length}{(wrongKind.Length > 0 ? " (" + string.Join(", ", wrongKind) + ")" : "")}", $"{rows.Length} defs, wrong: 0");
    // The rules by any of the categories against the game's own defs of them, named here from the game's data — not
    // read off the table's column the stand-in defs were built by: the table and the rules together must pick exactly these.
    var infectionDefs = gameDefs.Where(def => Any(HediffAnyKind.Infection).Matches(Carrying(def))).Select(def => def.defName).OrderBy(name => name).ToArray();
    Check("the rule by any infection picks the game's twelve infection defs and no other", string.Join(", ", infectionDefs), "Animal_Flu, Animal_Plague, FibrousMechanites, Flu, GutWorms, Malaria, MuscleParasites, Plague, ScariaInfection, SensoryMechanites, SleepingSickness, WoundInfection");
    var addictionDefs = gameDefs.Where(def => Any(HediffAnyKind.Addiction).Matches(Carrying(def))).Select(def => def.defName).OrderBy(name => name).ToArray();
    Check("the rule by any addiction picks the game's seven addiction defs and no other — by the class of the table", string.Join(", ", addictionDefs), "AlcoholAddiction, AmbrosiaAddiction, GoJuiceAddiction, LuciferiumAddiction, PsychiteAddiction, SmokeleafAddiction, WakeUpAddiction");
    var missingPartDefs = gameDefs.Where(def => Any(HediffAnyKind.MissingPart).Matches(Carrying(def))).Select(def => def.defName).ToArray();
    Check("the rule by any missing body part picks the game's one def of the missing-part class and no other", string.Join(", ", missingPartDefs), "MissingBodyPart");
    // Two different columns of the table: the infection mark and the sick thought.
    Check("every marked def of the game makes a sick thought — an infected animal is sick", $"{infectionDefs.Length - gameDefs.Count(def => def.isInfection && def.makesSickThought)} marked without it", "0 marked without it");
    Console.WriteLine("  " + string.Join(", ", Enum.GetNames<HediffKind>().Select(kind => $"{kind}: {gameDefs.Count(def => def.GetKind().ToString() == kind)}")));

    // The label a def is shown under: its own, and the defName in parentheses when another def of its kind has the
    // same label — read from the table by its own count.
    var ofOneLabel = gameDefs.ToDictionary(def => def.defName!, def => def.LabelCap.ToString() + (rows.Count(row => row[1] == def.label && row[5] == def.GetKind().ToString()) > 1 ? $" ({def.defName})" : ""));
    var wrongLabel = gameDefs.Where(def => LabelOf(def) != ofOneLabel[def.defName!]).Select(def => def.defName).ToArray();
    Check("the label of each of them", string.Join(", ", wrongLabel), "");
    var toldApart = gameDefs.Where(def => ofOneLabel[def.defName!].Contains('(')).ToArray();
    Check("those told apart", string.Join("; ", toldApart.Select(LabelOf)), string.Join("; ", toldApart.Select(def => ofOneLabel[def.defName!])));

    // The same through the conditions' code: the group of a def that is not a disease, and the label a condition by
    // it shows — told apart as the table's count of same-labelled defs of the kind says.
    var notSick = gameDefs.Where(def => !def.makesSickThought).ToArray();
    var wrongGroup = notSick.Where(def => HediffConditionKinds.GetKind(def).ToString() != rows[Array.IndexOf(gameDefs, def)][5]).Select(def => def.defName).ToArray();
    Check("the kind of each of the game's defs that is not a disease, by the conditions' code", $"{notSick.Length} defs, wrong: {wrongGroup.Length}{(wrongGroup.Length > 0 ? " (" + string.Join(", ", wrongGroup) + ")" : "")}", $"{rows.Length - gameDefs.Count(def => def.makesSickThought)} defs, wrong: 0");
    var wrongConditionLabel = notSick.Where(def => LabelOfCondition(def) != ofOneLabel[def.defName!]).Select(def => def.defName).ToArray();
    Check("the label of each of them as a condition shows it", string.Join(", ", wrongConditionLabel), "");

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
    Check("the effect submenu: neither pregnancy is there, nor a claimed one", SubmenuCount(ASMKeys.CondAddEffect), 206);

    // The conditions' submenus: the same hediffs, through the conditions' own code.
    int ConditionSubmenuCount(string opener)
    {
        Find.WindowStack.Windows.Clear();
        var options = new List<FloatMenuOption>();
        new ConditionSpecialRulesSource().AddRuleOptions(options, SpecialListKind.ForceCull, animalDef, _ => { });
        Click(options, opener);
        return Menu().Count;
    }

    Check("the conditions' injury submenu", ConditionSubmenuCount(ASMKeys.CondAddInjury), 27);
    Check("the conditions' implant submenu", ConditionSubmenuCount(ASMKeys.CondAddImplant), 68);
    Check("the conditions' effect submenu: neither pregnancy is there, nor a claimed one", ConditionSubmenuCount(ASMKeys.CondAddEffect), 206);
    CheckNoErrors("without an error in the log");
}

Console.WriteLine("the closure against an enumeration of the animals");
// Every animal over the defs the rules may name — an injury each absent, a wound, a scar or both; an implant present or
// absent; a body part that is gone (`lastingAlone`) present or absent — and over one no rule names, of the same shape
// (`unnamedLastingAlone` — another body part that is gone). A rule is redundant when no animal comes to it first; it
// exhausts the list when some animal comes to it first and none is left after it.
// Every ordered list of the rule kinds up to three rules long, then random longer ones: the validator must say the same
// of each rule. `single` is the kind of the axis of one state the rules by any hediff of it count — the implant's.
void AgainstEnumeration(string what, HediffDef[] named, HediffDef unnamed, bool woundsAndScars, int randomLists, HediffDef[]? lastingAlone = null, HediffDef? unnamedLastingAlone = null, HediffAnyKind single = HediffAnyKind.Implant)
{
    var bits = named.Length * (woundsAndScars ? 2 : 1) + (lastingAlone?.Length ?? 0) + (unnamedLastingAlone == null ? 0 : 1) + (woundsAndScars ? 2 : 1);
    var animals = Enumerable.Range(0, 1 << bits).Select(state =>
    {
        List<Hediff> carried = [];
        var bit = 0;

        foreach (var def in named)
        {
            if ((state & (1 << bit)) != 0) carried.Add(Make(def));
            bit++;

            if (woundsAndScars)
            {
                if ((state & (1 << bit)) != 0) carried.Add(Scar(def));
                bit++;
            }
        }

        // Lasting for good, a body part that is gone: one instance, never a wound that heals.
        foreach (var def in lastingAlone ?? [])
        {
            if ((state & (1 << bit)) != 0) carried.Add(Make(def));
            bit++;
        }

        if ((state & (1 << bit)) != 0) carried.Add(Make(unnamed));
        bit++;

        if (unnamedLastingAlone != null)
        {
            if ((state & (1 << bit)) != 0) carried.Add(Make(unnamedLastingAlone));
            bit++;
        }

        if (woundsAndScars && (state & (1 << bit)) != 0) carried.Add(Scar(unnamed));

        return CarryingHediffs([.. carried]);
    }).ToArray();
    List<Func<BasePriorityRule>> kinds = [];

    foreach (var has in new[] { true, false })
    {
        foreach (var def in named) kinds.Add(() => new HediffPriorityRule { has = has, hediff = def });

        foreach (var def in lastingAlone ?? []) kinds.Add(() => new HediffPriorityRule { has = has, hediff = def });

        if (woundsAndScars) kinds.Add(() => new HediffAnyPriorityRule { has = has, kind = HediffAnyKind.LastingInjury });

        // The rule by any body part that is gone needs a part no rule names: without one every animal of the state carries the named part.
        if (unnamedLastingAlone != null) kinds.Add(() => new HediffAnyPriorityRule { has = has, kind = HediffAnyKind.MissingPart });

        kinds.Add(() => new HediffAnyPriorityRule { has = has, kind = woundsAndScars ? HediffAnyKind.Injury : single });
    }

    // «R» — never the first to take an animal: redundant; «E» exhausting; «D» — a rule with a twin: it carries the
    // duplicate message alone, not marked redundant whether or not it fires, so the enumeration expects nothing of it.
    string ByTheValidator(BasePriorityRule[] rules) => string.Join(", ", Problems(rules).Split(" | ").Select(entry => entry.Contains("ValidationRedundant") ? "R" : entry.Contains("ValidationExhausts") ? "E" : entry.Contains("ValidationDuplicate") ? "D" : "-"));

    // The same marks, «D» of the validator standing for either mark of the enumeration.
    bool IsSameMarking(string byTheValidator, string byTheAnimals)
    {
        var validator = byTheValidator.Split(", ");
        var animals = byTheAnimals.Split(", ");

        return validator.Length == animals.Length && validator.Zip(animals, (mine, theirs) => mine == "D" || mine == theirs).All(same => same);
    }

    string ByTheAnimals(BasePriorityRule[] rules)
    {
        var comesFirst = new bool[rules.Length];
        var leftAfter = new bool[rules.Length];

        foreach (var animal in animals)
        {
            var first = -1;

            for (var i = 0; i < rules.Length; i++)
            {
                if (first < 0 && rules[i].Matches(animal)) first = i;
                if (first < 0) leftAfter[i] = true;
            }

            if (first >= 0) comesFirst[first] = true;
        }

        return string.Join(", ", rules.Select((_, i) => comesFirst[i] ? (leftAfter[i] ? "-" : "E") : "R"));
    }

    var lists = 0;
    var differences = 0;

    void Compare(BasePriorityRule[] rules)
    {
        lists++;
        var byTheAnimals = ByTheAnimals(rules);

        if (!IsSameMarking(ByTheValidator(rules), byTheAnimals))
        {
            differences++;
            Console.WriteLine($"  differs: [{string.Join("; ", rules.Select(Show))}] — the validator says {ByTheValidator(rules)}, the animals {byTheAnimals}");
        }
    }

    IEnumerable<BasePriorityRule[]> ListsOf(int length)
    {
        var indexes = new int[length];

        while (true)
        {
            yield return [.. indexes.Select(i => kinds[i]())];
            var next = length - 1;

            while (next >= 0 && ++indexes[next] == kinds.Count) indexes[next--] = 0;

            if (next < 0) yield break;
        }
    }

    for (var length = 1; length <= 3; length++)
    {
        foreach (var rules in ListsOf(length)) Compare(rules);
    }

    var random = new Random(20261211);

    for (var n = 0; n < randomLists; n++) Compare([.. Enumerable.Range(0, random.Next(4, 8)).Select(_ => kinds[random.Next(kinds.Count)]())]);

    Check($"the closure of the {what} against the enumeration of the animals", $"{lists} lists, {differences} differences", $"{lists} lists, 0 differences");
}

AgainstEnumeration("injuries", [cut, burn, psychic], executionCut, woundsAndScars: true, randomLists: 4000);
AgainstEnumeration("injuries with a body part that is gone", [cut, burn], executionCut, woundsAndScars: true, randomLists: 4000, lastingAlone: [missing], unnamedLastingAlone: otherMissing);
AgainstEnumeration("implants", [pegLeg, joywire, Def("Chip", "chip", part: true)], Def("OtherImplant", "other implant", part: true), woundsAndScars: false, randomLists: 3000);
AgainstEnumeration("infections", [woundInfection, malariaInfection], modInfection, woundsAndScars: false, randomLists: 3000, single: HediffAnyKind.Infection);
AgainstEnumeration("addictions", [alcohol, luciferium], otherAddiction, woundsAndScars: false, randomLists: 3000, single: HediffAnyKind.Addiction);

Console.WriteLine("the implant submenu and the notice about an implant — «Спека 2a: подменю имплантов» of Specs/impossible-items.md, «Строка правила — имплант, который виду не поставить» and «Подменю имплантов» of Specs/kind-settings.md, «Условие — имплант, который виду не поставить» and «Подменю имплантов особых списков» of Specs/special-rules.md (ASM-0026)");
// The game's rule by the data of the stand-in: recipes as the XML lists them — the users, the parts, the «humanlike
// only» mark, the mark of targeting a part (on, as in the game, unless a recipe says otherwise) — and kinds with a body
// and, for two of them, a list of recipes of their own.
var leg = new BodyPartDef { defName = "Leg" };
var torso = new BodyPartDef { defName = "Torso" };
var brain = new BodyPartDef { defName = "Brain" };
var tooth = new BodyPartDef { defName = "Tooth" };
var teethGroup = new BodyPartGroupDef { defName = "Teeth" };

BodyPartRecord Part(BodyPartDef def, params BodyPartGroupDef[] groups) => new() { def = def, groups = groups.Length == 0 ? null : [.. groups] };

ThingDef Kind(string defName, params BodyPartRecord[] parts) =>
    new() { defName = defName, label = defName, race = new RaceProperties { body = new BodyDef { AllParts = [.. parts] } } };

var dogKind = Kind("Dog", Part(leg), Part(torso), Part(tooth, teethGroup));
var birdKind = Kind("Bird", Part(leg));
var humanKind = Kind("Human", Part(leg), Part(torso));
humanKind.race.Humanlike = true;
var beetleKind = Kind("Beetle");
var rockKind = new ThingDef { defName = "Rock", label = "Rock" };
DefDatabase<ThingDef>.AllDefsListForReading.AddRange([dogKind, birdKind, humanKind, rockKind, beetleKind]);

var chip = Def("Chip", "chip", part: true);
var free = Def("Free", "free", part: true);
var heart = Def("Heart", "heart", part: true);
var teethImplant = Def("TeethImplant", "teeth", part: true);
var unreciped = Def("Unreciped", "unreciped", part: true);
ListDefs(pegLeg, joywire, chip, free, heart, teethImplant, unreciped);

RecipeDef Recipe(string defName, HediffDef adds, List<ThingDef>? users, BodyPartDef[] parts, bool humanlikeOnly = false, BodyPartGroupDef[]? groups = null, bool targetsBodyPart = true) =>
    new() { defName = defName, addsHediff = adds, recipeUsers = users, appliedOnFixedBodyParts = [.. parts], appliedOnFixedBodyPartGroups = [.. groups ?? []], humanlikeOnly = humanlikeOnly, targetsBodyPart = targetsBodyPart };

var installPegLeg = Recipe("InstallPegLeg", pegLeg, [humanKind], [leg]);
var installJoywire = Recipe("InstallJoywire", joywire, null, [torso]);
var installChip = Recipe("InstallChip", chip, [dogKind, birdKind], [brain]);
var installFree = Recipe("InstallFree", free, [dogKind], [], targetsBodyPart: false);
var installHeart = Recipe("InstallHeart", heart, [dogKind, humanKind], [leg], humanlikeOnly: true);
var installTeeth = Recipe("InstallTeeth", teethImplant, [dogKind], [], groups: [teethGroup]);
dogKind.recipes = [installJoywire];
birdKind.recipes = [installJoywire];
DefDatabase<RecipeDef>.AllDefsListForReading.Clear();
DefDatabase<RecipeDef>.AllDefsListForReading.AddRange([installPegLeg, installJoywire, installChip, installFree, installHeart, installTeeth]);

// «Y» where the game lets the implant be given to the kind, «N» where it does not: by the recipe's users (its own list
// or the kind's own recipes), the part of the kind's body, the recipe's «humanlike only» mark; an implant no recipe
// adds — to no kind (the owner's decision of 30.12.2026: the game offers no way to it); nothing asked of a def that
// is not a pawn's but the rule's questions.
var modAssembly = typeof(HediffPriorityRule).Assembly;
var applicability = modAssembly.GetType("ASM.HediffApplicabilityHelper", true)!;
var appliesMethod = applicability.GetMethod("IsApplicableToKind", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
var reportMethod = applicability.GetMethod("GetReport", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
var implantableMethod = applicability.GetMethod("IsImplantableKind", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
bool Applies(HediffDef? hediff, ThingDef? kind) => (bool)appliesMethod.Invoke(null, [hediff, kind])!;
AcceptanceReport Report(HediffDef? hediff, ThingDef? kind) => (AcceptanceReport)reportMethod.Invoke(null, [hediff, kind])!;
bool Implantable(ThingDef? kind) => (bool)implantableMethod.Invoke(null, [kind])!;

var implants = new[] { pegLeg, joywire, chip, free, heart, teethImplant, unreciped };
string Row(ThingDef? kind) => string.Join(" ", implants.Select(hediff => Applies(hediff, kind) ? "Y" : "N"));
Check("the game's rule by the stand-in's data: a kind among the recipe's users with the part in its body, a kind listing the recipe among its own, a body without the part, «humanlike only» — kept for a humanlike kind, kept from a kind that is not, a recipe naming no part, an implant without a recipe — to no kind", YesNo(
    Row(dogKind) == "N Y N Y N Y N", Row(birdKind) == "N N N N N N N", Row(humanKind) == "Y N N N Y N N", Row(rockKind) == "N N N N N N N", Row(beetleKind) == "N N N N N N N"), "True/True/True/True/True");
Check("an implant without a recipe: refused to every kind, as one whose recipe is not offered", YesNo(
    !Applies(unreciped, dogKind), !Applies(unreciped, humanKind), !Report(unreciped, dogKind).Accepted, Report(unreciped, dogKind).Reason is null or ""), "True/True/True/True");
Check("a recipe for humanlike only: offered to a humanlike kind among its users — not to a kind that has the part and is not humanlike", YesNo(
    Applies(heart, humanKind), !Applies(heart, dogKind)), "True/True");
Check("a recipe whose part the body lacks: the implant is refused — to a user of the recipe too", YesNo(
    !Applies(chip, dogKind), !Applies(teethImplant, birdKind)), "True/True");
Check("the recipe rule asks the kind's own list and the recipe's users, as the game's AllRecipeUsers does", YesNo(
    installJoywire.AllRecipeUsers.Contains(dogKind), installJoywire.AllRecipeUsers.Contains(birdKind), installPegLeg.AllRecipeUsers.Contains(humanKind), !installChip.AllRecipeUsers.Contains(dogKind)), "True/True/True/False");
Check("without a hediff, without a kind, or for a hediff of another kind: accepted, with no reason", YesNo(
    Applies(null, dogKind), Applies(pegLeg, null), Applies(cut, dogKind),
    !Report(pegLeg, dogKind).Accepted, Report(pegLeg, dogKind).Reason is null or ""), "True/True/True/True/True");
Check("whether a kind can be given any implant at all: a kind given some, a kind given none — no recipe reaches it, a kind without a body, without a kind", YesNo(
    Implantable(dogKind), !Implantable(birdKind), !Implantable(beetleKind), Implantable(null)), "True/True/True/True");

// A recipe that targets a body part but names none: the game's list of parts to apply it on is empty, so it is offered to
// nobody — the implant it adds is given to no kind; the same recipe not targeting a part asks nothing of the body.
var targeted = Def("Targeted", "targeted", part: true);
var installTargeted = Recipe("InstallTargeted", targeted, [dogKind, humanKind], [], targetsBodyPart: true);
DefDatabase<HediffDef>.AllDefsListForReading.Add(targeted);
DefDatabase<RecipeDef>.AllDefsListForReading.Add(installTargeted);
Check("a recipe that targets a part and names none offers the implant to nobody; one that targets no part asks nothing of the body", YesNo(
    !Applies(targeted, dogKind), !Applies(targeted, humanKind), Applies(free, dogKind)), "True/True/True");
installTargeted.targetsBodyPart = false;
Check("the same recipe with the mark off: applicable to its users", YesNo(Applies(targeted, dogKind), Applies(targeted, humanKind), !Applies(targeted, birdKind)), "True/True/True");
DefDatabase<HediffDef>.AllDefsListForReading.Remove(targeted);
DefDatabase<RecipeDef>.AllDefsListForReading.Remove(installTargeted);

// The game asks of a recipe first whether it targets a part at all: one that does not is offered to its users without a
// question of the body, whatever parts it names — DrawMedOperationsTab asks the worker for the parts only under the mark;
// the same recipe with the mark on is offered to a kind with a part it names alone.
var untargeted = Def("Untargeted", "untargeted", part: true);
var installUntargeted = Recipe("InstallUntargeted", untargeted, [dogKind, birdKind], [torso], targetsBodyPart: false);
DefDatabase<HediffDef>.AllDefsListForReading.Add(untargeted);
DefDatabase<RecipeDef>.AllDefsListForReading.Add(installUntargeted);
Check("a recipe that targets no part is offered to its users without a question of the body — to one lacking the part it names too", YesNo(
    Applies(untargeted, dogKind), Applies(untargeted, birdKind)), "True/True");
installUntargeted.targetsBodyPart = true;
Check("the same recipe with the mark on: offered to a kind with the part it names alone", YesNo(
    Applies(untargeted, dogKind), !Applies(untargeted, birdKind)), "True/True");
DefDatabase<HediffDef>.AllDefsListForReading.Remove(untargeted);
DefDatabase<RecipeDef>.AllDefsListForReading.Remove(installUntargeted);

// The options of the implant submenu in the order the player sees them: by the hediff's label, a gray one in parentheses —
// for the rules' submenu and for the conditions' alike; the rules and conditions the options add are kept to ask their rows.
(List<FloatMenuOption>, List<HediffDef>, List<Func<ThingDef, string?>>) RulesSubmenu(ThingDef kind)
{
    var added = new List<BasePriorityRule>();
    var ruleOptions = new List<FloatMenuOption>();
    Find.WindowStack.Windows.Clear();
    new HediffRuleOptionsSource().AddRuleOptions(ruleOptions, RuleBucket.AdultMale, kind, added.Add);
    Click(ruleOptions, ASMKeys.CondAddImplant);
    var submenu = Menu();
    var rules = new List<HediffPriorityRule>();
    foreach (var option in submenu) option.action();
    rules.AddRange(added.Cast<HediffPriorityRule>());
    return (submenu, [.. rules.Select(rule => rule.hediff!)], [.. rules.Select<HediffPriorityRule, Func<ThingDef, string?>>(rule => rule.GetKindWarning)]);
}

(List<FloatMenuOption>, List<HediffDef>, List<Func<ThingDef, string?>>) ConditionsSubmenu(ThingDef kind)
{
    var added = new List<IEnumerable<ISpecialRule>>();
    Find.WindowStack.Windows.Clear();
    var conditionOptions = new List<FloatMenuOption>();
    source.AddRuleOptions(conditionOptions, SpecialListKind.Protect, kind, added.Add);
    Click(conditionOptions, ASMKeys.CondAddImplant);
    var submenu = Menu();
    var conditions = new List<HediffCondition>();
    foreach (var option in submenu) option.action();
    conditions.AddRange(added.SelectMany(rules => rules).OfType<ConditionSpecialRule>().Select(rule => rule.condition).OfType<HediffCondition>());
    return (submenu, [.. conditions.Select(condition => condition.hediff!)], [.. conditions.Select<HediffCondition, Func<ThingDef, string?>>(condition => condition.GetKindWarning)]);
}

string Sequence((List<FloatMenuOption> options, List<HediffDef> defs, List<Func<ThingDef, string?>> notices) submenu) =>
    string.Join(" ", submenu.options.Select((option, i) =>
    {
        var label = submenu.defs[i].label is { Length: > 0 } text ? char.ToUpper(text[0]) + text[1..] : submenu.defs[i].label;
        return option is GrayFloatMenuOption ? $"({label})" : label;
    }));

Check("the rules' implant submenu for a kind the game gives four implants to: they first, white, the other three gray below — the implant without a recipe among them",
    Sequence(RulesSubmenu(dogKind)), "Free Joywire Teeth (Chip) (Heart) (Peg leg) (Unreciped)");
Check("for a kind the game gives no implant to: all gray, by label", Sequence(RulesSubmenu(birdKind)), "(Chip) (Free) (Heart) (Joywire) (Peg leg) (Teeth) (Unreciped)");
Check("for a humanlike kind: the two recipes meant for it — one of them for humanlike only — are white", Sequence(RulesSubmenu(humanKind)), "Heart Peg leg (Chip) (Free) (Joywire) (Teeth) (Unreciped)");
Check("for a def without a race: all gray", Sequence(RulesSubmenu(rockKind)), "(Chip) (Free) (Heart) (Joywire) (Peg leg) (Teeth) (Unreciped)");
Check("the conditions' implant submenu reads the same", YesNo(
    Sequence(ConditionsSubmenu(dogKind)) == Sequence(RulesSubmenu(dogKind)), Sequence(ConditionsSubmenu(birdKind)) == Sequence(RulesSubmenu(birdKind)),
    Sequence(ConditionsSubmenu(humanKind)) == Sequence(RulesSubmenu(humanKind))), "True/True/True");

foreach (var kind in new[] { dogKind, birdKind, humanKind, rockKind })
{
    var rules = RulesSubmenu(kind);
    var conditions = ConditionsSubmenu(kind);
    Check($"{kind.defName}: a gray option is exactly one whose rule, and whose condition, carries the notice — whichever the variant",
        YesNo(rules.Item1.Select((option, i) => (option is GrayFloatMenuOption) == (rules.Item3[i](kind) is not null)).All(same => same),
            conditions.Item1.Select((option, i) => (option is GrayFloatMenuOption) == (conditions.Item3[i](kind) is not null)).All(same => same),
            rules.Item1.Select((option, i) => (option is GrayFloatMenuOption) == (new HediffPriorityRule { has = false, hediff = rules.Item2[i] }.GetKindWarning(kind) is not null)).All(same => same)),
        "True/True/True");
}

Check("a gray option is still chosen: it adds its rule and its condition", YesNo(
    RulesSubmenu(dogKind).Item2.Contains(pegLeg), ConditionsSubmenu(dogKind).Item2.Contains(pegLeg)), "True/True");

// The notice of a row: «!» where the kind can't be given the implant, «-» where it can — for «has» and «has not» alike.
string Notices(ThingDef kind, Func<HediffDef?, ThingDef, string?> notice) =>
    string.Concat(implants.Select(hediff => notice(hediff, kind) is null ? "-" : "!"));

Check("the rule's notice stands exactly where the kind can't be given the implant, «has» and «has not» alike — the implant without a recipe marked too",
    YesNo(Notices(dogKind, (hediff, kind) => new HediffPriorityRule { hediff = hediff }.GetKindWarning(kind)) == "!-!-!-!",
        Notices(dogKind, (hediff, kind) => new HediffPriorityRule { has = false, hediff = hediff }.GetKindWarning(kind)) == Notices(dogKind, (hediff, kind) => new HediffPriorityRule { hediff = hediff }.GetKindWarning(kind)),
        Notices(birdKind, (hediff, kind) => new HediffPriorityRule { hediff = hediff }.GetKindWarning(kind)) == "!!!!!!!",
        Notices(humanKind, (hediff, kind) => new HediffPriorityRule { hediff = hediff }.GetKindWarning(kind)) == "-!!!-!!"),
    "True/True/True/True");
Check("the condition's notice stands in the same places, «has» and «has not» alike",
    YesNo(Notices(dogKind, (hediff, kind) => new HediffCondition { hediff = hediff }.GetKindWarning(kind)) == Notices(dogKind, (hediff, kind) => new HediffPriorityRule { hediff = hediff }.GetKindWarning(kind)),
        Notices(dogKind, (hediff, kind) => new HediffCondition { has = false, hediff = hediff }.GetKindWarning(kind)) == Notices(dogKind, (hediff, kind) => new HediffPriorityRule { hediff = hediff }.GetKindWarning(kind))),
    "True/True");
// The key is written as it is, not through ASMKeys: so the harness builds against a build without it; the stand-in's
// translation gives the key for the text.
var implantTip = "ASM.ImplantNotApplicableTip";
Check("the notice is the implant's own text, whole: the game names no reason", YesNo(
    new HediffPriorityRule { hediff = pegLeg }.GetKindWarning(dogKind) == implantTip,
    new HediffCondition { hediff = pegLeg }.GetKindWarning(dogKind) == implantTip,
    new HediffPriorityRule { hediff = pegLeg }.GetKindWarning(dogKind) != ASMKeys.TrainingNotApplicableTip.Translate().Resolve()), "True/True/True");
Check("no notice: without a kind, without a hediff, for an injury, for the general «any implant» rule and condition", YesNo(
    new HediffPriorityRule { hediff = pegLeg }.GetKindWarning(null!) is null, new HediffPriorityRule().GetKindWarning(dogKind) is null,
    new HediffPriorityRule { hediff = cut }.GetKindWarning(dogKind) is null, new HediffAnyPriorityRule { kind = HediffAnyKind.Implant }.GetKindWarning(dogKind) is null,
    new HediffCondition { hediff = pegLeg }.GetKindWarning(null!) is null, new HediffCondition { hediff = cut }.GetKindWarning(dogKind) is null,
    new HediffAnyCondition { kind = HediffAnyConditionKind.Implant }.GetKindWarning(dogKind) is null), "True/True/True/True/True/True/True");

// A rule by an implant the kind can't be given is the player's own: it works for the kind, so a preset and a paste bring it.
var byPegLeg = new HediffPriorityRule { hediff = pegLeg };
Check("the rule and the condition work for the kind — the notice is not a reason to sort them out", YesNo(byPegLeg.WorksForKind(dogKind), new HediffCondition { hediff = pegLeg }.WorksForKind(dogKind)), "True/True");
var byPreset = new KindPrioritySettings();
byPreset.FromPreset([new HediffRulePreset { Hediff = "PegLeg", Has = true }], RuleBucket.AdultMale, dogKind);
Check("a preset applied to the kind brings the rule by an implant the kind can't be given", string.Join(", ", byPreset.Get(RuleBucket.AdultMale).Select(Show)), "hediff:has:PegLeg");
byPreset.Paste(RuleBucket.AdultMale, [byPegLeg], dogKind);
Check("and a paste into the kind's list does", string.Join(", ", byPreset.Get(RuleBucket.AdultMale).Select(Show)), "hediff:has:PegLeg");

// The setting of the impossible items: where the tree has it; without it the checks of the block are left out.
var showImpossibleItemsField = typeof(ASMSettings).GetField("showImpossibleItems", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

if (showImpossibleItemsField is not null)
{
    var modSettings = ASMMod.Settings;

    void Setting(bool? shown = null)
    {
        var settings = new ASMSettings();

        if (shown is not null)
        {
            showImpossibleItemsField.SetValue(settings, shown);
        }

        ASMMod.Settings = settings;
    }

    // The menu of the rules and the menu of the conditions for the kind: the hediff options' labels, the implant item in or out.
    (string rules, string conditions) Menus(ThingDef kind)
    {
        var ruleOptions = new List<FloatMenuOption>();
        new HediffRuleOptionsSource().AddRuleOptions(ruleOptions, RuleBucket.AdultMale, kind, _ => { });
        var conditionOptions = new List<FloatMenuOption>();
        source.AddRuleOptions(conditionOptions, SpecialListKind.Protect, kind, _ => { });
        return (Labels(ruleOptions), Labels(conditionOptions));
    }

    // A kind the game gives no implant to at all: the one implant without a recipe leaves the database for a while.
    // With the box on the «Implant...» item stands between «maimed» and «any implant»; without it — nothing of it.
    try
    {
        Setting(false);
        Check("the box unticked: the rules' implant submenu holds the possible alone, in the former order, each adding its rule",
            Sequence(RulesSubmenu(dogKind)), "Free Joywire Teeth");
        Check("and the conditions' submenu likewise", Sequence(ConditionsSubmenu(dogKind)), "Free Joywire Teeth");
        Check("a kind given two implants: those two alone", Sequence(RulesSubmenu(humanKind)), "Heart Peg leg");
        Check("the rule's notice stays in the row whatever the box", new HediffPriorityRule { hediff = pegLeg }.GetKindWarning(dogKind), implantTip);
        var birdOff = Menus(birdKind);
        Check("the box unticked, a kind that no recipe reaches: no «Implant...» item in either menu", YesNo(!birdOff.rules.Contains(ASMKeys.CondAddImplant), !birdOff.conditions.Contains(ASMKeys.CondAddImplant)), "True/True");

        DefDatabase<HediffDef>.AllDefsListForReading.Remove(unreciped);
        Setting(false);
        var beetleOff = Menus(beetleKind);
        Setting(true);
        var beetleOn = Menus(beetleKind);

        string WithImplant(string menu) => menu.Replace($"{AnyLastingInjuryName}, {AnyImplantName}", $"{AnyLastingInjuryName}, {ASMKeys.CondAddImplant}, {AnyImplantName}");

        // With the box off the «Training...» item leaves the menu of a kind that trains in nothing too, and «Disease...» the
        // menu of a def without a race: all three items out, the menus read alike.
        string WithoutChoices(string menu) => menu.Replace($"{ASMKeys.CondAddImplant}, ", "").Replace($"{ASMKeys.CondAddTraining}, ", "").Replace($"{ASMKeys.CondAddDisease}, ", "");

        Check("the box unticked, a kind that can't be given any implant: no «Implant...» item in the rules' menu, «any implant» in its place; with the box on the item stands between «maimed» and «any implant», the rest as it was",
            YesNo(!beetleOff.rules.Contains(ASMKeys.CondAddImplant), beetleOff.rules.Contains(AnyImplantName), WithImplant(beetleOff.rules) == beetleOn.rules || WithoutChoices(beetleOn.rules) == WithoutChoices(beetleOff.rules)), "True/True/True");
        Check("and none in the conditions' menu, the same way", YesNo(!beetleOff.conditions.Contains(ASMKeys.CondAddImplant), beetleOff.conditions.Contains(AnyImplantName), WithImplant(beetleOff.conditions) == beetleOn.conditions || WithoutChoices(beetleOn.conditions) == WithoutChoices(beetleOff.conditions)), "True/True/True");
        Check("without a kind the item is offered whatever the box", ImpossibleItemsHelper.IsImplantSubmenuOffered(null), true);
        DefDatabase<HediffDef>.AllDefsListForReading.Add(unreciped);
    }
    finally
    {
        ASMMod.Settings = modSettings;
    }

    ASMMod.Settings = null;
    Check("without the mod's settings — outside the game — the impossible implants are shown and the item offered", YesNo(
        Sequence(RulesSubmenu(birdKind)) == "(Chip) (Free) (Heart) (Joywire) (Peg leg) (Teeth) (Unreciped)", Menus(beetleKind).rules.Contains(ASMKeys.CondAddImplant)), "True/True");
}

Console.WriteLine("the disease submenu and the notice about a disease — «Спека 2b: подменю болезней» of Specs/impossible-items.md, «Строка правила — болезнь, которой у вида не бывает» and «Подменю болезней» of Specs/kind-settings.md, «Условие — болезнь, которой у вида не бывает» and «Подменю болезней особых списков» of Specs/special-rules.md (ASM-0026, round 3)");
// The game's ways of a disease by the data of the stand-in: incidents — the disease, the worker (the animal one or
// another), the parts to affect; the givers of a kind's sets; the two hediffs the infecter of a wound names.
var catFlu = Def("CatFlu", "cat flu", sick: true);
// the flu of the game — «Flu» of Hediffs_Local_Infections.xml; the probe of the run scenario (disease-mod-path.lua)
// reads it by this name as its control
var humanFlu = Def("Flu", "human flu", sick: true);
var rot = Def("Rot", "rot", sick: true);
var giverPlague = Def("GiverPlague", "giver plague", sick: true);
var anInfection = Def("WoundInfection", "infection", sick: true);
var legFlu = Def("LegFlu", "leg flu", sick: true);
var toxicBuildup = Def("ToxicBuildup", "toxic buildup", sick: true);
ListDefs(catFlu, humanFlu, rot, giverPlague, anInfection, legFlu, toxicBuildup);
var mechKind = Kind("Mech", Part(leg));
mechKind.race.IsFlesh = false;
var bugKind = Kind("Bug", Part(brain));
DefDatabase<ThingDef>.AllDefsListForReading.AddRange([mechKind, bugKind]);
dogKind.race.hediffGiverSets = [new HediffGiverSetDef { defName = "DogGivers", hediffGivers = [new HediffGiver { hediff = giverPlague }] }];
// The stand-in's HediffDefOf is reached by reflection: named straight, it would bind to the game's own class, through
// the integration's stand-in, and its fields are of the game's HediffDef — not the stand-in's.
var hediffDefOf = typeof(HediffDef).Assembly.GetType("RimWorld.HediffDefOf")!;
hediffDefOf.GetField("WoundInfection")!.SetValue(null, anInfection);
hediffDefOf.GetField("ScariaInfection")!.SetValue(null, null);
hediffDefOf.GetField("ToxicBuildup")!.SetValue(null, toxicBuildup);

IncidentDef Incident(string defName, HediffDef disease, Type worker, BodyPartDef[]? parts = null) =>
    new() { defName = defName, diseaseIncident = disease, workerClass = worker, diseasePartsToAffect = parts is null ? null : [.. parts] };

DefDatabase<IncidentDef>.AllDefsListForReading.AddRange([
    Incident("Disease_CatFlu", catFlu, typeof(IncidentWorker_DiseaseAnimal)),
    Incident("Disease_Flu", humanFlu, typeof(IncidentWorker)),
    Incident("Disease_LegFlu", legFlu, typeof(IncidentWorker_DiseaseAnimal), [brain]),
]);

// «Y» where a way of the game brings the disease to the kind, «N» where none does: the infection of a wound — to every
// kind of flesh; a giver of the kind's sets; an incident whose worker chooses animals alone — not to a humanlike kind,
// with a part the disease falls on when the incident names parts; nothing without flesh, nothing without a race.
var diseases = new[] { catFlu, humanFlu, rot, giverPlague, anInfection, legFlu, toxicBuildup };
string DiseaseRow(ThingDef? kind) => string.Join(" ", diseases.Select(disease => Applies(disease, kind) ? "Y" : "N"));
Check("the game's ways of a disease by the stand-in's data: the infection of a wound and the toxic buildup — the ways open to every flesh, a giver of the kind's sets, an incident whose worker chooses animals alone — refused to a humanlike kind, asked of the parts the incident names", YesNo(
    DiseaseRow(dogKind) == "Y N N Y Y N Y", DiseaseRow(birdKind) == "Y N N N Y N Y", DiseaseRow(humanKind) == "N N N N Y N Y",
    DiseaseRow(bugKind) == "Y N N N Y Y Y", DiseaseRow(mechKind) == "N N N N N N N", DiseaseRow(rockKind) == "N N N N N N N"), "True/True/True/True/True/True");
Check("without a hediff, without a kind, or for a hediff of another kind: accepted, with no reason; a disease no way brings: refused, with none either", YesNo(
    Applies(null, dogKind), Applies(catFlu, null), Applies(cut, dogKind), !Report(rot, dogKind).Accepted, Report(rot, dogKind).Reason is null or ""), "True/True/True/True/True");

(List<FloatMenuOption>, List<HediffDef>, List<Func<ThingDef, string?>>) DiseaseRulesSubmenu(ThingDef kind)
{
    var added = new List<BasePriorityRule>();
    var ruleOptions = new List<FloatMenuOption>();
    Find.WindowStack.Windows.Clear();
    new HediffRuleOptionsSource().AddRuleOptions(ruleOptions, RuleBucket.AdultMale, kind, added.Add);
    Click(ruleOptions, ASMKeys.CondAddDisease);
    var submenu = Menu();
    var rules = new List<DiseasePriorityRule>();
    foreach (var option in submenu) option.action();
    rules.AddRange(added.Cast<DiseasePriorityRule>());
    return (submenu, [.. rules.Select(rule => rule.disease!)], [.. rules.Select<DiseasePriorityRule, Func<ThingDef, string?>>(rule => rule.GetKindWarning)]);
}

(List<FloatMenuOption>, List<HediffDef>, List<Func<ThingDef, string?>>) DiseaseConditionsSubmenu(ThingDef kind)
{
    var added = new List<IEnumerable<ISpecialRule>>();
    Find.WindowStack.Windows.Clear();
    var conditionOptions = new List<FloatMenuOption>();
    source.AddRuleOptions(conditionOptions, SpecialListKind.Protect, kind, added.Add);
    Click(conditionOptions, ASMKeys.CondAddDisease);
    var submenu = Menu();
    var conditions = new List<DiseaseCondition>();
    foreach (var option in submenu) option.action();
    conditions.AddRange(added.SelectMany(rules => rules).OfType<ConditionSpecialRule>().Select(rule => rule.condition).OfType<DiseaseCondition>());
    return (submenu, [.. conditions.Select(condition => condition.disease!)], [.. conditions.Select<DiseaseCondition, Func<ThingDef, string?>>(condition => condition.GetKindWarning)]);
}

Check("the rules' disease submenu for a kind with four ways to a disease: they first, white, the other three gray below",
    Sequence(DiseaseRulesSubmenu(dogKind)), "Cat flu Giver plague Infection Toxic buildup (Human flu) (Leg flu) (Rot)");
Check("for a kind with the incident and the two common ways alone: those three white", Sequence(DiseaseRulesSubmenu(birdKind)), "Cat flu Infection Toxic buildup (Giver plague) (Human flu) (Leg flu) (Rot)");
Check("for a humanlike kind: the two common ways alone are white", Sequence(DiseaseRulesSubmenu(humanKind)), "Infection Toxic buildup (Cat flu) (Giver plague) (Human flu) (Leg flu) (Rot)");
Check("for a kind without flesh and for a def without a race: all gray", YesNo(
    Sequence(DiseaseRulesSubmenu(mechKind)) == "(Cat flu) (Giver plague) (Human flu) (Infection) (Leg flu) (Rot) (Toxic buildup)", Sequence(DiseaseRulesSubmenu(rockKind)) == "(Cat flu) (Giver plague) (Human flu) (Infection) (Leg flu) (Rot) (Toxic buildup)"), "True/True");
Check("the conditions' disease submenu — the one the special lists' menu has of its own — reads the same", YesNo(
    Sequence(DiseaseConditionsSubmenu(dogKind)) == Sequence(DiseaseRulesSubmenu(dogKind)), Sequence(DiseaseConditionsSubmenu(birdKind)) == Sequence(DiseaseRulesSubmenu(birdKind)),
    Sequence(DiseaseConditionsSubmenu(humanKind)) == Sequence(DiseaseRulesSubmenu(humanKind))), "True/True/True");

foreach (var kind in new[] { dogKind, birdKind, humanKind, mechKind })
{
    var rules = DiseaseRulesSubmenu(kind);
    var conditions = DiseaseConditionsSubmenu(kind);
    Check($"{kind.defName}: a gray disease option is exactly one whose rule, and whose condition, carries the notice — whichever the variant",
        YesNo(rules.Item1.Select((option, i) => (option is GrayFloatMenuOption) == (rules.Item3[i](kind) is not null)).All(same => same),
            conditions.Item1.Select((option, i) => (option is GrayFloatMenuOption) == (conditions.Item3[i](kind) is not null)).All(same => same),
            rules.Item1.Select((option, i) => (option is GrayFloatMenuOption) == (new DiseasePriorityRule { has = false, disease = rules.Item2[i] }.GetKindWarning(kind) is not null)).All(same => same)),
        "True/True/True");
}

Check("a gray option is still chosen: it adds its rule and its condition", YesNo(
    DiseaseRulesSubmenu(dogKind).Item2.Contains(rot), DiseaseConditionsSubmenu(dogKind).Item2.Contains(rot)), "True/True");

// The notice of a row: «!» where no way of the game brings the disease to the kind, «-» where one does — for «has» and «has not» alike.
string DiseaseNotices(ThingDef kind, Func<HediffDef?, ThingDef, string?> notice) =>
    string.Concat(diseases.Select(disease => notice(disease, kind) is null ? "-" : "!"));
var diseaseTip = "ASM.DiseaseNotApplicableTip";

Check("the rule's notice stands exactly where no way of the game brings the disease to the kind — the kind of three ways, the kind of two, the humanlike kind",
    $"{DiseaseNotices(dogKind, (disease, kind) => new DiseasePriorityRule { disease = disease }.GetKindWarning(kind))} {DiseaseNotices(birdKind, (disease, kind) => new DiseasePriorityRule { disease = disease }.GetKindWarning(kind))} {DiseaseNotices(humanKind, (disease, kind) => new DiseasePriorityRule { disease = disease }.GetKindWarning(kind))}",
    "-!!--!- -!!!-!- !!!!-!-");
Check("and «has not» alike", YesNo(
    DiseaseNotices(dogKind, (disease, kind) => new DiseasePriorityRule { has = false, disease = disease }.GetKindWarning(kind)) == DiseaseNotices(dogKind, (disease, kind) => new DiseasePriorityRule { disease = disease }.GetKindWarning(kind)),
    DiseaseNotices(birdKind, (disease, kind) => new DiseasePriorityRule { has = false, disease = disease }.GetKindWarning(kind)) == DiseaseNotices(birdKind, (disease, kind) => new DiseasePriorityRule { disease = disease }.GetKindWarning(kind))),
    "True/True");
Check("the condition's notice stands in the same places, «has» and «has not» alike",
    YesNo(DiseaseNotices(dogKind, (disease, kind) => new DiseaseCondition { disease = disease }.GetKindWarning(kind)) == DiseaseNotices(dogKind, (disease, kind) => new DiseasePriorityRule { disease = disease }.GetKindWarning(kind)),
        DiseaseNotices(birdKind, (disease, kind) => new DiseaseCondition { has = false, disease = disease }.GetKindWarning(kind)) == DiseaseNotices(birdKind, (disease, kind) => new DiseasePriorityRule { disease = disease }.GetKindWarning(kind))),
    "True/True");
Check("the notice is the disease's own text, whole: the game names no reason", YesNo(
    new DiseasePriorityRule { disease = rot }.GetKindWarning(dogKind) == diseaseTip, new DiseaseCondition { disease = rot }.GetKindWarning(dogKind) == diseaseTip,
    new DiseasePriorityRule { disease = rot }.GetKindWarning(dogKind) != implantTip), "True/True/True");
Check("no notice: a disease a way brings, without a kind, without a hediff, at the general «any disease» rule and condition, at a rule or a condition by an injury", YesNo(
    new DiseasePriorityRule { disease = catFlu }.GetKindWarning(dogKind) is null, new DiseasePriorityRule { disease = rot }.GetKindWarning(null!) is null,
    new DiseasePriorityRule().GetKindWarning(dogKind) is null, new DiseaseAnyPriorityRule().GetKindWarning(dogKind) is null,
    new DiseaseCondition { disease = rot }.GetKindWarning(null!) is null, new DiseaseAnyCondition().GetKindWarning(dogKind) is null,
    new HediffPriorityRule { hediff = cut }.GetKindWarning(dogKind) is null, new HediffCondition { hediff = cut }.GetKindWarning(dogKind) is null), "True/True/True/True/True/True/True/True");
Check("the rule and the condition by a disease no way brings work for the kind — the notice is not a reason to sort them out", YesNo(
    new DiseasePriorityRule { disease = rot }.WorksForKind(dogKind), new DiseaseCondition { disease = rot }.WorksForKind(dogKind)), "True/True");
var byRotPreset = new KindPrioritySettings();
byRotPreset.FromPreset([new DiseaseRulePreset { Disease = "Rot", Has = true }], RuleBucket.AdultMale, dogKind);
Check("a preset applied to the kind brings the rule by it", string.Join(", ", byRotPreset.Get(RuleBucket.AdultMale).Select(Show)), "disease:has:Rot");

// The setting of the impossible items: where the tree has it; without it the checks of the block are left out.
if (showImpossibleItemsField is not null)
{
    var modSettings = ASMMod.Settings;

    try
    {
        var settings = new ASMSettings();
        showImpossibleItemsField.SetValue(settings, false);
        ASMMod.Settings = settings;
        Check("the box unticked: the rules' disease submenu holds the diseases the game brings to the kind alone, in the former order; the conditions' likewise", YesNo(
            Sequence(DiseaseRulesSubmenu(dogKind)) == "Cat flu Giver plague Infection Toxic buildup", Sequence(DiseaseConditionsSubmenu(dogKind)) == "Cat flu Giver plague Infection Toxic buildup"), "True/True");
        var ruleOptions = new List<FloatMenuOption>();
        new HediffRuleOptionsSource().AddRuleOptions(ruleOptions, RuleBucket.AdultMale, mechKind, _ => { });
        var conditionOptions = new List<FloatMenuOption>();
        source.AddRuleOptions(conditionOptions, SpecialListKind.Protect, mechKind, _ => { });
        var dogRuleOptions = new List<FloatMenuOption>();
        new HediffRuleOptionsSource().AddRuleOptions(dogRuleOptions, RuleBucket.AdultMale, dogKind, _ => { });
        Check("the box unticked, a kind no way brings a disease to: no «Disease...» item in either menu, «any disease» in its place; for a kind with a way the item stays; without a kind the item is offered", YesNo(
            !Labels(ruleOptions).Contains(ASMKeys.CondAddDisease), !Labels(conditionOptions).Contains(ASMKeys.CondAddDisease),
            Labels(ruleOptions).Contains(ASMKeys.CondGeneralAnyDisease) && Labels(conditionOptions).Contains(ASMKeys.CondGeneralAnyDisease),
            Labels(dogRuleOptions).Contains(ASMKeys.CondAddDisease), ImpossibleItemsHelper.IsDiseaseSubmenuOffered(null)), "True/True/True/True/True");
        Check("the rule's notice stays in the row whatever the box", new DiseasePriorityRule { disease = rot }.GetKindWarning(dogKind), diseaseTip);
    }
    finally
    {
        ASMMod.Settings = modSettings;
    }

    Check("with the box on, the «Disease...» item is offered to the kind no way brings a disease to", YesNo(
        ImpossibleItemsHelper.IsDiseaseSubmenuOffered(mechKind), Sequence(DiseaseRulesSubmenu(mechKind)) == "(Cat flu) (Giver plague) (Human flu) (Infection) (Leg flu) (Rot) (Toxic buildup)"), "True/True");
}

// Round 4 (the review of 01.01.2027): the rot stink's way to the rot of the lungs — open to a kind with a lung, as the
// game asks of the parts; a dryad — never a victim of the disease incidents; the second name of the wound's infection;
// the notice at the old form of a rule and a condition by a disease — the form a save of the earlier versions keeps.
var lung = new BodyPartDef { defName = "Lung", label = "lung" };
var lungRot = Def("LungRot", "lung rot", sick: true);
var scaria = Def("ScariaInfection", "scaria infection", sick: true);
// The menu keeps its list of defs until the first of them is gone from the database: an emptied database drops it, the
// next ask of either menu builds it anew — with the two defs among the former ones.
var diseasesBefore = DefDatabase<HediffDef>.AllDefsListForReading.ToArray();
ListDefs();
Sequence(DiseaseRulesSubmenu(rockKind));
Sequence(DiseaseConditionsSubmenu(rockKind));
ListDefs([.. diseasesBefore, lungRot, scaria]);
var lungDefOf = typeof(HediffDef).Assembly.GetType("RimWorld.BodyPartDefOf")!;
lungDefOf.GetField("Lung")!.SetValue(null, lung);
var wolfKind = Kind("Wolf", Part(leg), Part(lung));
wolfKind.race.Animal = true;
var lungHumanKind = Kind("LungHuman", Part(lung));
lungHumanKind.race.Humanlike = true;
var dryadKind = Kind("Dryad", Part(leg), Part(lung));
dryadKind.race.Animal = true;
dryadKind.race.Dryad = true;
dryadKind.race.hediffGiverSets = [new HediffGiverSetDef { defName = "DryadGivers", hediffGivers = [new HediffGiver { hediff = legFlu }] }];
var fishKind = Kind("Fish", Part(lung));
var immuneKind = Kind("Immune", Part(lung));
immuneKind.race.Animal = true;
immuneKind.race.isImmuneToInfections = true;
var mechLungKind = Kind("MechLung", Part(lung));
mechLungKind.race.Animal = true;
mechLungKind.race.IsFlesh = false;
DefDatabase<ThingDef>.AllDefsListForReading.AddRange([wolfKind, lungHumanKind, dryadKind, fishKind, immuneKind, mechLungKind]);
hediffDefOf.GetField("ScariaInfection")!.SetValue(null, scaria);
hediffDefOf.GetField("LungRot")!.SetValue(null, lungRot);

Check("the rot stink's way to the rot of the lungs (round 4): brought to a kind of flesh with a lung — an animal or a humanlike, a dryad alike; refused, with no reason, to a kind without a lung, neither animal nor humanlike, immune to infections, or without flesh", YesNo(
    Applies(lungRot, wolfKind), Applies(lungRot, lungHumanKind), Applies(lungRot, dryadKind),
    !Applies(lungRot, dogKind), !Applies(lungRot, fishKind), !Applies(lungRot, immuneKind), !Applies(lungRot, mechLungKind),
    !Report(lungRot, dogKind).Accepted, Report(lungRot, dogKind).Reason is null or ""), "True/True/True/True/True/True/True/True/True");
string LungNotice(ThingDef kind, HediffDef disease)
{
    var rules = DiseaseRulesSubmenu(kind);
    var conditions = DiseaseConditionsSubmenu(kind);
    var i = rules.Item2.IndexOf(disease);
    var j = conditions.Item2.IndexOf(disease);
    return $"{(rules.Item1[i] is GrayFloatMenuOption ? "gray" : "white")}/{(rules.Item3[i](kind) is null ? "-" : "!")}/{(conditions.Item1[j] is GrayFloatMenuOption ? "gray" : "white")}/{(conditions.Item3[j](kind) is null ? "-" : "!")}";
}
Check("in the rules' and the conditions' submenus: the rot of the lungs and the scaria infection are white, without a notice, for the kind with a lung; the rot is gray, with the notice of the disease at the rule and the condition alike, for the kind without one", YesNo(
    LungNotice(wolfKind, lungRot) == "white/-/white/-", LungNotice(wolfKind, scaria) == "white/-/white/-", LungNotice(dogKind, lungRot) == "gray/!/gray/!",
    LungNotice(dogKind, scaria) == "white/-/white/-"), "True/True/True/True");
// The fix of round 4 (the review of 01.01.2027): the race's immunity to infections. The game asks it of three ways
// alike — the chance to contract a disease is 0 (ImmunityHandler.DiseaseContractChanceFactor): the infection of a wound
// never comes (HediffComp_Infecter.CheckMakeInfection), the rot stink's gas is refused (GasUtility.PawnGasEffectsTickInterval),
// the disease incidents never apply their disease (IncidentWorker_Disease.ApplyToPawns — the animal worker's own too);
// and asks nothing of it of the toxic buildup (ToxicUtility.DoPawnToxicDamage) and of the givers of the kind's sets
// (HediffGiver.TryApply). A kind of flesh — an animal with a lung, a giver's disease at its set —, the race marked immune.
immuneKind.race.hediffGiverSets = [new HediffGiverSetDef { defName = "ImmuneGivers", hediffGivers = [new HediffGiver { hediff = legFlu }] }];
Check("a kind of flesh whose race is immune to infections (the fix of round 4): the ways the game closes by the flag — the infection of a wound by both names, the rot of the lungs, the disease incidents — are closed, with no reason named, gray in both submenus with the notice of the disease; the ways that ask nothing of the flag — the toxic buildup and the givers of the kind's sets — are open, white without a notice", YesNo(
    !Applies(anInfection, immuneKind), !Applies(scaria, immuneKind), !Applies(lungRot, immuneKind), !Applies(catFlu, immuneKind),
    !Report(anInfection, immuneKind).Accepted, Report(anInfection, immuneKind).Reason is null or "",
    Applies(toxicBuildup, immuneKind), Applies(legFlu, immuneKind),
    LungNotice(immuneKind, anInfection) == "gray/!/gray/!", LungNotice(immuneKind, scaria) == "gray/!/gray/!", LungNotice(immuneKind, lungRot) == "gray/!/gray/!", LungNotice(immuneKind, catFlu) == "gray/!/gray/!",
    LungNotice(immuneKind, toxicBuildup) == "white/-/white/-", LungNotice(immuneKind, legFlu) == "white/-/white/-"), "True/True/True/True/True/True/True/True/True/True/True/True/True/True");
bool Unimmune()
{
    immuneKind.race.isImmuneToInfections = false;
    return true;
}
Check("the same kind of flesh without the mark of immunity (the fix of round 4): the infection of a wound by both names, the rot of the lungs and the disease incidents are open — white, without a notice —, and the toxic buildup and the givers' way as before", YesNo(
    Unimmune() && Applies(anInfection, immuneKind) && Applies(scaria, immuneKind) && Applies(lungRot, immuneKind) && Applies(catFlu, immuneKind),
    LungNotice(immuneKind, anInfection) == "white/-/white/-", LungNotice(immuneKind, catFlu) == "white/-/white/-", LungNotice(immuneKind, lungRot) == "white/-/white/-",
    Applies(toxicBuildup, immuneKind) && Applies(legFlu, immuneKind)), "True/True/True/True/True");
bool Undryad()
{
    dryadKind.race.Dryad = false;
    return true;
}
Check("a dryad (round 4): an animal kind the game marks as a dryad is never a victim of the disease incidents — the incident's way is closed to it while the giver's way and the common ways stay open, and the notice of the disease stands at its rule and condition; the same kind without the mark is a victim", YesNo(
    !Applies(catFlu, dryadKind), Applies(legFlu, dryadKind), Applies(lungRot, dryadKind),
    new DiseasePriorityRule { disease = catFlu }.GetKindWarning(dryadKind) == diseaseTip, new DiseaseCondition { disease = catFlu }.GetKindWarning(dryadKind) == diseaseTip,
    Sequence(DiseaseRulesSubmenu(dryadKind)).Contains("(Cat flu)"), Undryad() && Applies(catFlu, dryadKind) && !Applies(humanFlu, dryadKind)
    && new DiseasePriorityRule { disease = catFlu }.GetKindWarning(dryadKind) is null), "True/True/True/True/True/True/True");
Check("the second name of the wound's infection (round 4): with the stand-in's ScariaInfection given, the disease of that name is brought to every kind of flesh — an animal, a humanlike, a kind without a lung — and to none without flesh", YesNo(
    Applies(scaria, dogKind), Applies(scaria, humanKind), Applies(scaria, birdKind), !Applies(scaria, mechKind)), "True/True/True/True");
Check("the old form of a rule and a condition — by one hediff that is a disease; the menus and the presets no longer bring it, a save of the earlier versions keeps it (round 4): the notice of the disease where no way brings the disease to the kind, for «has» and «has not» alike — the very notice of the disease's own rule and condition; none where a way brings it, without a kind, without a hediff, or at an injury", YesNo(
    new HediffPriorityRule { hediff = rot }.GetKindWarning(dogKind) == diseaseTip, new HediffPriorityRule { has = false, hediff = rot }.GetKindWarning(dogKind) == diseaseTip,
    new HediffCondition { hediff = rot }.GetKindWarning(dogKind) == diseaseTip, new HediffCondition { has = false, hediff = rot }.GetKindWarning(dogKind) == diseaseTip,
    new HediffPriorityRule { hediff = rot }.GetKindWarning(dogKind) == new DiseasePriorityRule { disease = rot }.GetKindWarning(dogKind),
    new HediffCondition { hediff = rot }.GetKindWarning(dogKind) == new DiseaseCondition { disease = rot }.GetKindWarning(dogKind),
    new HediffPriorityRule { hediff = rot }.GetKindWarning(dogKind) != implantTip,
    new HediffPriorityRule { hediff = catFlu }.GetKindWarning(dogKind) is null, new HediffCondition { hediff = catFlu }.GetKindWarning(dogKind) is null,
    new HediffPriorityRule { hediff = rot }.GetKindWarning(null!) is null, new HediffCondition { hediff = rot }.GetKindWarning(null!) is null,
    new HediffPriorityRule().GetKindWarning(dogKind) is null, new HediffCondition().GetKindWarning(dogKind) is null,
    new HediffPriorityRule { hediff = cut }.GetKindWarning(dogKind) is null, new HediffCondition { hediff = cut }.GetKindWarning(dogKind) is null), "True/True/True/True/True/True/True/True/True/True/True/True/True/True/True");
DefDatabase<ThingDef>.AllDefsListForReading.RemoveAll(kind => kind == wolfKind || kind == lungHumanKind || kind == dryadKind || kind == fishKind || kind == immuneKind || kind == mechLungKind);
ListDefs();
Sequence(DiseaseRulesSubmenu(rockKind));
Sequence(DiseaseConditionsSubmenu(rockKind));
// The paste of the rule by a disease the game brings to no animal of the kind — as the paste of the implant rule.
var byRotRule = new DiseasePriorityRule { disease = rot };
byRotPreset.Paste(RuleBucket.AdultMale, [byRotRule], dogKind);
Check("a paste of the rule by a disease no way brings into the kind's list does, and the pasted rule carries the notice of the disease", YesNo(
    string.Join(", ", byRotPreset.Get(RuleBucket.AdultMale).Select(Show)) == "disease:has:Rot", byRotRule.GetKindWarning(dogKind) == diseaseTip), "True/True");
ListDefs(diseasesBefore);
lungDefOf.GetField("Lung")!.SetValue(null, null);
hediffDefOf.GetField("LungRot")!.SetValue(null, null);
hediffDefOf.GetField("ScariaInfection")!.SetValue(null, null);
Find.WindowStack.Windows.Clear();
DefDatabase<IncidentDef>.AllDefsListForReading.Clear();
dogKind.race.hediffGiverSets = null;
DefDatabase<ThingDef>.AllDefsListForReading.RemoveAll(kind => kind == mechKind || kind == bugKind);
hediffDefOf.GetField("WoundInfection")!.SetValue(null, null);
hediffDefOf.GetField("ScariaInfection")!.SetValue(null, null);
hediffDefOf.GetField("ToxicBuildup")!.SetValue(null, null);
Find.WindowStack.Windows.Clear();
ASMMod.Settings = null;

// The mod's way of a disease — Vanilla Genetics Expanded (ASM-0162): the age component the mod's static constructors
// add to the comps of the races of its hybrids, paragons and failed hybrids, and the four diseases it applies to a
// pawn of such a kind after years of life, asking nothing of the kind's immunity to infections; the mod's three other
// hediffs with the mark of a sick thought — no way of the mod to them. «Спека 2b: подменю болезней» of
// Specs/impossible-items.md, «Строка правила — болезнь, которой у вида не бывает» and «Подменю болезней» of
// Specs/kind-settings.md, «Условие — болезнь, которой у вида не бывает» and «Подменю болезней особых списков» of
// Specs/special-rules.md.
var muscleNecrosis = Def("GR_MuscleNecrosis", "muscle necrosis", sick: true);
var animalTuberculosis = Def("GR_AnimalTuberculosis", "animal tuberculosis", sick: true);
var animalAbasia = Def("GR_AnimalAbasia", "animal abasia", sick: true);
var sargSyndrome = Def("GR_SargSyndrome", "sarg syndrome", sick: true);
var modToxicDamage = Def("GR_ToxicDamage", "toxic damage", sick: true);
var modHairballDamage = Def("GR_HairballDamage", "hairball damage", sick: true);
var modKamikaze = Def("GR_Kamikaze", "kamikaze", sick: true);
var modDiseases = new[] { muscleNecrosis, animalTuberculosis, animalAbasia, sargSyndrome };
var modDefs = new[] { muscleNecrosis, animalTuberculosis, animalAbasia, sargSyndrome, modToxicDamage, modHairballDamage, modKamikaze };
// The menu keeps its list of defs until the first of them is gone from the database: an emptied database drops it, the
// next ask of either menu builds it anew — with the mod's defs among the former ones.
ListDefs();
Sequence(DiseaseRulesSubmenu(rockKind));
Sequence(DiseaseConditionsSubmenu(rockKind));

// A plain animal — of flesh, without the component — stands in the database from here on: the probe's verdict asks
// of such kinds, and the one without the mod asks of this one with the four defs missing.
var plainKind = Kind("Plain", Part(leg));
plainKind.race.Animal = true;
DefDatabase<ThingDef>.AllDefsListForReading.Add(plainKind);

// The first line of the mod's debug action «Log disease paths» — its verdict — read without the log (the log adds
// the tag of the helper before it; the scenario compares the line with the tag): the action's
// lines come from one method of the mod's assembly, the log writes them one by one. The probe of the run scenario
// with the mod (Checks/lua/disease-mod-path.lua) compares this line whole; here it is compared in the world of this
// harness, with the game's own name of the control's def.
string GetProbeVerdict() =>
    ((string[])typeof(ASMMod).Assembly.GetType("ASM.HediffApplicabilityDebugActions")!
        .GetMethod("GetLines", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, null)!)[0];

// With no mod's def and no kind with the component — the database as without the mod — the verdict is the line the
// scenario expects without the mod.
Check("the probe of the run scenario, the database as without the mod: its verdict line is the line the scenario expects without the mod — no def, no kind with the component, no hybrid, every flesh animal with the four missing",
    GetProbeVerdict(), "disease paths: verdict defs 0 | kinds False | mech True | hybrid False | plain True");
ListDefs([.. diseasesBefore, .. modDefs]);

// The kinds: the race of a hybrid carries the mod's component among its comps — the full name of the class compared
// as a string, the mod's assembly is not referenced (the stand-in's double of the class stands for it); an immune
// hybrid — the component and the game's mark of immunity to infections; a plain animal; a fleshless hybrid — the mod
// gives its mechanical ones no age component; a kind with a component of another class.
var hybridKind = Kind("Hybrid", Part(leg));
hybridKind.race.Animal = true;
hybridKind.comps.Add(new CompProperties { compClass = typeof(GeneticRim.CompApplyAgeDiseases) });
var immuneHybridKind = Kind("ImmuneHybrid", Part(leg));
immuneHybridKind.race.Animal = true;
immuneHybridKind.race.isImmuneToInfections = true;
immuneHybridKind.comps.Add(new CompProperties { compClass = typeof(GeneticRim.CompApplyAgeDiseases) });
var mechHybridKind = Kind("MechHybrid", Part(leg));
mechHybridKind.race.IsFlesh = false;
mechHybridKind.tradeTags = ["AnimalGeneticMechanoid"];
var otherCompKind = Kind("OtherComp", Part(leg));
otherCompKind.comps.Add(new CompProperties { compClass = typeof(IncidentWorker_DiseaseAnimal) });
DefDatabase<ThingDef>.AllDefsListForReading.AddRange([hybridKind, immuneHybridKind, mechHybridKind, otherCompKind]);

Check("the mod's way — the four diseases of the age component are applicable to the hybrid kind, each refused with no reason named; none of them to the plain animal, the fleshless hybrid, the humanlike kind, the def without a race", YesNo(
    Applies(muscleNecrosis, hybridKind), Applies(animalTuberculosis, hybridKind), Applies(animalAbasia, hybridKind), Applies(sargSyndrome, hybridKind),
    Report(muscleNecrosis, hybridKind).Accepted, Report(muscleNecrosis, hybridKind).Reason is null or "",
    !Applies(muscleNecrosis, plainKind), !Applies(animalTuberculosis, plainKind), !Applies(animalAbasia, plainKind), !Applies(sargSyndrome, plainKind),
    !Applies(muscleNecrosis, mechHybridKind), !Applies(animalTuberculosis, mechHybridKind), !Applies(animalAbasia, mechHybridKind), !Applies(sargSyndrome, mechHybridKind),
    !Applies(muscleNecrosis, humanKind), !Applies(animalTuberculosis, humanKind), !Applies(animalAbasia, humanKind), !Applies(sargSyndrome, humanKind),
    !Applies(muscleNecrosis, rockKind), !Applies(animalTuberculosis, rockKind), !Applies(animalAbasia, rockKind), !Applies(sargSyndrome, rockKind)),
    "True/True/True/True/True/True/True/True/True/True/True/True/True/True/True/True/True/True/True/True/True/True");
Check("the rules' submenu for the hybrid kind: the mod's four first, white, the rest gray below — by label", Sequence(DiseaseRulesSubmenu(hybridKind)),
    "Animal abasia Animal tuberculosis Muscle necrosis Sarg syndrome (Cat flu) (Giver plague) (Hairball damage) (Human flu) (Infection) (Kamikaze) (Leg flu) (Rot) (Toxic buildup) (Toxic damage)");
Check("the conditions' submenu reads the same", Sequence(DiseaseConditionsSubmenu(hybridKind)),
    "Animal abasia Animal tuberculosis Muscle necrosis Sarg syndrome (Cat flu) (Giver plague) (Hairball damage) (Human flu) (Infection) (Kamikaze) (Leg flu) (Rot) (Toxic buildup) (Toxic damage)");
string ModNotice(ThingDef kind, HediffDef disease)
{
    var rules = DiseaseRulesSubmenu(kind);
    var conditions = DiseaseConditionsSubmenu(kind);
    var i = rules.Item2.IndexOf(disease);
    var j = conditions.Item2.IndexOf(disease);
    return $"{(rules.Item1[i] is GrayFloatMenuOption ? "gray" : "white")}/{(rules.Item3[i](kind) is null ? "-" : "!")}/{(conditions.Item1[j] is GrayFloatMenuOption ? "gray" : "white")}/{(conditions.Item3[j](kind) is null ? "-" : "!")}";
}
Check("in the submenus the four are white, without a notice, at the hybrid kind; gray, with the notice of the disease at the rule and the condition alike, at the plain kind", YesNo(
    ModNotice(hybridKind, muscleNecrosis) == "white/-/white/-", ModNotice(hybridKind, animalTuberculosis) == "white/-/white/-", ModNotice(hybridKind, animalAbasia) == "white/-/white/-", ModNotice(hybridKind, sargSyndrome) == "white/-/white/-",
    ModNotice(plainKind, muscleNecrosis) == "gray/!/gray/!", ModNotice(plainKind, animalTuberculosis) == "gray/!/gray/!", ModNotice(plainKind, animalAbasia) == "gray/!/gray/!", ModNotice(plainKind, sargSyndrome) == "gray/!/gray/!"), "True/True/True/True/True/True/True/True");
Check("the old form of a rule and a condition by one of the four — the form a save of the earlier versions keeps: no notice where the mod's way is open, the notice of the disease where it is not, «has» and «has not» alike", YesNo(
    new HediffPriorityRule { hediff = muscleNecrosis }.GetKindWarning(hybridKind) is null, new HediffPriorityRule { hediff = animalTuberculosis }.GetKindWarning(hybridKind) is null, new HediffPriorityRule { hediff = animalAbasia }.GetKindWarning(hybridKind) is null, new HediffPriorityRule { hediff = sargSyndrome }.GetKindWarning(hybridKind) is null,
    new HediffCondition { hediff = muscleNecrosis }.GetKindWarning(hybridKind) is null, new HediffCondition { hediff = animalTuberculosis }.GetKindWarning(hybridKind) is null, new HediffCondition { hediff = animalAbasia }.GetKindWarning(hybridKind) is null, new HediffCondition { hediff = sargSyndrome }.GetKindWarning(hybridKind) is null,
    new HediffPriorityRule { hediff = muscleNecrosis }.GetKindWarning(plainKind) == diseaseTip, new HediffPriorityRule { hediff = animalTuberculosis }.GetKindWarning(plainKind) == diseaseTip, new HediffPriorityRule { hediff = animalAbasia }.GetKindWarning(plainKind) == diseaseTip, new HediffPriorityRule { hediff = sargSyndrome }.GetKindWarning(plainKind) == diseaseTip,
    new HediffCondition { hediff = muscleNecrosis }.GetKindWarning(plainKind) == diseaseTip, new HediffCondition { hediff = animalTuberculosis }.GetKindWarning(plainKind) == diseaseTip, new HediffCondition { hediff = animalAbasia }.GetKindWarning(plainKind) == diseaseTip, new HediffCondition { hediff = sargSyndrome }.GetKindWarning(plainKind) == diseaseTip,
    new HediffPriorityRule { has = false, hediff = muscleNecrosis }.GetKindWarning(plainKind) == diseaseTip, new HediffPriorityRule { has = false, hediff = sargSyndrome }.GetKindWarning(plainKind) == diseaseTip), "True/True/True/True/True/True/True/True/True/True/True/True/True/True/True/True/True/True");
Check("the component and the game's mark of immunity to infections together: the four stay white, without a notice — the mod's way asks nothing of the immunity", YesNo(
    ModNotice(immuneHybridKind, muscleNecrosis) == "white/-/white/-", ModNotice(immuneHybridKind, animalTuberculosis) == "white/-/white/-", ModNotice(immuneHybridKind, animalAbasia) == "white/-/white/-", ModNotice(immuneHybridKind, sargSyndrome) == "white/-/white/-"), "True/True/True/True");
Check("the mod's three other hediffs with the mark of a sick thought — no way of the mod to them: gray at the hybrid kind and at the plain kind alike", YesNo(
    !Applies(modToxicDamage, hybridKind), !Applies(modHairballDamage, hybridKind), !Applies(modKamikaze, hybridKind),
    !Applies(modToxicDamage, plainKind), !Applies(modHairballDamage, plainKind), !Applies(modKamikaze, plainKind)), "True/True/True/True/True/True");
Check("a kind with a component of another class: the four gray, with the notice — the mod is known by its class's name, not by a component at all", YesNo(
    ModNotice(otherCompKind, muscleNecrosis) == "gray/!/gray/!", ModNotice(otherCompKind, animalTuberculosis) == "gray/!/gray/!", ModNotice(otherCompKind, animalAbasia) == "gray/!/gray/!", ModNotice(otherCompKind, sargSyndrome) == "gray/!/gray/!"), "True/True/True/True");
var allGray = "(Animal abasia) (Animal tuberculosis) (Cat flu) (Giver plague) (Hairball damage) (Human flu) (Infection) (Kamikaze) (Leg flu) (Muscle necrosis) (Rot) (Sarg syndrome) (Toxic buildup) (Toxic damage)";
Check("a kind without the mod's component — plain, humanlike, fleshless: all gray in both submenus, by label", YesNo(
    Sequence(DiseaseRulesSubmenu(plainKind)) == allGray, Sequence(DiseaseConditionsSubmenu(plainKind)) == allGray,
    Sequence(DiseaseRulesSubmenu(humanKind)) == allGray, Sequence(DiseaseConditionsSubmenu(humanKind)) == allGray,
    Sequence(DiseaseRulesSubmenu(mechHybridKind)) == allGray, Sequence(DiseaseConditionsSubmenu(mechHybridKind)) == allGray), "True/True/True/True/True/True");
// The same probe with the mod's defs and the kinds of this section in the database: the four defs found; the hybrid
// and the immune hybrid with the component — the four without a notice and the flu refused at both —; the plain animal,
// the fleshless hybrid and the kind with a component of another class — the four refused; the verdict is the line the
// scenario expects with the mod. A control's name the game does not have, or a verdict asked of one kind only, would
// not stand here.
Check("the probe of the run scenario with the mod's defs: its verdict line is the line the scenario expects with the mod — four defs, a kind with the component, no mechanical hybrid with it, the four accepted and the flu refused at every such kind, the four refused at every flesh animal without the component",
    GetProbeVerdict(), "disease paths: verdict defs 4 | kinds True | mech True | hybrid True | plain True");
if (showImpossibleItemsField is not null)
{
    var modSettings = ASMMod.Settings;

    try
    {
        var settings = new ASMSettings();
        showImpossibleItemsField.SetValue(settings, false);
        ASMMod.Settings = settings;
        Check("the box unticked: the hybrid kind's submenus hold the four of the mod alone — the mod's way is the kind's only one", YesNo(
            Sequence(DiseaseRulesSubmenu(hybridKind)) == "Animal abasia Animal tuberculosis Muscle necrosis Sarg syndrome",
            Sequence(DiseaseConditionsSubmenu(hybridKind)) == "Animal abasia Animal tuberculosis Muscle necrosis Sarg syndrome"), "True/True");
        var hybridRuleOptions = new List<FloatMenuOption>();
        new HediffRuleOptionsSource().AddRuleOptions(hybridRuleOptions, RuleBucket.AdultMale, hybridKind, _ => { });
        var hybridConditionOptions = new List<FloatMenuOption>();
        source.AddRuleOptions(hybridConditionOptions, SpecialListKind.Protect, hybridKind, _ => { });
        var plainRuleOptions = new List<FloatMenuOption>();
        new HediffRuleOptionsSource().AddRuleOptions(plainRuleOptions, RuleBucket.AdultMale, plainKind, _ => { });
        var plainConditionOptions = new List<FloatMenuOption>();
        source.AddRuleOptions(plainConditionOptions, SpecialListKind.Protect, plainKind, _ => { });
        var mechRuleOptions = new List<FloatMenuOption>();
        new HediffRuleOptionsSource().AddRuleOptions(mechRuleOptions, RuleBucket.AdultMale, mechHybridKind, _ => { });
        var mechConditionOptions = new List<FloatMenuOption>();
        source.AddRuleOptions(mechConditionOptions, SpecialListKind.Protect, mechHybridKind, _ => { });
        Check("the box unticked, a kind the mod's way brings a disease to: the «Disease...» item in both menus, «any disease» on its place as always; a kind no way brings a disease to — plain or fleshless: the item gone, «any disease» in its place", YesNo(
            Labels(hybridRuleOptions).Contains(ASMKeys.CondAddDisease), Labels(hybridConditionOptions).Contains(ASMKeys.CondAddDisease),
            Labels(hybridRuleOptions).Contains(ASMKeys.CondGeneralAnyDisease), Labels(hybridConditionOptions).Contains(ASMKeys.CondGeneralAnyDisease),
            !Labels(plainRuleOptions).Contains(ASMKeys.CondAddDisease), !Labels(plainConditionOptions).Contains(ASMKeys.CondAddDisease),
            Labels(plainRuleOptions).Contains(ASMKeys.CondGeneralAnyDisease), Labels(plainConditionOptions).Contains(ASMKeys.CondGeneralAnyDisease),
            !Labels(mechRuleOptions).Contains(ASMKeys.CondAddDisease), Labels(mechRuleOptions).Contains(ASMKeys.CondGeneralAnyDisease),
            ImpossibleItemsHelper.IsDiseaseSubmenuOffered(hybridKind), !ImpossibleItemsHelper.IsDiseaseSubmenuOffered(plainKind)), "True/True/True/True/True/True/True/True/True/True/True/True");
        Check("the notice of the row stands whatever the box: none at the hybrid kind, the disease's at the plain kind", YesNo(
            new DiseasePriorityRule { disease = muscleNecrosis }.GetKindWarning(hybridKind) is null,
            new DiseaseCondition { disease = muscleNecrosis }.GetKindWarning(hybridKind) is null,
            new DiseasePriorityRule { disease = muscleNecrosis }.GetKindWarning(plainKind) == diseaseTip,
            new DiseaseCondition { disease = muscleNecrosis }.GetKindWarning(plainKind) == diseaseTip), "True/True/True/True");
    }
    finally
    {
        ASMMod.Settings = modSettings;
    }
}
DefDatabase<ThingDef>.AllDefsListForReading.RemoveAll(kind => kind == hybridKind || kind == immuneHybridKind || kind == plainKind || kind == mechHybridKind || kind == otherCompKind);
ListDefs();
Sequence(DiseaseRulesSubmenu(rockKind));
Sequence(DiseaseConditionsSubmenu(rockKind));
Find.WindowStack.Windows.Clear();

DefDatabase<RecipeDef>.AllDefsListForReading.Clear();
dogKind.recipes = null;
birdKind.recipes = null;
DefDatabase<ThingDef>.AllDefsListForReading.RemoveAll(kind => kind == dogKind || kind == birdKind || kind == humanKind || kind == rockKind || kind == beetleKind);
ListDefs(pegLeg, joywire);
Find.WindowStack.Windows.Clear();

CheckNoErrors("without an error in the log");
Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

// A source that claims defs for an integration's own rules.
class Claiming(params HediffDef[] defs) : IRuleDefsSource
{
    public IEnumerable<HediffDef> Defs => defs;
}

// A source that claims defs for an integration's own conditions.
class ClaimingConditions(params HediffDef[] defs) : IConditionDefsSource
{
    public IEnumerable<HediffDef> Defs => defs;
}
