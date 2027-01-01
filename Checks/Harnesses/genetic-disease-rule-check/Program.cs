// The genetic disease rule of Vanilla Genetics Expanded and its condition of the special lists on the real mod assembly
// outside the game: the reader without a link to the mod (the kind's comps and the four diseases by defName, the mod off,
// a renamed disease), the add-rule and add-condition menus by kinds and buckets, the row's answers (label, matching,
// the notice of a kind without the component, click on the label), loading without the mod, the save and the preset
// forms, the validation group — by the names of the rules of the specs.
// The mod's part comes first with no disease in the database — the mod off — then the four diseases are listed.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:VgeStub=...]
using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using ASM;
using GeneticRim;
using Verse;

RuntimeHelpers.RunClassConstructor(typeof(KindPrioritySettingsRegistration).TypeHandle);
RuntimeHelpers.RunClassConstructor(typeof(SpecialSettingsRegistration).TypeHandle);

var checks = 0;
var failures = 0;

void Check(string rule, string name, bool ok, string fact = "")
{
    checks++;

    if (!ok)
    {
        failures++;
    }

    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {rule}: {name}{(ok ? "" : " — " + fact)}");
}

// The reader is asked through the rule: the helper itself is internal to the mod.
bool CanGet(ThingDef? kind) => new GeneticDiseasePriorityRule().WorksForKind(kind);
bool HasDisease(Pawn? pawn) => new GeneticDiseasePriorityRule().Matches(pawn);

// Kinds of the three cases: a hybrid of the mod — its def carries the mod's component; an animal of the game — no component
// of the mod; a mechanoid hybrid — another component of the mod, not the one that applies the diseases.
var hybrid = new ThingDef { defName = "HybridKind" };
hybrid.comps.Add(new CompProperties { compClass = typeof(CompApplyAgeDiseases) });
var cow = new ThingDef { defName = "CowKind" };
var mech = new ThingDef { defName = "MechHybridKind" };
mech.comps.Add(new CompProperties { compClass = typeof(OtherCompStub) });

HediffDef Disease(string defName, bool sick = true) => new() { defName = defName, makesSickThought = sick };

Pawn PawnWith(params HediffDef[] defs)
{
    var pawn = new Pawn();

    foreach (var def in defs)
    {
        pawn.health.hediffSet.hediffs.Add(new Hediff { def = def });
    }

    return pawn;
}

const string reader = "Читатель генетического заболевания";
const string menu = "Пункт «Генетическое заболевание» меню добавления";
const string row = "Строка правила по генетическому заболеванию";
const string condMenu = "Пункт «Генетическое заболевание» меню условий";
const string cond = "Условие по генетическому заболеванию";
var buckets = Enum.GetValues<RuleBucket>();

// The options the sources offer a kind, by label — the registration joined the sources to the registry.
List<string> RuleOptions(ThingDef? kind, RuleBucket bucket = RuleBucket.AdultMale)
{
    var options = new List<FloatMenuOption>();
    ServiceRegistry.GetServices<IRuleOptionsSource>().ToList().ForEach(source => source.AddRuleOptions(options, bucket, kind!, _ => { }));
    return [.. options.Select(option => option.Label.ToString())];
}

List<string> ConditionOptions(ThingDef? kind)
{
    var options = new List<FloatMenuOption>();
    ServiceRegistry.GetServices<IConditionOptionsSource>().ToList().ForEach(source => source.AddConditionOptions(options, kind!, _ => { }));
    return [.. options.Select(option => option.Label.ToString())];
}

int CountProblems(params BasePriorityRule[] rules)
{
    var settings = new KindPrioritySettings();

    foreach (var rule in rules)
    {
        settings.Add(RuleBucket.AdultMale, rule);
    }

    return settings.Validate(RuleBucket.AdultMale).Count(problems => problems is not null);
}

