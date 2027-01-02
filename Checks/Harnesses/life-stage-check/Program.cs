// The rule and the condition by a life stage of the kind, on the real mod assembly outside the game, by the names of
// the rules of the specs. «Ступени вида, которые выбираются» (Specs/kind-settings.md): what the helper reads from the
// kind's def. «Пункт «Ступень жизни...» меню добавления» and «... меню условий» (kind-settings, special-rules): the
// entry of both add menus and the submenu of the kind's stages. «Строка правила по ступени жизни»: matching, the
// bucket lists, the label and its click, the copy, the duplicate, and the cull order — the engine's own ranking.
// «Ступень жизни — вид без ступени»: the notice, the answers the menu, the preset and the paste ask. «Условие по
// ступени жизни»: the fixed age group, the sex, the rule by the condition. «Дубликат ступени жизни», «Замыкание
// ступеней жизни» and «Ступень жизни, которой у вида нет» (Specs/validation-rules.md, «Спека 12»): the messages of
// the group, a rule of another group under an exhausting one, and every list of the rule kinds against the animals
// themselves — with the kind and without. The preset, file and load forms of both (Specs/presets.md,
// save-compatibility.md).
// The game's assembly is a stand-in (asm-stub): the helper of the stages is internal, so it is asked by reflection, as
// the training closure asks its own helper; no language data outside the game — the stand-in's Translate gives the key
// with its arguments in brackets.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Reflection;
using System.Runtime.CompilerServices;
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

// The registrations the game runs from the static constructors: the sources and the V2 converters of both families.
RuntimeHelpers.RunClassConstructor(typeof(KindPrioritySettingsRegistration).TypeHandle);
RuntimeHelpers.RunClassConstructor(typeof(SpecialSettingsRegistration).TypeHandle);

// The stages of the game's animals and the extra two of the dragons; the same defs serve several kinds, as in the game.
var baby = GenDefDatabase.Register(new LifeStageDef { defName = "AnimalBaby", label = "baby" });
var juvenile = GenDefDatabase.Register(new LifeStageDef { defName = "AnimalJuvenile", label = "juvenile" });
var adult = GenDefDatabase.Register(new LifeStageDef { defName = "AnimalAdult", label = "adult", reproductive = true });
var elder = GenDefDatabase.Register(new LifeStageDef { defName = "AnimalElder", label = "elder", reproductive = true });
var ancient = GenDefDatabase.Register(new LifeStageDef { defName = "AnimalAncient", label = "ancient", reproductive = true });
var old = GenDefDatabase.Register(new LifeStageDef { defName = "AnimalOld", label = "old" });
var sterileAdult = GenDefDatabase.Register(new LifeStageDef { defName = "InsectAdult", label = "insect adult" });

List<LifeStageAge> Ages(params (LifeStageDef def, float minAge)[] stages) =>
    [.. stages.Select(stage => new LifeStageAge { def = stage.def, minAge = stage.minAge })];

// dragon: the five stages of Dragons Descent; cow: the game's three; insect: three stages, none reproductive;
// eldster: the game's three and a sterile one of its own past the adult; doubled: the adult stage twice in the list.
var dragon = GenDefDatabase.Register(new ThingDef { defName = "Dragon", label = "dragon", race = new RaceProperties { hasGenders = true, lifeStageAges = Ages((baby, 0), (juvenile, 10), (adult, 30), (elder, 700), (ancient, 1400)) } });
var cow = GenDefDatabase.Register(new ThingDef { defName = "Cow", label = "cow", race = new RaceProperties { hasGenders = true, lifeStageAges = Ages((baby, 0), (juvenile, 10), (adult, 30)) } });
var insect = GenDefDatabase.Register(new ThingDef { defName = "Insect", label = "insect", race = new RaceProperties { hasGenders = true, lifeStageAges = Ages((baby, 0), (juvenile, 10), (sterileAdult, 30)) } });
var eldster = GenDefDatabase.Register(new ThingDef { defName = "Eldster", label = "eldster", race = new RaceProperties { hasGenders = true, lifeStageAges = Ages((baby, 0), (juvenile, 10), (adult, 30), (old, 700)) } });
var doubled = GenDefDatabase.Register(new ThingDef { defName = "Doubled", label = "doubled", race = new RaceProperties { hasGenders = true, lifeStageAges = Ages((baby, 0), (adult, 30), (adult, 40)) } });
var bare = new ThingDef { defName = "Bare", label = "bare" };

// The helper of the stages is internal: asked by reflection, as the training closure asks its own.
var mod = typeof(BasePriorityRule).Assembly;
var helperType = mod.GetType("ASM.KindLifeStageHelper", true)!;
const BindingFlags StaticPublic = BindingFlags.Public | BindingFlags.Static;
var isSelectable = helperType.GetMethod("IsSelectableStage", StaticPublic)!;
var isStageOfKind = helperType.GetMethod("IsStageOfKind", StaticPublic)!;