Console.WriteLine("--- the mod off: no disease in the database");
Check(reader, "without the mod's diseases no kind gets them — a kind with the component included",
    !CanGet(hybrid) && !CanGet(cow) && !CanGet(mech));
Check(reader, "without a kind the answer is true — nothing to notice", CanGet(null));
Check(menu, "without the mod the add-rule menu offers no «Genetic disease» item to any kind, any bucket",
    buckets.All(bucket => !RuleOptions(hybrid, bucket).Contains(ASMKeys.CondGeneralGeneticDisease) && !RuleOptions(cow, bucket).Contains(ASMKeys.CondGeneralGeneticDisease)));
Check(condMenu, "without the mod the add-condition menu offers no «Genetic disease» item to any kind",
    !ConditionOptions(hybrid).Contains(ASMKeys.CondGeneralGeneticDisease) && !ConditionOptions(cow).Contains(ASMKeys.CondGeneralGeneticDisease));
Check(row, "a rule of a save carries the notice without the mod, both variants",
    new GeneticDiseasePriorityRule { has = true }.GetKindWarning(hybrid) != null && new GeneticDiseasePriorityRule { has = false }.GetKindWarning(hybrid) != null);
var anySick = PawnWith(Disease("Flu"));
Check(row, "without the mod «has» matches no animal and «has not» every one",
    !new GeneticDiseasePriorityRule { has = true }.Matches(anySick) && new GeneticDiseasePriorityRule { has = false }.Matches(anySick));

Console.WriteLine("--- the mod on: the four diseases in the database");
var necrosis = Disease("GR_MuscleNecrosis");
var tuberculosis = Disease("GR_AnimalTuberculosis");
var abasia = Disease("GR_AnimalAbasia");
var sarg = Disease("GR_SargSyndrome");
DefDatabase<HediffDef>.AllDefsListForReading.AddRange([necrosis, tuberculosis, abasia, sarg]);

Check(reader, "a kind whose def carries the component gets the diseases; an animal of the game and a mechanoid hybrid do not",
    CanGet(hybrid) && !CanGet(cow) && !CanGet(mech));
var late = new ThingDef { defName = "LateKind" };
var askedBefore = CanGet(late);
late.comps.Add(new CompProperties { compClass = typeof(CompApplyAgeDiseases) });
Check(reader, "the kind is asked at every request: the component added after the first question is seen by the second",
    !askedBefore && CanGet(late));
Check(reader, "an animal with each of the four alone is diseased; with several; with none, with a foreign hediff, without hediffs, or null — not",
    HasDisease(PawnWith(necrosis)) && HasDisease(PawnWith(tuberculosis))
    && HasDisease(PawnWith(abasia)) && HasDisease(PawnWith(sarg))
    && HasDisease(PawnWith(Disease("Flu"), sarg))
    && !HasDisease(PawnWith(Disease("Flu"))) && !HasDisease(PawnWith(Disease("GR_GreaterScaria", sick: false)))
    && !HasDisease(PawnWith()) && !HasDisease(null));
Check(reader, "a renamed disease drops out of the list alone: a hediff under its former name is not a genetic disease",
    !HasDisease(PawnWith(Disease("GR_SargSyndromeOld"))));

Check(menu, "the source of the rule is registered once",
    ServiceRegistry.GetServices<IRuleOptionsSource>().OfType<GeneticDiseaseRuleOptionsSource>().Count() == 1);
Check(menu, "the add-rule menu of every bucket of a hybrid has the «Genetic disease» item",
    buckets.All(bucket => RuleOptions(hybrid, bucket).Contains(ASMKeys.CondGeneralGeneticDisease)));
Check(menu, "an animal of the game and a mechanoid hybrid get no item at all — in every bucket",
    buckets.All(bucket => !RuleOptions(cow, bucket).Contains(ASMKeys.CondGeneralGeneticDisease) && !RuleOptions(mech, bucket).Contains(ASMKeys.CondGeneralGeneticDisease)));