IReadOnlyList<LifeStageDef> Selectable(ThingDef? kind) => (IReadOnlyList<LifeStageDef>)helperType.GetMethod("GetSelectableStages", StaticPublic)!.Invoke(null, [kind])!;
string Names(ThingDef? kind) => string.Join(", ", Selectable(kind).Select(stage => stage.defName));

Pawn Animal(ThingDef kind, LifeStageDef stage, float years) =>
    new() { def = kind, ageTracker = new Pawn_AgeTracker { CurLifeStage = stage, AgeBiologicalTicks = (long)(years * GenDate.TicksPerYear) } };

var animals5 = new[] { Animal(dragon, baby, 1), Animal(dragon, juvenile, 12), Animal(dragon, adult, 100), Animal(dragon, elder, 800), Animal(dragon, ancient, 1500) };
var cowAnimals = new[] { Animal(cow, baby, 1), Animal(cow, juvenile, 12), Animal(cow, adult, 100) };
var eldsterAnimals = new[] { Animal(eldster, baby, 1), Animal(eldster, juvenile, 12), Animal(eldster, adult, 100), Animal(eldster, old, 800) };

Console.WriteLine("--- Ступени вида, которые выбираются");
const string selectableName = "Ступени вида, которые выбираются";
Check(selectableName, Names(dragon), "AnimalAdult, AnimalElder, AnimalAncient");
Check(selectableName, $"{Names(cow)} | {Names(insect)} | {Names(null)} | {Names(bare)}", " |  |  | ");
Check(selectableName, $"{Names(eldster)} | {Selectable(eldster)[1].reproductive}", "AnimalAdult, AnimalOld | False");
Check(selectableName, Names(doubled), "AnimalAdult");
var withNullEntry = new ThingDef { defName = "NullEntry", race = new RaceProperties { lifeStageAges = [new LifeStageAge { def = null! }, new LifeStageAge { def = adult }] } };
Check(selectableName, Names(withNullEntry), "");
Check(selectableName, $"{isSelectable.Invoke(null, [dragon, adult])} {isSelectable.Invoke(null, [dragon, baby])} {isSelectable.Invoke(null, [dragon, null!])} {isSelectable.Invoke(null, [cow, adult])}",
    "True False False False");
Check(selectableName, $"{isStageOfKind.Invoke(null, [dragon, juvenile])} {isStageOfKind.Invoke(null, [cow, adult])} {isStageOfKind.Invoke(null, [cow, ancient])} {isStageOfKind.Invoke(null, [null!, ancient])}",
    "True True False False");

Console.WriteLine("--- Строка правила по ступени жизни");
const string rowName = "Строка правила по ступени жизни";

string Row(LifeStageDef stage, bool has)
{
    var rule = new LifeStagePriorityRule { stage = stage, has = has };
    return string.Join("", animals5.Select(animal => rule.Matches(animal) ? "Y" : "n"));
}

Check(rowName, $"{Row(adult, true)} {Row(adult, false)} {Row(elder, true)} {Row(elder, false)} {Row(ancient, true)} {Row(ancient, false)}",
    "nnYnn YYnYY nnnYn YYYnY nnnnY YYYYn");
Check(rowName, $"{new LifeStagePriorityRule { stage = adult }.Matches(null)} {new LifeStagePriorityRule { stage = adult, has = false }.Matches(null)}", "False True");

var everyBucket = KindPrioritySettings.GetBuckets(null);
string Suitability(BasePriorityRule rule) => string.Join(" ", everyBucket.Select(bucket => rule.IsSuitableFor(bucket) ? 1 : 0));
Check(rowName, $"{Suitability(new LifeStagePriorityRule { stage = adult })} | {Suitability(new LifeStagePriorityRule { stage = old })} | {Suitability(new LifeStagePriorityRule())}",
    "1 0 1 0 1 0 | 0 1 0 1 0 1 | 1 0 1 0 1 0");
Check(rowName, new LifeStagePriorityRule { stage = ancient }.Label, $"ASM.CondLifeStageIs[{ancient.LabelCap}]");
var flip = new LifeStagePriorityRule { stage = ancient };
flip.ChangeVariant();
Check(rowName, flip.Label, $"ASM.CondLifeStageNot[{ancient.LabelCap}]");
flip.ChangeVariant();
Check(rowName, flip.has && flip.Label == $"ASM.CondLifeStageIs[{ancient.LabelCap}]", true);
var original = new LifeStagePriorityRule { stage = elder, has = false };
var copy = (LifeStagePriorityRule)original.Clone();
Check(rowName, $"{copy.stage == elder} {copy.has} {!ReferenceEquals(copy, original)}", "True False True");
Check(rowName, $"{new LifeStagePriorityRule { stage = elder }.IsDuplicate(new LifeStagePriorityRule { stage = elder })} " +
    $"{new LifeStagePriorityRule { stage = elder }.IsDuplicate(new LifeStagePriorityRule { stage = elder, has = false })} " +
    $"{new LifeStagePriorityRule { stage = elder }.IsDuplicate(new LifeStagePriorityRule { stage = ancient })} " +
    $"{new LifeStagePriorityRule { stage = elder }.IsDuplicate(new TrainingPriorityRule())}", "True False False False");
Check(rowName, new LifeStagePriorityRule().HasNullDef, true);

// The cull order — the engine's own ranking, by reflection (rank-log-check does the same): the animals of one rank by
// their age, the rule's rank above every age.
var builderType = mod.GetType("ASM.SlaughterListBuilder", true)!;
var getRuleMatches = builderType.GetMethod("GetRuleMatches", BindingFlags.NonPublic | BindingFlags.Static)!;
var sortBucketMethod = builderType.GetMethod("SortBucket", BindingFlags.NonPublic | BindingFlags.Static)!;
var preferenceType = mod.GetType("ASM.SlaughterPreference", true)!;
var oldestFirst = Enum.Parse(preferenceType, Enum.GetNames(preferenceType).First(name => name.Contains("Oldest")));

string SortOrder(params BasePriorityRule[] rules)
{
    var pawns = animals5.ToList();
    var ranks = pawns.ToDictionary(pawn => pawn, pawn => ((int[], int))getRuleMatches.Invoke(null, [pawn, rules.ToList()])!);
    var signals = pawns.ToDictionary(pawn => pawn, _ => (0f, ""));
    sortBucketMethod.Invoke(null, [pawns, ranks, signals, oldestFirst, false]);
    return string.Join("", pawns.Select(pawn => Array.IndexOf(animals5, pawn)));
}

Check(rowName, SortOrder(new LifeStagePriorityRule { stage = ancient }), "32104");
Check(rowName, SortOrder(new LifeStagePriorityRule { stage = ancient, has = false }), "43210");
Check(rowName, SortOrder(new LifeStagePriorityRule { stage = adult }), "43102");

Console.WriteLine("--- Пункт «Ступень жизни...» меню добавления");
const string menuName = "Пункт «Ступень жизни...» меню добавления";
var source = new LifeStageRuleOptionsSource();

int EntryCount(RuleBucket bucket, ThingDef? kind)
{
    var options = new List<FloatMenuOption>();
    source.AddRuleOptions(options, bucket, kind!, _ => { });
    return options.Count;
}

Check(menuName, string.Join(" ", everyBucket.Select(bucket => $"{bucket}={EntryCount(bucket, dragon)}")),
    "AdultMale=1 YoungMale=0 AdultFemale=1 YoungFemale=0 AdultSexless=1 YoungSexless=0");
Check(menuName, string.Join(" ", everyBucket.Select(bucket => $"{bucket}={EntryCount(bucket, eldster)}")),
    "AdultMale=1 YoungMale=1 AdultFemale=1 YoungFemale=1 AdultSexless=1 YoungSexless=1");
Check(menuName, $"{EntryCount(RuleBucket.AdultMale, cow)} {EntryCount(RuleBucket.YoungFemale, cow)} {EntryCount(RuleBucket.AdultMale, insect)} {EntryCount(RuleBucket.AdultMale, null)}", "0 0 0 0");
Find.WindowStack.Windows.Clear();
var added = new List<BasePriorityRule>();
var menuOptions = new List<FloatMenuOption>();
source.AddRuleOptions(menuOptions, RuleBucket.AdultMale, dragon, added.Add);
menuOptions.Single().action();
var submenu = Find.WindowStack.Windows.OfType<FloatMenu>().Single();
Check(menuName, string.Join(", ", submenu.Options.Select(option => option.Label)), $"{adult.LabelCap}, {elder.LabelCap}, {ancient.LabelCap}");
submenu.Options[1].action();
Check(menuName, added.Single() is LifeStagePriorityRule { has: true } addedRule && addedRule.stage == elder, true);
Find.WindowStack.Windows.Clear();

Console.WriteLine("--- Ступень жизни — вид без ступени");
const string absentName = "Ступень жизни — вид без ступени";
var dragonAncient = new LifeStagePriorityRule { stage = ancient };
var dragonAncientNot = new LifeStagePriorityRule { stage = ancient, has = false };
Check(absentName, dragonAncient.GetKindWarning(dragon), null);
Check(absentName, $"{dragonAncient.GetKindWarning(cow)} | {dragonAncientNot.GetKindWarning(cow)}",
    $"ASM.LifeStageAbsentTip[{ancient.LabelCap}] | ASM.LifeStageAbsentTip[{ancient.LabelCap}]");