var added = new List<BasePriorityRule>();
var addedOptions = new List<FloatMenuOption>();
new GeneticDiseaseRuleOptionsSource().AddRuleOptions(addedOptions, RuleBucket.AdultMale, hybrid, added.Add);
addedOptions.Single().action();
Check(menu, "the item adds the «has» rule", added is [GeneticDiseasePriorityRule { has: true }]);
Check(menu, "the rule suits every bucket — the base answer, as every rule without a field",
    buckets.All(bucket => new GeneticDiseasePriorityRule().IsSuitableFor(bucket)));

Check(row, "a new rule is «has»; its label names the variant",
    new GeneticDiseasePriorityRule().has && new GeneticDiseasePriorityRule().Label == ASMKeys.CondGeneticDiseaseHas
    && new GeneticDiseasePriorityRule { has = false }.Label == ASMKeys.CondGeneticDiseaseMissing);
var rule = new GeneticDiseasePriorityRule { has = true };
rule.ChangeVariant();
Check(row, "a click on the label switches the variant", !rule.has);
rule.ChangeVariant();
Check(row, "«has» takes an animal with one of the four and one with several, and only them",
    rule.Matches(PawnWith(necrosis)) && rule.Matches(PawnWith(tuberculosis)) && rule.Matches(PawnWith(abasia)) && rule.Matches(PawnWith(sarg))
    && rule.Matches(PawnWith(Disease("Flu"), abasia)) && !rule.Matches(PawnWith(Disease("Flu"))) && !rule.Matches(PawnWith(Disease("GR_GreaterScaria", sick: false)))
    && !rule.Matches(PawnWith()) && !rule.Matches(null));
Check(row, "«has not» takes an animal without the four, whatever else it carries, and null too",
    new GeneticDiseasePriorityRule { has = false }.Matches(PawnWith(Disease("Flu"))) && new GeneticDiseasePriorityRule { has = false }.Matches(PawnWith())
    && !new GeneticDiseasePriorityRule { has = false }.Matches(PawnWith(sarg)));
Check(row, "a disease put there by anything — not the mod's component — is «has» too: the mod's setting is not read",
    new GeneticDiseasePriorityRule { has = true }.Matches(PawnWith(necrosis)));
Check(row, "the row of a hybrid carries no notice; the row of a kind without the component carries one, both variants",
    new GeneticDiseasePriorityRule().GetKindWarning(hybrid) == null && new GeneticDiseasePriorityRule { has = true }.GetKindWarning(cow) != null
    && new GeneticDiseasePriorityRule { has = false }.GetKindWarning(cow) != null && new GeneticDiseasePriorityRule().GetKindWarning(cow) == ASMKeys.GeneticDiseaseImpossibleTip);
Check(row, "the rule works for a hybrid, not for a kind without the component, and for no kind at all — nothing to notice",
    new GeneticDiseasePriorityRule().WorksForKind(hybrid) && !new GeneticDiseasePriorityRule().WorksForKind(cow) && new GeneticDiseasePriorityRule().WorksForKind(null));
Check(row, "the row asks for no field of its own", new GeneticDiseasePriorityRule().GetRowFieldWidth() == 0f);
Check(row, "a copy keeps its variant and is another rule",
    new GeneticDiseasePriorityRule { has = false }.Clone() is GeneticDiseasePriorityRule { has: false });

// Specs/kind-settings.md, «Копирование списка»; Specs/presets.md, «Правило, которого виду не бывает»
Check("Копирование списка", "a paste into a list of a hybrid brings the copy and into a list of a kind without the component brings nothing",
    Paste(new GeneticDiseasePriorityRule { has = false }, hybrid) is [GeneticDiseasePriorityRule { has: false }] && Paste(new GeneticDiseasePriorityRule(), cow).Count == 0);