Check(absentName, $"{dragonAncient.WorksForKind(null)} {dragonAncient.WorksForKind(cow)} {dragonAncient.WorksForKind(dragon)}", "True False True");
Check(absentName, cowAnimals.All(animal => !dragonAncient.Matches(animal)) && cowAnimals.All(dragonAncientNot.Matches), true);
var cowAdultRule = new LifeStagePriorityRule { stage = adult };
var cowAdultNot = new LifeStagePriorityRule { stage = adult, has = false };
Check(absentName, cowAdultRule.GetKindWarning(cow), null);
Check(absentName, cowAdultRule.WorksForKind(cow), false);
Check(absentName, $"{cowAdultRule.Matches(cowAnimals[2])} {cowAnimals.Take(2).All(animal => cowAdultNot.Matches(animal))} {!cowAdultNot.Matches(cowAnimals[2])}",
    "True True True");

Console.WriteLine("--- Условие по ступени жизни");
const string conditionName = "Условие по ступени жизни";

string CondRow(LifeStageDef stage, bool has)
{
    var condition = new LifeStageCondition { stage = stage, has = has };
    return string.Join("", animals5.Select(animal => condition.Matches(animal) ? "Y" : "n"));
}

Check(conditionName, $"{CondRow(adult, true)} {CondRow(adult, false)} {CondRow(elder, true)} {CondRow(elder, false)} {CondRow(ancient, true)} {CondRow(ancient, false)}",
    "nnYnn YYnYY nnnYn YYYnY nnnnY YYYYn");
var condAncient = new LifeStageCondition { stage = ancient };
var condOld = new LifeStageCondition { stage = old };
Check(conditionName, $"{string.Join(",", condAncient.AgeScopes)} | {string.Join(",", condOld.AgeScopes)}", "Adult | Young");
Check(conditionName, string.Join(",", condAncient.GenderScopes), "Any,Male,Female");
Check(conditionName, $"{condAncient.ScopeTip} | {condOld.ScopeTip}",
    $"ASM.CondLifeStageAdultScopeTip[{ancient.LabelCap}] | ASM.CondLifeStageYoungScopeTip[{old.LabelCap}]");
Check(conditionName, $"{condAncient.IsProtectOnly} {condAncient.HasVariant}", "False True");
var condFlip = new LifeStageCondition { stage = elder };
Check(conditionName, condFlip.Label, $"ASM.CondLifeStageIs[{elder.LabelCap}]");
condFlip.ChangeVariant();
Check(conditionName, condFlip.Label, $"ASM.CondLifeStageNot[{elder.LabelCap}]");
Check(conditionName, $"{((LifeStageCondition)condFlip.Clone()).has} {!ReferenceEquals(condFlip.Clone(), condFlip)}", "False True");
var protectRule = ConditionSpecialRule.For(SpecialListKind.Protect, new LifeStageCondition { stage = ancient });
Check(conditionName, $"{protectRule.ageScope}/{protectRule.genderScope} keep={((ConditionProtectRule)protectRule).keepCount}", "Adult/Any keep=1");
var cullOfAncient = ConditionSpecialRule.For(SpecialListKind.ForceCull, new LifeStageCondition { stage = ancient });
Check(conditionName, $"{cullOfAncient.ageScope}/{cullOfAncient.genderScope}", "Adult/Any");
var fromPregnancy = new ConditionProtectRule { condition = new PregnancyCondition(), ageScope = AgeScope.Adult, genderScope = GenderScope.Female };
var replaced = fromPregnancy.WithConditions([new LifeStageCondition { stage = ancient }], dragon).Single();
Check(conditionName, $"{replaced.ageScope}/{replaced.genderScope}", "Adult/Female");
var withBoth = new ConditionProtectRule { condition = new LifeStageCondition { stage = ancient }, ageScope = AgeScope.Both, genderScope = GenderScope.Any };
Check(conditionName, $"{withBoth.FitScope(dragon)} {withBoth.ageScope}", "True Adult");
Check(conditionName, string.Join("", animals5.Select(animal => cullOfAncient.Matches(animal) ? "Y" : "n")), "nnnnY");
var cullOfOld = ConditionSpecialRule.For(SpecialListKind.ForceCull, new LifeStageCondition { stage = old });
Check(conditionName, $"{cullOfOld.ageScope} " + string.Join("", eldsterAnimals.Select(animal => cullOfOld.Matches(animal) ? "Y" : "n")), "Young nnnY");

Console.WriteLine("--- Пункт «Ступень жизни...» меню условий");
const string condMenuName = "Пункт «Ступень жизни...» меню условий";
var condSource = new LifeStageConditionOptionsSource();

int CondEntryCount(ThingDef? kind)
{
    var options = new List<FloatMenuOption>();
    condSource.AddConditionOptions(options, kind!, _ => { });
    return options.Count;
}

Check(condMenuName, $"{CondEntryCount(dragon)} {CondEntryCount(cow)} {CondEntryCount(null)}", "1 0 0");
Find.WindowStack.Windows.Clear();
var condAdded = new List<SpecialListCondition>();
var condOptions = new List<FloatMenuOption>();
condSource.AddConditionOptions(condOptions, dragon, condAdded.Add);
condOptions.Single().action();
var condSubmenu = Find.WindowStack.Windows.OfType<FloatMenu>().Single();
Check(condMenuName, string.Join(", ", condSubmenu.Options.Select(option => option.Label)), $"{adult.LabelCap}, {elder.LabelCap}, {ancient.LabelCap}");
condSubmenu.Options[2].action();
Check(condMenuName, condAdded.Single() is LifeStageCondition { has: true } addedCondition && addedCondition.stage == ancient, true);
Find.WindowStack.Windows.Clear();

// Through the tab's own menu: the entry stands in the add menu of both lists, the chosen stage adds the rule by
// condition with the stage's age group.
foreach (var listKind in new[] { SpecialListKind.Protect, SpecialListKind.ForceCull })
{
    Find.WindowStack.Windows.Clear();
    var rules = new List<ISpecialRule>();
    var tabOptions = new List<FloatMenuOption>();
    new ConditionSpecialRulesSource().AddRuleOptions(tabOptions, listKind, dragon, brought => rules.AddRange(brought));
    tabOptions.Single(option => option.Label == ASMKeys.CondAddLifeStage).action();
    var tabSubmenu = Find.WindowStack.Windows.OfType<FloatMenu>().Last();
    tabSubmenu.Options[2].action();
    var tabRule = (ConditionSpecialRule)rules.Single();
    Check(condMenuName, $"{listKind} {tabRule.GetType().Name} {tabRule.ageScope}/{tabRule.genderScope} {tabRule.condition is LifeStageCondition { has: true } lifeStage && lifeStage.stage == ancient}",
        $"{listKind} {(listKind == SpecialListKind.Protect ? nameof(ConditionProtectRule) : nameof(ConditionCullRule))} Adult/Any True");
    Find.WindowStack.Windows.Clear();
}

Console.WriteLine("--- Правило по ступени жизни: пресет, файл, загрузка");
const string presetName = "Правило по ступени жизни";
var ruleDto = new LifeStagePriorityRule { stage = ancient, has = false }.ToPreset();
Check(presetName, ruleDto is LifeStageRulePreset presetDto && presetDto.Has == false && presetDto.LifeStage == "AnimalAncient", true);
var ruleBack = (LifeStagePriorityRule)ruleDto.ToSetting();
Check(presetName, $"{ruleBack.has} {ruleBack.stage == ancient}", "False True");
Check(presetName, new LifeStagePriorityRule(new LifeStageRulePreset { Has = true, LifeStage = "NoSuchStage" }).HasNullDef, true);
var ruleConverter = new V2LifeStageRuleConverter();
var ruleFile = (V2LifeStageRulePreset)ruleConverter.ToFile(ruleDto);
Check(presetName, $"{ruleFile.Has} {ruleFile.LifeStage}", "False AnimalAncient");
var ruleFileBack = (LifeStageRulePreset)ruleConverter.ToModel(ruleFile);
Check(presetName, $"{ruleFileBack.Has} {ruleFileBack.LifeStage}", "False AnimalAncient");
Check(presetName, $"{RuleConverters.FileTypes().Contains(typeof(V2LifeStageRulePreset))} {RuleConverters.FileTypes().Contains(typeof(V2LifeStageConditionPreset))}", "True True");
var ruleFileText = PresetSerializer.SerializeContent(new V2PriorityListPreset { Rules = [ruleFile] });
Check(presetName, $"{ruleFileText.Contains("xsi:type=\"LifeStage\"")} {ruleFileText.Contains("<Has>false</Has>")} {ruleFileText.Contains("<LifeStage>AnimalAncient</LifeStage>")} {ruleFileText.Contains("LifeStageCondition")}",
    "True True True False");

PrioritySettingsPreset RulePreset(params LifeStageRulePreset[] entries)
{
    var preset = new PrioritySettingsPreset();

    foreach (var bucket in everyBucket)
    {
        preset.SetBucket(bucket, [.. entries]);
    }

    return preset;
}