List<BasePriorityRule> Paste(BasePriorityRule copied, ThingDef kind)
{
    var target = new KindPrioritySettings();
    target.Paste(RuleBucket.AdultMale, [copied], kind);
    return target.Get(RuleBucket.AdultMale);
}

Check("Правило, которого виду не бывает", "a preset brings the rule to a hybrid and to a list without a kind, not to a kind without the component",
    FromPreset(hybrid).Count == 1 && FromPreset(null).Count == 1 && FromPreset(cow).Count == 0);

List<BasePriorityRule> FromPreset(ThingDef? kind)
{
    var target = new KindPrioritySettings();
    target.FromPreset([new GeneticDiseaseRulePreset { Has = false }], RuleBucket.AdultMale, kind);
    return target.Get(RuleBucket.AdultMale);
}

// Specs/special-rules.md, «Пункт «Генетическое заболевание» меню условий», «Условие по генетическому заболеванию»
Check(condMenu, "the source of the condition is registered once",
    ServiceRegistry.GetServices<IConditionOptionsSource>().OfType<GeneticDiseaseConditionOptionsSource>().Count() == 1);
Check(condMenu, "the add-condition menu of a hybrid has the «Genetic disease» item; an animal of the game and a mechanoid hybrid get none at all",
    ConditionOptions(hybrid).Contains(ASMKeys.CondGeneralGeneticDisease) && !ConditionOptions(cow).Contains(ASMKeys.CondGeneralGeneticDisease)
    && !ConditionOptions(mech).Contains(ASMKeys.CondGeneralGeneticDisease));
var conditionsAdded = new List<SpecialListCondition>();
var conditionOptions = new List<FloatMenuOption>();
new GeneticDiseaseConditionOptionsSource().AddConditionOptions(conditionOptions, hybrid, conditionsAdded.Add);
conditionOptions.Single().action();
Check(condMenu, "the item adds the «has» condition", conditionsAdded is [GeneticDiseaseCondition { has: true }]);
var condition = new GeneticDiseaseCondition();
Check(cond, "a new condition is «has»; its label names the variant; a click switches it",
    condition.has && condition.Label == ASMKeys.CondGeneticDiseaseHas && new GeneticDiseaseCondition { has = false }.Label == ASMKeys.CondGeneticDiseaseMissing
    && ChangeVariant(condition) is { has: false });
condition = new GeneticDiseaseCondition();
Check(cond, "«has» takes an animal with one of the four and only them; «has not» the rest",
    condition.Matches(PawnWith(sarg)) && condition.Matches(PawnWith(Disease("Flu"), necrosis)) && !condition.Matches(PawnWith(Disease("Flu"))) && !condition.Matches(PawnWith()) && !condition.Matches(null)
    && new GeneticDiseaseCondition { has = false }.Matches(PawnWith(Disease("Flu"))) && !new GeneticDiseaseCondition { has = false }.Matches(PawnWith(abasia)));
Check(cond, "the condition takes every age and both sexes, has a variant, and goes to both lists — not the protection list alone",
    condition.AgeScopes.SequenceEqual(ConditionConstants.AnyAgeScope) && condition.GenderScopes.SequenceEqual(ConditionConstants.AnyGenderScope)
    && condition.HasVariant && !condition.IsProtectOnly);
Check(cond, "the condition of a hybrid carries no notice; of a kind without the component — one, both variants; the same text as the rule's",
    condition.GetKindWarning(hybrid) == null && new GeneticDiseaseCondition { has = true }.GetKindWarning(cow) == ASMKeys.GeneticDiseaseImpossibleTip
    && new GeneticDiseaseCondition { has = false }.GetKindWarning(cow) == ASMKeys.GeneticDiseaseImpossibleTip);
Check(cond, "a copy keeps its variant", new GeneticDiseaseCondition { has = false }.Clone() is GeneticDiseaseCondition { has: false });

GeneticDiseaseCondition ChangeVariant(GeneticDiseaseCondition target)
{
    target.ChangeVariant();
    return target;
}