string Kept(KindPrioritySettings settings) => string.Join(" ", everyBucket.Select(bucket => $"{bucket}={settings.Get(bucket).Count}"));
var adultAncientPreset = RulePreset(new LifeStageRulePreset { Has = true, LifeStage = "AnimalAdult" }, new LifeStageRulePreset { Has = true, LifeStage = "AnimalAncient" });
var withoutKind = new KindPrioritySettings();
withoutKind.FromPreset(adultAncientPreset);
Check(presetName, Kept(withoutKind), "AdultMale=2 YoungMale=0 AdultFemale=2 YoungFemale=0 AdultSexless=2 YoungSexless=0");
var withDragon = new KindPrioritySettings();
withDragon.FromPreset(adultAncientPreset, dragon);
Check(presetName, Kept(withDragon), "AdultMale=2 YoungMale=0 AdultFemale=2 YoungFemale=0 AdultSexless=0 YoungSexless=0");
var withCow = new KindPrioritySettings();
withCow.FromPreset(adultAncientPreset, cow);
Check(presetName, Kept(withCow), "AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0 AdultSexless=0 YoungSexless=0");
var oldPreset = RulePreset(new LifeStageRulePreset { Has = true, LifeStage = "AnimalOld" });
var withEldster = new KindPrioritySettings();
withEldster.FromPreset(oldPreset, eldster);
Check(presetName, Kept(withEldster), "AdultMale=0 YoungMale=1 AdultFemale=0 YoungFemale=1 AdultSexless=0 YoungSexless=0");
var pasted = new KindPrioritySettings();
pasted.Paste(RuleBucket.AdultFemale, [new LifeStagePriorityRule { stage = ancient }], cow);
Check(presetName, pasted.Get(RuleBucket.AdultFemale).Count, 0);
var dead = new PriorityRuleSet();
dead.Add(new LifeStagePriorityRule(new LifeStageRulePreset { Has = true, LifeStage = "Gone" }));
dead.AfterLoad();
var deadRules = (System.Collections.Generic.List<BasePriorityRule>?)typeof(PriorityRuleSet).GetField("rules", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(dead);
Check(presetName, deadRules!.Count, 0);

Console.WriteLine("--- Условие по ступени жизни: пресет, файл, загрузка");
var condDto = new LifeStageConditionPreset { Has = true, LifeStage = "AnimalAncient" };
var condBack = (LifeStageCondition)condDto.ToCondition();
Check(conditionName, $"{condBack.has} {condBack.stage == ancient}", "True True");
var condFile = (V2LifeStageConditionPreset)new V2LifeStageConditionConverter().ToFile(condDto);
Check(conditionName, $"{condFile.Has} {condFile.LifeStage}", "True AnimalAncient");
var protectFileText = PresetSerializer.SerializeContent(new V2ConditionProtectRulePreset { Condition = condFile, KeepCount = 1, AgeScope = "Adult", GenderScope = "Any" });
Check(conditionName, $"{protectFileText.Contains("xsi:type=\"LifeStageCondition\"")} {protectFileText.Contains("<LifeStage>AnimalAncient</LifeStage>")}", "True True");

SpecialRulesSet<ISpecialRule> CullSet(ThingDef? kind, string stage)
{
    var set = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
    set.FromPreset(new SpecialListPreset
    {
        List = SpecialListKind.ForceCull,
        Rules = [new ConditionCullRulePreset { Condition = new LifeStageConditionPreset { Has = true, LifeStage = stage }, AgeScope = AgeScope.Adult, GenderScope = GenderScope.Any }],
    }, kind);
    return set;
}

int SetCount(SpecialRulesSet<ISpecialRule> set) => ((System.Collections.Generic.List<ISpecialRule>?)typeof(SpecialRulesSet<ISpecialRule>).GetField("rules", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(set))!.Count;
Check(conditionName, $"{SetCount(CullSet(dragon, "AnimalAncient"))} {SetCount(CullSet(cow, "AnimalAncient"))} {SetCount(CullSet(null, "Gone"))}", "1 0 0");

Console.WriteLine("--- Дубликат ступени жизни");
const string dupName = "Дубликат ступени жизни";
const string closureName = "Замыкание ступеней жизни";
const string absentClosureName = "Ступень жизни, которой у вида нет";

LifeStagePriorityRule Has(LifeStageDef stage, bool has = true) => new() { stage = stage, has = has };

string Ref(BasePriorityRule rule, int number) => $"ASM.ValidationRuleRef[{rule.Label}, {number}]";
string Head(string message) => message.Split('\n')[0];

List<List<string>> ValidateKind(ThingDef? kind, params BasePriorityRule[] rules)
{
    var set = new PriorityRuleSet();

    foreach (var rule in rules)
    {
        set.Add(rule);
    }

    return set.Validate(kind);
}

string ProblemsLine(ThingDef? kind, params BasePriorityRule[] rules) =>
    string.Join(" | ", ValidateKind(kind, rules).Select((problems, index) => $"{index + 1}:" + (problems is { Count: > 0 } ? string.Join(",", problems.Select(Head).Distinct()) : "-")));

Check(dupName, ProblemsLine(null, Has(adult), Has(adult)), $"1:ASM.ValidationDuplicate[{Ref(Has(adult), 2)}] | 2:ASM.ValidationDuplicate[{Ref(Has(adult), 1)}]");
Check(dupName, ProblemsLine(null, Has(adult), Has(adult, false), Has(adult)), $"1:ASM.ValidationDuplicate[{Ref(Has(adult), 3)}] | 2:ASM.ValidationExhausts | 3:ASM.ValidationDuplicate[{Ref(Has(adult), 1)}]");

Console.WriteLine("--- Замыкание ступеней жизни");
Check(closureName, $"{ProblemsLine(null, Has(ancient))} {ProblemsLine(null, Has(ancient, false))}", "1:- 1:-");
Check(closureName, $"{ProblemsLine(null, Has(ancient), Has(ancient, false))} | {ProblemsLine(null, Has(ancient, false), Has(ancient))}",
    "1:- | 2:ASM.ValidationExhausts | 1:- | 2:ASM.ValidationExhausts");
Check(closureName, ProblemsLine(null, Has(ancient, false), Has(elder)), $"1:- | 2:ASM.ValidationRedundant[{Ref(Has(ancient, false), 1)}]");
Check(closureName, ProblemsLine(null, Has(adult), Has(elder), Has(ancient)), "1:- | 2:- | 3:-");
Check(closureName, ProblemsLine(dragon, Has(adult), Has(elder), Has(ancient)), "1:- | 2:- | 3:ASM.ValidationExhausts");
Check(closureName, ProblemsLine(dragon, Has(adult), Has(elder), Has(ancient), Has(ancient, false)),
    $"1:- | 2:- | 3:ASM.ValidationExhausts | 4:ASM.ValidationRedundant[{Ref(Has(adult), 1)}, {Ref(Has(elder), 2)}]");
Check(closureName, ProblemsLine(dragon, Has(ancient, false), Has(elder), Has(adult), Has(ancient)),
    $"1:- | 2:ASM.ValidationRedundant[{Ref(Has(ancient, false), 1)}] | 3:ASM.ValidationRedundant[{Ref(Has(ancient, false), 1)}] | 4:ASM.ValidationExhausts");
Check(closureName, ProblemsLine(dragon, Has(ancient, false), Has(ancient)), "1:- | 2:ASM.ValidationExhausts");
Check(closureName, ProblemsLine(dragon, Has(adult), Has(elder)), "1:- | 2:-");
Check(closureName, ProblemsLine(dragon, Has(adult, false), Has(elder, false), Has(ancient, false)),
    $"1:- | 2:ASM.ValidationExhausts | 3:ASM.ValidationRedundant[{Ref(Has(adult, false), 1)}, {Ref(Has(elder, false), 2)}]");
Check(closureName, ProblemsLine(dragon, Has(ancient, false), Has(adult, false), Has(elder)), $"1:- | 2:ASM.ValidationExhausts | 3:ASM.ValidationRedundant[{Ref(Has(ancient, false), 1)}]");
Check(closureName, ProblemsLine(cow, Has(adult)), "1:ASM.ValidationExhausts");

Console.WriteLine("--- Ступень жизни, которой у вида нет");
Check(absentClosureName, $"{ProblemsLine(dragon, Has(old))} {ProblemsLine(dragon, Has(old, false))}", "1:- 1:ASM.ValidationExhausts");
Check(absentClosureName, animals5.All(animal => !Has(old).Matches(animal)) && animals5.All(Has(old, false).Matches), true);
Check(absentClosureName, ProblemsLine(dragon, Has(adult), Has(adult, false), Has(old)), "1:- | 2:ASM.ValidationExhausts | 3:-");
Check(absentClosureName, $"{ProblemsLine(cow, Has(elder))} {ProblemsLine(cow, Has(ancient))}", "1:- 1:-");
Check(absentClosureName, cowAnimals.All(animal => !Has(elder).Matches(animal)) && cowAnimals.All(animal => !Has(ancient).Matches(animal)), true);
Check(absentClosureName, ProblemsLine(dragon, Has(ancient), Has(ancient, false), new ForeignStandInRule()), "1:- | 2:ASM.ValidationExhausts | 3:-");
Check(absentClosureName, string.Join(", ", animals5.Skip(2).Select(animal => Array.FindIndex(new BasePriorityRule[] { Has(ancient), Has(ancient, false), new ForeignStandInRule() }, rule => rule.Matches(animal)))), "1, 1, 0");

Console.WriteLine("--- Замыкание против перебора животных");
// Every list of 1–4 rules over the four stages and their negations, with the kind and without — the marks of the
// validator against the marks of the animals themselves: an animal of the universe the closure walks (the kind's
// stages of the rules' group, or — without a kind — the stages the rules name and one open stage).
var ruleKinds = new List<Func<BasePriorityRule>>();

foreach (var stage in (LifeStageDef[])[adult, elder, ancient, old])
{
    foreach (var has in new[] { true, false })
    {
        ruleKinds.Add(() => Has(stage, has));
    }
}

string MarksByValidator(ThingDef? kind, BasePriorityRule[] rules) => string.Join(", ", ValidateKind(kind, rules).Select(problems =>
{
    var messages = problems is { Count: > 0 } ? string.Join(",", problems) : "";
    return messages.Contains("ValidationExhausts") ? "E" : messages.Contains("ValidationRedundant") ? "R" : messages.Contains("ValidationDuplicate") ? "D" : "-";
}));

Pawn[] UniverseAnimals(ThingDef? kind, BasePriorityRule[] rules)
{
    var named = rules.OfType<LifeStagePriorityRule>().Where(rule => rule.stage != null).Select(rule => rule.stage!).Distinct().ToList();
    var ages = kind?.race?.lifeStageAges;
    List<LifeStageDef> universe;

    if (ages != null)
    {
        var defs = ages.Where(age => age.def != null).Select(age => age.def!).Distinct().ToList();
        var adult = named.Count > 0 && named.All(stage => stage.reproductive) ? true : named.Count > 0 && named.All(stage => !stage.reproductive) ? false : (bool?)null;
        var stages = (adult.HasValue ? defs.Where(def => def.reproductive == adult.GetValueOrDefault()) : defs).ToList();
        universe = stages.Count > 0 ? stages : defs;
    }
    else
    {
        universe = [.. named, new LifeStageDef()];
    }

    return universe.Select((stage, index) => Animal(dragon, stage, index)).ToArray();
}

string MarksByAnimals(ThingDef? kind, BasePriorityRule[] rules)
{
    var animals = UniverseAnimals(kind, rules);
    var count = rules.Length;
    var matchesAny = new bool[count];
    var comesFirst = new bool[count];
    var animalStaysAfter = new bool[count];

    foreach (var animal in animals)
    {
        var first = -1;

        for (var i = 0; i < count; i++)
        {
            if (!rules[i].Matches(animal))
            {
                continue;
            }

            matchesAny[i] = true;

            if (first < 0)
            {
                first = i;
            }
        }

        for (var i = 0; i < count; i++)
        {
            if (first < 0 || first > i)
            {
                animalStaysAfter[i] = true;
            }
        }

        if (first >= 0)
        {
            comesFirst[first] = true;
        }
    }

    return string.Join(", ", rules.Select((_, i) => !matchesAny[i] ? "-" : comesFirst[i] ? (animalStaysAfter[i] ? "-" : "E") : "R"));
}

int lists = 0;
int differences = 0;

void Compare(ThingDef? kind, BasePriorityRule[] rules)
{
    lists++;
    var byValidator = MarksByValidator(kind, rules).Split(", ");
    var byAnimals = MarksByAnimals(kind, rules).Split(", ");

    if (byValidator.Length == byAnimals.Length && byValidator.Zip(byAnimals).Any(pair => pair.First != "D" && pair.First != pair.Second) == false)
    {
        return;
    }

    differences++;

    if (differences <= 5)
    {
        Console.WriteLine($"  differs [{kind?.defName ?? "no kind"}] [{string.Join("; ", rules.Select(rule => rule.Label))}] — the validator says {string.Join(", ", byValidator)}, the animals {string.Join(", ", byAnimals)}");
    }
}

IEnumerable<BasePriorityRule[]> ListsOf(int length)
{
    var indexes = new int[length];

    while (true)
    {
        yield return [.. indexes.Select(i => ruleKinds[i]())];
        var next = length - 1;

        while (next >= 0 && ++indexes[next] == ruleKinds.Count) indexes[next--] = 0;

        if (next < 0) yield break;
    }
}

foreach (var kind in new ThingDef?[] { dragon, cow, null })
{
    for (var length = 1; length <= 4; length++)
    {
        foreach (var rules in ListsOf(length))
        {
            Compare(kind, rules);
        }
    }
}

Check(closureName, $"{lists} lists, {differences} differences", $"{lists} lists, 0 differences");
Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

// A rule of another group: the closure of one group tells nothing of it, and the exhausting pair above takes every
// animal of the kind before it.
sealed class ForeignStandInRule : BasePriorityRule
{
    public override string Label => "another group";

    public override BasePriorityRule Clone() => this;

    public override void ExposeData()
    {
    }

    public override BasePriorityRulePreset ToPreset() => throw new NotSupportedException();

    public override bool Matches(Pawn? p) => false;
}