// Specs/validation-rules.md, «Спека 12»
Console.WriteLine("--- the validation group of the genetic disease");
void Set(string rule, string name, int expected, params BasePriorityRule[] rules) =>
    Check(rule, name, CountProblems(rules) == expected, $"{CountProblems(rules)} problem(s), expected {expected}");
Set("Дубликат", "«has» twice: both are duplicates", 2, new GeneticDiseasePriorityRule(), new GeneticDiseasePriorityRule());
Set("Дубликат", "«has» and «has not» are no duplicate of each other — one problem, the closure's, not two", 1, new GeneticDiseasePriorityRule(), new GeneticDiseasePriorityRule { has = false });
Set("Дубликат", "a rule of another kind is no duplicate of it", 0, new GeneticDiseasePriorityRule(), new PregnancyPriorityRule());
Set("Закрытие „есть“ + „нет“", "«has» and «has not»: the second exhausts the axis", 1, new GeneticDiseasePriorityRule(), new GeneticDiseasePriorityRule { has = false });
Set("Закрытие „есть“ + „нет“", "«has not» and «has»: the second exhausts the axis too", 1, new GeneticDiseasePriorityRule { has = false }, new GeneticDiseasePriorityRule());
Set("Закрытие „есть“ + „нет“", "a third rule after the closed axis is redundant — and a duplicate of the first: three problem rows", 3, new GeneticDiseasePriorityRule(), new GeneticDiseasePriorityRule { has = false }, new GeneticDiseasePriorityRule());
Set("Закрытие „есть“ + „нет“", "a rule of another group in the list changes nothing", 1, new GeneticDiseasePriorityRule(), new PregnancyPriorityRule(), new GeneticDiseasePriorityRule { has = false });

// Specs/presets.md, «Имена в файле — константы формата», «Новые файловые типы этой ветки»
const string names = "Имена в файле — константы формата";
var converter = new V2GeneticDiseaseRuleConverter();
var file = (V2GeneticDiseaseRulePreset)converter.ToFile(new GeneticDiseaseRulePreset { Has = false });
var dto = (GeneticDiseaseRulePreset)converter.ToModel(file);
Check(names, "the converter takes the rule to the file model and back with its variant", !file.Has && !dto.Has && new GeneticDiseaseRulePreset().Has == false && ((V2GeneticDiseaseRulePreset)converter.ToFile(new GeneticDiseaseRulePreset())).Has == false);
Check(names, "the file type of the rule is «GeneticDisease», the root of its model is «GeneticDisease»",
    ((XmlTypeAttribute?)Attribute.GetCustomAttribute(typeof(V2GeneticDiseaseRulePreset), typeof(XmlTypeAttribute)))?.TypeName == "GeneticDisease"
    && ((XmlRootAttribute?)Attribute.GetCustomAttribute(typeof(GeneticDiseaseRulePreset), typeof(XmlRootAttribute)))?.ElementName == "GeneticDisease");
Check(names, "the file type of the condition is «GeneticDiseaseCondition», the root of its model is «GeneticDiseaseCondition»",
    ((XmlTypeAttribute?)Attribute.GetCustomAttribute(typeof(V2GeneticDiseaseConditionPreset), typeof(XmlTypeAttribute)))?.TypeName == "GeneticDiseaseCondition"
    && ((XmlRootAttribute?)Attribute.GetCustomAttribute(typeof(GeneticDiseaseConditionPreset), typeof(XmlRootAttribute)))?.ElementName == "GeneticDiseaseCondition");
var conditionConverter = new V2GeneticDiseaseConditionConverter();
var conditionFile = (V2GeneticDiseaseConditionPreset)conditionConverter.ToFile(new GeneticDiseaseConditionPreset { Has = false });
Check(names, "the converter of the condition takes it to the file model and back with its variant", !conditionFile.Has && !((GeneticDiseaseConditionPreset)conditionConverter.ToModel(conditionFile)).Has);
Check(names, "the converters are registered", RuleConverters.FileTypes().Contains(typeof(V2GeneticDiseaseRulePreset)) && RuleConverters.FileTypes().Contains(typeof(V2GeneticDiseaseConditionPreset)));

// Specs/save-compatibility.md, «Атрибут has генетического заболевания»
const string save = "Атрибут has генетического заболевания";
var toSave = new GeneticDiseasePriorityRule { has = false };
var saved = Scribe_Values.Save(() => toSave.ExposeData());
Check(save, "the rule is written with its one attribute «has»", Equals(saved["has"], false) && saved.Count == 1, string.Join(", ", saved.Keys));
var back = new GeneticDiseasePriorityRule { has = false };
Scribe_Values.Load(new Dictionary<string, object?> { ["has"] = true }, () => back.ExposeData());
Check(save, "a rule of a save with the attribute «has» is «has»", back.has);
back = new GeneticDiseasePriorityRule();
Scribe_Values.Load(saved, () => back.ExposeData());
Check(save, "a rule of a save with the attribute «has not» is «has not»", !back.has);
var conditionToSave = new GeneticDiseaseCondition { has = false };
var conditionSaved = Scribe_Values.Save(() => conditionToSave.ExposeData());
Check(save, "the condition is written with its one attribute «has»", Equals(conditionSaved["has"], false) && conditionSaved.Count == 1, string.Join(", ", conditionSaved.Keys));
var conditionBack = new GeneticDiseaseCondition { has = false };
Scribe_Values.Load(new Dictionary<string, object?> { ["has"] = true }, () => conditionBack.ExposeData());
Check(save, "a condition of a save with the attribute «has» is «has»", conditionBack.has);
// A save tree without the element, read into a fresh rule and condition: the stand-in's reader leaves a value whose label is absent to
// the field's own start - «has», the default the game's Scribe hands over too.
var gdTree = new System.Xml.XmlDocument();
gdTree.LoadXml("<li Class=\"ASM.GeneticDiseasePriorityRule\" />");
var gdTreeRule = new GeneticDiseasePriorityRule();
ScribeTree.Load(gdTree.DocumentElement!, () => gdTreeRule.ExposeData());
Check(save, "a fresh rule read from a save tree without the attribute is «has» — the field's own start, the Scribe default too", gdTreeRule.has);
gdTree.LoadXml("<li Class=\"ASM.GeneticDiseasePriorityRule\"><has>False</has></li>");
var gdTreeRule2 = new GeneticDiseasePriorityRule();
ScribeTree.Load(gdTree.DocumentElement!, () => gdTreeRule2.ExposeData());
Check(save, "a rule read from a save tree with the attribute «has not» is «has not»", !gdTreeRule2.has);
gdTree.LoadXml("<condition Class=\"ASM.GeneticDiseaseCondition\" />");
var gdTreeCondition = new GeneticDiseaseCondition();
ScribeTree.Load(gdTree.DocumentElement!, () => gdTreeCondition.ExposeData());
Check(save, "a fresh condition read from a save tree without the attribute is «has»", gdTreeCondition.has);
gdTree.LoadXml("<condition Class=\"ASM.GeneticDiseaseCondition\"><has>False</has></condition>");
var gdTreeCondition2 = new GeneticDiseaseCondition();
ScribeTree.Load(gdTree.DocumentElement!, () => gdTreeCondition2.ExposeData());
Check(save, "a condition read from a save tree with the attribute «has not» is «has not»", !gdTreeCondition2.has);
conditionBack = new GeneticDiseaseCondition();
Scribe_Values.Load(conditionSaved, () => conditionBack.ExposeData());
Check(save, "a condition of a save with the attribute «has not» is «has not»", !conditionBack.has);

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

// Another component of the mod — the one of the mechanoid hybrids: not the one that applies the diseases.
class OtherCompStub : ThingComp
{
}
