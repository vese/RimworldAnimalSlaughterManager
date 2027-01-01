// The hybrid quality of Vanilla Genetics Expanded on the real mod assembly outside the game, against the stand-in of the
// mod (GeneticRim.CompHybrid): the reader of the comp, the rule of the priority lists and the condition of the special
// lists — the add menus, the row's answers, matching in both directions on every grade, the validation group, the save
// and the preset forms — and the engine's list under the rule, by the names of the rules of the specs. The mod is off
// in this process as in a game without it: every kind and animal gets the comp from this harness alone.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:VgeStub=...]
using System.Xml.Serialization;
using System.Xml;
using ASM;
using GeneticRim;
using RimWorld;
using Verse;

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

const string menu = "Пункт «Качество гибрида» меню добавления";
const string row = "Строка правила по качеству гибрида";
const string notice = "Строка правила — вид без качества гибрида";
const string menuCondition = "Пункт «Качество гибрида» меню условий";
const string condition = "Условие по качеству гибрида";
const string preset = "Правило по качеству гибрида в пресете";
const string save = "Правило и условие по качеству гибрида";

QualityCategory[] all = Enum.GetValues<QualityCategory>();
QualityCategory[] levels = HybridQualityPriorityRule.Levels;


// The reader is the mod's internal helper: reached by its name, as the mod's own code reaches it.
var helper = typeof(HybridQualityPriorityRule).Assembly.GetType("ASM.HybridQualityHelper")!;
var isKindMethod = helper.GetMethod("IsHybridQualityKind")!;
var tryQualityMethod = helper.GetMethod("TryGetQuality")!;

bool IsKind(ThingDef? kind) => (bool)isKindMethod.Invoke(null, [kind])!;

bool TryQuality(Pawn? pawn, out QualityCategory quality)
{
    var args = new object?[] { pawn, null };
    bool found = (bool)tryQualityMethod.Invoke(null, args)!;
    quality = args[1] is QualityCategory value ? value : default;
    return found;
}

// The kinds of the mod — a hybrid with sexes, a mecha hybrid without them — and the animals of the game and of other mods.
ThingDef Hybrid(string name, bool sexless = false) => new()
{
    defName = name,
    race = new RaceProperties { hasGenders = !sexless, lifeStageAges = [new LifeStageAge { def = new LifeStageDef { reproductive = true } }] },
    comps = [new CompProperties { compClass = typeof(CompHybrid) }],
};

PawnRelationDefOf.Bond = new PawnRelationDef { defName = "Bond", label = "bond" };
var wolfbear = Hybrid("GR_Wolfbear");
var mechabear = Hybrid("GR_Mechabear", sexless: true);
var cow = new ThingDef { defName = "Cow", race = new RaceProperties { hasGenders = true } };
var fleshling = new ThingDef { defName = "GR_Fleshling", race = new RaceProperties { hasGenders = false } };

// A comp whose class shares the short name of the mod's one, in another namespace.
var namesake = new ThingDef { defName = "Namesake", comps = [new CompProperties { compClass = typeof(OtherNamespace.CompHybrid) }] };

int nextId = 1;

Pawn Animal(ThingDef kind, QualityCategory? quality, Gender gender = Gender.Female, float years = 2f, ThingComp? other = null)
{
    var pawn = new Pawn { def = kind, LabelShort = "a" + nextId, gender = gender, thingIDNumber = nextId++ };
    pawn.ageTracker.AgeBiologicalTicks = (long)(years * GenDate.TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = true;

    if (quality != null)
    {
        pawn.comps.Add(new CompHybrid { quality = quality.Value });
    }

    if (other != null)
    {
        pawn.comps.Add(other);
    }

    return pawn;
}

// Specs/kind-settings.md, «Пункт «Качество гибрида» меню добавления» — the reader of the comp
Check(menu, "a kind with the mod's comp has the hybrid quality, by the class's full name", IsKind(wolfbear) && IsKind(mechabear));
Check(menu, "a kind of the game or another mod has none: no entry is offered to it", !IsKind(cow) && !IsKind(fleshling));
Check(menu, "a class that shares the short name in another namespace is not the mod's comp", !IsKind(namesake));
Check(menu, "no kind: none", !IsKind(null));

var ruleSource = new HybridQualityRuleOptionsSource();
List<string> RuleEntries(RuleBucket bucket, ThingDef? kind)
{
    List<FloatMenuOption> options = [];
    ruleSource.AddRuleOptions(options, bucket, kind!, _ => { });
    return options.Select(option => option.Label).ToList();
}

const string entry = "ASM.CondGeneralHybridQuality";
var buckets = Enum.GetValues<RuleBucket>();
Check(menu, "the hybrid's buckets — the four of a kind with sexes — all offer the entry", buckets.All(bucket => RuleEntries(bucket, wolfbear).SequenceEqual([entry])), string.Join(" | ", buckets.Select(bucket => $"{bucket}={string.Join(",", RuleEntries(bucket, wolfbear))}")));
Check(menu, "a kind without sexes: the two buckets of such a kind offer the entry", RuleEntries(RuleBucket.AdultSexless, mechabear).SequenceEqual([entry]) && RuleEntries(RuleBucket.YoungSexless, mechabear).SequenceEqual([entry]));
Check(menu, "a kind of the game or another mod: no entry at all, in no bucket", buckets.All(bucket => RuleEntries(bucket, cow).Count == 0) && buckets.All(bucket => RuleEntries(bucket, fleshling).Count == 0));
Check(menu, "no kind: the entry — the rule works for every kind that has the quality", buckets.All(bucket => RuleEntries(bucket, null).SequenceEqual([entry])));
BasePriorityRule? addedRule = null;
List<FloatMenuOption> wolfbearMenu = [];
ruleSource.AddRuleOptions(wolfbearMenu, RuleBucket.AdultFemale, wolfbear, r => addedRule = r);
wolfbearMenu[0].action();
Check(menu, "the entry adds the rule «not below normal»", addedRule is HybridQualityPriorityRule { above: true, quality: QualityCategory.Normal });

// Specs/kind-settings.md, «Строка правила по качеству гибрида»
Check(row, "the levels offered are the six grades of the game from Poor to Legendary; Awful is not among them", levels.SequenceEqual([QualityCategory.Poor, QualityCategory.Normal, QualityCategory.Good, QualityCategory.Excellent, QualityCategory.Masterwork, QualityCategory.Legendary]) && !levels.Contains(QualityCategory.Awful));
Check(row, "the new rule is «not below normal»", new HybridQualityPriorityRule() is { above: true, quality: QualityCategory.Normal });

int mismatches = 0;

foreach (var animalQuality in all)
{
    foreach (var level in levels)
    {
        var pawn = Animal(wolfbear, animalQuality);
        var above = new HybridQualityPriorityRule { above = true, quality = level };
        var below = new HybridQualityPriorityRule { above = false, quality = level };

        if (above.Matches(pawn) != (animalQuality >= level) || below.Matches(pawn) != (animalQuality < level))
        {
            mismatches++;
        }

        // The two directions of one level divide every animal without a gap.
        if (above.Matches(pawn) == below.Matches(pawn))
        {
            mismatches++;
        }
    }
}

Check(row, "for all seven grades of the animal × six levels × two directions: «not below» is the level or higher, «below» is lower; the two directions of one level divide all without a gap", mismatches == 0, $"{mismatches} mismatches");

var awful = Animal(wolfbear, QualityCategory.Awful);
Check(row, "«not below Poor» takes every grade but Awful; «below Poor» takes Awful alone",
    all.Count(q => new HybridQualityPriorityRule { quality = QualityCategory.Poor }.Matches(Animal(wolfbear, q))) == 6 && !new HybridQualityPriorityRule { quality = QualityCategory.Poor }.Matches(awful)
    && new HybridQualityPriorityRule { above = false, quality = QualityCategory.Poor }.Matches(awful) && all.Count(q => new HybridQualityPriorityRule { above = false, quality = QualityCategory.Poor }.Matches(Animal(wolfbear, q))) == 1);
Check(row, "«below Legendary» takes every grade but Legendary — six; «not below Legendary» takes Legendary alone",
    all.Count(q => new HybridQualityPriorityRule { above = false, quality = QualityCategory.Legendary }.Matches(Animal(wolfbear, q))) == 6
    && all.Count(q => new HybridQualityPriorityRule { quality = QualityCategory.Legendary }.Matches(Animal(wolfbear, q))) == 1);
Check(row, "the animal read back: the quality of its comp, whatever the kind", TryQuality(Animal(cow, QualityCategory.Good), out var read) && read == QualityCategory.Good && TryQuality(Animal(mechabear, QualityCategory.Masterwork, Gender.None), out read) && read == QualityCategory.Masterwork);
Check(row, "an animal without the comp matches neither direction", !new HybridQualityPriorityRule().Matches(Animal(wolfbear, null)) && !new HybridQualityPriorityRule { above = false }.Matches(Animal(wolfbear, null)) && !new HybridQualityPriorityRule().Matches(null) && !new HybridQualityPriorityRule().Matches(Animal(cow, null)));

// A comp of the class that shares the short name, a value outside the enumeration: no quality, no exception.
var namesakePawn = new Pawn { def = wolfbear, LabelShort = "n", thingIDNumber = nextId++ };
namesakePawn.comps.Add(new OtherNamespace.CompHybrid());
var undefined = Animal(wolfbear, null);
undefined.comps.Add(new CompHybrid { quality = (QualityCategory)99 });
Check(row, "a comp that shares the short name in another namespace, or a value outside the enumeration: neither direction, no exception",
    !TryQuality(namesakePawn, out _) && !new HybridQualityPriorityRule().Matches(namesakePawn)
    && !TryQuality(undefined, out _) && !new HybridQualityPriorityRule { above = false }.Matches(undefined));

var switched = new HybridQualityPriorityRule { quality = QualityCategory.Good };
switched.ChangeVariant();
Check(row, "a click on the label switches the direction and keeps the level", switched is { above: false, quality: QualityCategory.Good });
Check(row, "the label names the direction with the label of the level: the key of the direction and the game's label of the grade",
    new HybridQualityPriorityRule { quality = QualityCategory.Masterwork }.Label.Contains("ASM.CondHybridQualityAbove") && new HybridQualityPriorityRule { quality = QualityCategory.Masterwork }.Label.Contains("Masterwork")
    && new HybridQualityPriorityRule { above = false, quality = QualityCategory.Good }.Label.Contains("ASM.CondHybridQualityBelow") && new HybridQualityPriorityRule { above = false, quality = QualityCategory.Good }.Label.Contains("Good"),
    new HybridQualityPriorityRule { quality = QualityCategory.Masterwork }.Label);
Check(row, "the clone is the same rule; the field of the row is the level button", new HybridQualityPriorityRule { above = false, quality = QualityCategory.Good }.Clone() is HybridQualityPriorityRule { above: false, quality: QualityCategory.Good } && new HybridQualityPriorityRule().GetRowFieldWidth() == HybridQualityPriorityRule.RowFieldWidth && HybridQualityPriorityRule.RowFieldWidth > 0f);
Check(row, "a level outside the list comes to the lowest one", HybridQualityPriorityRule.NormalizeLevel(QualityCategory.Awful) == QualityCategory.Poor && HybridQualityPriorityRule.NormalizeLevel(QualityCategory.Good) == QualityCategory.Good);

// Specs/kind-settings.md, «Строка правила — вид без качества гибрида»
Check(notice, "the rule works for a kind with the comp and for no kind; for a kind without it — no", new HybridQualityPriorityRule().WorksForKind(wolfbear) && new HybridQualityPriorityRule().WorksForKind(null) && !new HybridQualityPriorityRule().WorksForKind(cow));
Check(notice, "the notice of a kind without the quality, in both directions; none for a kind with it", new HybridQualityPriorityRule().GetKindWarning(cow) == "ASM.HybridQualityImpossibleTip" && new HybridQualityPriorityRule { above = false }.GetKindWarning(cow) == "ASM.HybridQualityImpossibleTip" && new HybridQualityPriorityRule().GetKindWarning(wolfbear) == null && new HybridQualityPriorityRule().GetKindWarning(null) == null);
Check(notice, "a preset applied to a list brings the rule to a hybrid and not to a kind without the comp", PresetRules(wolfbear).Count == 1 && PresetRules(cow).Count == 0, $"{PresetRules(wolfbear).Count}/{PresetRules(cow).Count}");

List<string> PresetRules(ThingDef? kind)
{
    var target = new KindPrioritySettings();
    target.FromPreset([new HybridQualityRulePreset()], RuleBucket.AdultMale, kind);
    return [.. target.Get(RuleBucket.AdultMale).Select(entry => entry.GetType().Name)];
}

// Specs/special-rules.md, «Пункт «Качество гибрида» меню условий»
var conditionSource = new HybridQualityConditionOptionsSource();
List<string> ConditionEntries(ThingDef? kind)
{
    List<FloatMenuOption> options = [];
    conditionSource.AddConditionOptions(options, kind!, _ => { });
    return options.Select(option => option.Label).ToList();
}

Check(menuCondition, "a kind with the comp is offered the entry — the same common name as the rule's", ConditionEntries(wolfbear).SequenceEqual([entry]) && ConditionEntries(mechabear).SequenceEqual([entry]));
Check(menuCondition, "a kind of the game or another mod: no entry at all; no kind: the entry", ConditionEntries(cow).Count == 0 && ConditionEntries(fleshling).Count == 0 && ConditionEntries(null).SequenceEqual([entry]));
SpecialListCondition? addedCondition = null;
List<FloatMenuOption> conditionMenu = [];
conditionSource.AddConditionOptions(conditionMenu, wolfbear, c => addedCondition = c);
conditionMenu[0].action();
Check(menuCondition, "the entry adds the condition «not below normal»", addedCondition is HybridQualityCondition { above: true, quality: QualityCategory.Normal });

// Specs/special-rules.md, «Условие по качеству гибрида»
mismatches = 0;

foreach (var animalQuality in all)
{
    foreach (var level in HybridQualityCondition.Levels)
    {
        var pawn = Animal(wolfbear, animalQuality);
        var above = new HybridQualityCondition { above = true, quality = level };
        var below = new HybridQualityCondition { above = false, quality = level };

        if (above.Matches(pawn) != (animalQuality >= level) || below.Matches(pawn) != (animalQuality < level) || above.Matches(pawn) == below.Matches(pawn))
        {
            mismatches++;
        }
    }
}

Check(condition, "for all seven grades of the animal × six levels × two directions the condition matches as the rule does, and the two directions divide all without a gap", mismatches == 0, $"{mismatches} mismatches");
Check(condition, "an animal without the comp — the mod is off — matches neither direction; a kind without the quality gets the notice", !new HybridQualityCondition().Matches(Animal(cow, null)) && !new HybridQualityCondition { above = false }.Matches(Animal(wolfbear, null)) && new HybridQualityCondition().GetKindWarning(cow) == "ASM.HybridQualityImpossibleTip" && new HybridQualityCondition().GetKindWarning(wolfbear) == null && new HybridQualityCondition().WorksForKind(null) && !new HybridQualityCondition().WorksForKind(cow));
var switchedCondition = new HybridQualityCondition { quality = QualityCategory.Good };
switchedCondition.ChangeVariant();
Check(condition, "a click on the label switches the direction and keeps the level; the label names both; the clone is the same", switchedCondition is { above: false, quality: QualityCategory.Good } && new HybridQualityCondition { quality = QualityCategory.Good }.Label.Contains("ASM.CondHybridQualityAbove") && new HybridQualityCondition { quality = QualityCategory.Good }.Label.Contains("Good") && new HybridQualityCondition { above = false }.Clone() is HybridQualityCondition { above: false });
Check(condition, "the condition takes every age group and both sexes, and goes to the force-cull list too", new HybridQualityCondition().AgeScopes.Count > 1 && new HybridQualityCondition().GenderScopes.Count > 1 && new HybridQualityCondition().HasVariant && !new HybridQualityCondition().IsProtectOnly && new HybridQualityCondition().GetRowFieldWidth() == HybridQualityCondition.RowFieldWidth);
var protect = new ConditionProtectRule { condition = new HybridQualityCondition() };
var cull = new ConditionCullRule { condition = new HybridQualityCondition() };
Check(condition, "a rule of the condition in the protection and in the force-cull; at a kind without sexes the rule has the single «any» sex — no button of sex, as every condition; at a kind with sexes — the whole choice", protect.condition is HybridQualityCondition && cull.condition is HybridQualityCondition && protect.GenderScopesFor(mechabear).Count == 1 && protect.GenderScopesFor(wolfbear).Count > 1, $"{protect.GenderScopesFor(mechabear).Count}/{protect.GenderScopesFor(wolfbear).Count}");
Check(condition, "the preset model of the condition gives the condition back: «not below normal», or its own level", new HybridQualityConditionPreset().ToCondition() is HybridQualityCondition { above: true, quality: QualityCategory.Normal } && new HybridQualityConditionPreset { Above = false, Quality = QualityCategory.Good }.ToCondition() is HybridQualityCondition { above: false, quality: QualityCategory.Good });

// Specs/validation-rules.md, «Спека 12: группа качества гибрида»
int CountProblems(params BasePriorityRule[] rules)
{
    var settings = new KindPrioritySettings();

    foreach (var rule in rules)
    {
        settings.Add(RuleBucket.AdultMale, rule);
    }

    return settings.Validate(RuleBucket.AdultMale).Count(problems => problems is not null);
}

void Set(string rule, string name, int expected, params BasePriorityRule[] rules) =>
    Check(rule, name, CountProblems(rules) == expected, $"{CountProblems(rules)} problem(s), expected {expected}");

HybridQualityPriorityRule Below(QualityCategory level) => new() { above = false, quality = level };
HybridQualityPriorityRule NotBelow(QualityCategory level) => new() { above = true, quality = level };

Set("Дубликат", "the same direction and level twice: both are duplicates", 2, Below(QualityCategory.Good), Below(QualityCategory.Good));
Set("Дубликат", "another level or the other direction is no duplicate", 0, Below(QualityCategory.Good), NotBelow(QualityCategory.Excellent));
Set("Избыточность по уровню", "«below Good» above «below Normal»: the lower one is redundant — everything below Normal is below Good", 1, Below(QualityCategory.Good), Below(QualityCategory.Normal));
Set("Избыточность по уровню", "«below Good» above «below Excellent»: the lower one takes Excellent and Legendary itself — not redundant", 0, Below(QualityCategory.Good), Below(QualityCategory.Excellent));
Set("Избыточность по уровню", "«not below Good» above «not below Excellent»: the lower one is redundant", 1, NotBelow(QualityCategory.Good), NotBelow(QualityCategory.Excellent));
Set("Избыточность по уровню", "«not below Good» above «not below Normal»: the lower one takes Good itself — not redundant", 0, NotBelow(QualityCategory.Good), NotBelow(QualityCategory.Normal));
Set("Избыточность по уровню", "the other direction above: nothing is redundant", 0, Below(QualityCategory.Normal), NotBelow(QualityCategory.Good));
Set("Исчерпание качества гибрида", "«below Good» and «not below Good»: the second exhausts the axis — the grade Good is taken by the second", 1, Below(QualityCategory.Good), NotBelow(QualityCategory.Good));
Set("Исчерпание качества гибрида", "«below Excellent» and «not below Good» — A above B: the second exhausts the axis", 1, Below(QualityCategory.Excellent), NotBelow(QualityCategory.Good));
Set("Исчерпание качества гибрида", "«below Good» and «not below Excellent» — Good stays under Excellent, taken by neither: no exhaustion", 0, Below(QualityCategory.Good), NotBelow(QualityCategory.Excellent));
Set("Исчерпание качества гибрида", "«below Normal» and «not below Good» — Normal stays between them: no exhaustion", 0, Below(QualityCategory.Normal), NotBelow(QualityCategory.Good));
Set("Исчерпание качества гибрида", "«not below Good» and «below Excellent»: the second exhausts the axis", 1, NotBelow(QualityCategory.Good), Below(QualityCategory.Excellent));
Set("Исчерпание качества гибрида", "every rule after the exhausted axis is redundant", 2, Below(QualityCategory.Good), NotBelow(QualityCategory.Good), Below(QualityCategory.Masterwork));
Set("Независимость групп", "a rule of another group in the list changes nothing", 1, new PregnancyPriorityRule { has = true }, Below(QualityCategory.Good), NotBelow(QualityCategory.Good));

// Specs/presets.md, «Правило по качеству гибрида в пресете»
// The converters by hand, as the registry gets them in the game from the mod's static constructor.
RuleConverters.Add<IV2PriorityRuleConverter>(new V2BondRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2HybridQualityRuleConverter());
RuleConverters.Add<IV2ConditionConverter>(new V2HybridQualityConditionConverter());
var converter = new V2HybridQualityRuleConverter();
var file = (V2PriorityHybridQualityRulePreset)converter.ToFile(new HybridQualityRulePreset { Above = false, Quality = QualityCategory.Good });
var dto = (HybridQualityRulePreset)converter.ToModel(file);
Check(preset, "the converter takes the rule to the file model and back: direction and level", !file.Above && file.Quality == QualityCategory.Good && !dto.Above && dto.Quality == QualityCategory.Good);
Check(preset, "the file type of the rule is «HybridQuality», the root of its model is «HybridQuality»", ((XmlTypeAttribute?)Attribute.GetCustomAttribute(typeof(V2PriorityHybridQualityRulePreset), typeof(XmlTypeAttribute)))?.TypeName == "HybridQuality" && ((XmlRootAttribute?)Attribute.GetCustomAttribute(typeof(HybridQualityRulePreset), typeof(XmlRootAttribute)))?.ElementName == "HybridQuality");
Check(preset, "the file type of the condition is «HybridQualityCondition», the root of its model is «HybridQualityCondition»", ((XmlTypeAttribute?)Attribute.GetCustomAttribute(typeof(V2HybridQualityConditionPreset), typeof(XmlTypeAttribute)))?.TypeName == "HybridQualityCondition" && ((XmlRootAttribute?)Attribute.GetCustomAttribute(typeof(HybridQualityConditionPreset), typeof(XmlRootAttribute)))?.ElementName == "HybridQualityCondition");
var fileText = PresetSerializer.SerializeContent(new V2PriorityListPreset { Rules = [file] });
Check(preset, "the written file names the rule by its file type and carries the level as the name of the grade", fileText.Contains("xsi:type=\"HybridQuality\"") && fileText.Contains("<Quality>Good</Quality>") && fileText.Contains("<Above>false</Above>"), fileText);
dto = (HybridQualityRulePreset)converter.ToModel(new V2PriorityHybridQualityRulePreset());
Check(preset, "a file without the level gives «not below normal»", dto.Above && dto.Quality == QualityCategory.Normal && new HybridQualityPriorityRule(dto) is { above: true, quality: QualityCategory.Normal });
Check(preset, "Awful in a file comes to Poor; the same for the condition", new HybridQualityPriorityRule(new HybridQualityRulePreset { Quality = QualityCategory.Awful }).quality == QualityCategory.Poor && new HybridQualityCondition(new HybridQualityConditionPreset { Quality = QualityCategory.Awful }).quality == QualityCategory.Poor);
Check(preset, "a grade that is not a name of the enumeration: the record does not read — an error, as with the other converters", Throws(() => { _ = (V2PriorityListPreset)new XmlSerializer(typeof(V2PriorityListPreset), RuleConverters.FileTypes()).Deserialize(new StringReader(fileText.Replace("<Quality>Good</Quality>", "<Quality>Superb</Quality>")))!; }));
Check(preset, "a file without the new types reads as before: the bond rule alone", (V2PriorityListPreset)new XmlSerializer(typeof(V2PriorityListPreset), RuleConverters.FileTypes()).Deserialize(new StringReader(PresetSerializer.SerializeContent(new V2PriorityListPreset { Rules = [new V2BondRulePreset { Has = true }] })))! is V2PriorityListPreset { Rules.Count: 1 });
var conditionConverter = new V2HybridQualityConditionConverter();
var conditionFile = (V2HybridQualityConditionPreset)conditionConverter.ToFile(new HybridQualityConditionPreset { Above = true, Quality = QualityCategory.Legendary });
var conditionDto = (HybridQualityConditionPreset)conditionConverter.ToModel(conditionFile);
Check(preset, "the condition's converter takes it to the file model and back; a file without the level gives «not below normal»", conditionFile.Above && conditionFile.Quality == QualityCategory.Legendary && conditionDto.Above && conditionDto.Quality == QualityCategory.Legendary && ((HybridQualityConditionPreset)conditionConverter.ToModel(new V2HybridQualityConditionPreset())).Quality == QualityCategory.Normal);

// Specs/save-compatibility.md, «Правило и условие по качеству гибрида»
var toSave = new HybridQualityPriorityRule { above = false, quality = QualityCategory.Masterwork };
var saved = Scribe_Values.Save(() => toSave.ExposeData());
Check(save, "the rule is written with its direction and level under «above» and «quality»", Equals(saved["above"], false) && Equals(saved["quality"], QualityCategory.Masterwork) && saved.Count == 2, string.Join(", ", saved.Keys));
var back = new HybridQualityPriorityRule();
Scribe_Values.Load(new Dictionary<string, object?> { ["above"] = false, ["quality"] = QualityCategory.Good }, () => back.ExposeData());
Check(save, "the saved rule reads back", back is { above: false, quality: QualityCategory.Good });
back = new HybridQualityPriorityRule();
Scribe_Values.Load(new Dictionary<string, object?> { ["above"] = true, ["quality"] = QualityCategory.Awful }, () => back.ExposeData());
Scribe.mode = LoadSaveMode.PostLoadInit;
back.ExposeData();
Scribe.mode = LoadSaveMode.Inactive;
Check(save, "Awful from a save comes to Poor in the post-load pass", back.quality == QualityCategory.Poor);
var conditionSaved = Scribe_Values.Save(() => new HybridQualityCondition { above = false, quality = QualityCategory.Good }.ExposeData());
Check(save, "the condition is written with the same two keys", Equals(conditionSaved["above"], false) && Equals(conditionSaved["quality"], QualityCategory.Good) && conditionSaved.Count == 2, string.Join(", ", conditionSaved.Keys));
var conditionBack = new HybridQualityCondition();
Scribe_Values.Load(new Dictionary<string, object?> { ["above"] = true, ["quality"] = QualityCategory.Awful }, () => conditionBack.ExposeData());
Scribe.mode = LoadSaveMode.PostLoadInit;
conditionBack.ExposeData();
Scribe.mode = LoadSaveMode.Inactive;
Check(save, "the condition's Awful comes to Poor in the post-load pass", conditionBack.quality == QualityCategory.Poor);

// Specs/kind-settings.md, «Строка правила по качеству гибрида» — the engine's list under the rule, a kind with sexes and one without
(string Names, string Text) Build(List<Pawn> pawns, SlaughterSettings settings, bool log, params AutoSlaughterConfig[] configs)
{
    var manager = new AutoSlaughterManager { configs = [.. configs] };
    var selectionLog = new SlaughterSelectionLog(log);
    var writer = new StringWriter();
    var original = Console.Out;
    Console.SetOut(writer);
    List<Pawn> list;

    try
    {
        list = SlaughterListBuilder.Build(pawns, settings, manager, selectionLog);
        selectionLog.Write($"{list.Count} of {pawns.Count} animals");
    }
    finally
    {
        Console.SetOut(original);
    }

    return (string.Join(", ", list.Select(pawn => pawn.LabelShort)), writer.ToString());
}

AutoSlaughterConfig Config(ThingDef kind, int females = -1, int total = -1) => new() { animal = kind, maxFemales = females, maxTotal = total };

var settings = new SlaughterSettings();
var wolfbearSettings = settings.GetKindSettings(wolfbear);
wolfbearSettings.prioritySettings.Add(RuleBucket.AdultFemale, Below(QualityCategory.Normal));
var poor = Animal(wolfbear, QualityCategory.Poor);
var normal = Animal(wolfbear, QualityCategory.Normal);
var good = Animal(wolfbear, QualityCategory.Good, years: 3f);
var built = Build([poor, normal, good], settings, true, Config(wolfbear, females: 1));
var cut = built.Names.Split(", ").ToHashSet();
Check(row, "«below Normal» at the top of the adult females' list, one kept: the poor one ranks first and stays, the normal and the good are cut", cut.SetEquals([normal.LabelShort, good.LabelShort]), built.Names);
Check(row, "the engine's journal tells of the list: two of three animals, none protected", built.Text.Contains("2 of 3 animals") && built.Text.Contains("protected: 0 by rules"), built.Text.Length > 200 ? built.Text[..200] : built.Text);

var sexlessSettings = new SlaughterSettings();
sexlessSettings.GetKindSettings(mechabear).prioritySettings.Add(RuleBucket.AdultSexless, Below(QualityCategory.Normal));
var mechPoor = Animal(mechabear, QualityCategory.Poor, Gender.None);
var mechGood = Animal(mechabear, QualityCategory.Good, Gender.None, years: 3f);
built = Build([mechPoor, mechGood], sexlessSettings, false, Config(mechabear, total: 1));
Check(row, "a kind without sexes: the rule in its adults' list ranks the poor mecha hybrid first — the good one is cut", built.Names == mechGood.LabelShort, built.Names);

var protectSettings = new SlaughterSettings();
protectSettings.GetKindSettings(wolfbear).specialRules.protectRules.Add([new ConditionProtectRule { condition = NotBelowCondition(QualityCategory.Normal), keepCount = 2 }]);
built = Build([poor, normal, good], protectSettings, false, Config(wolfbear, females: 1));
Check(condition, "the protection «not below Normal», keep 2: the normal and the good are protected, the poor one is cut", built.Names == poor.LabelShort, built.Names);

HybridQualityCondition NotBelowCondition(QualityCategory level) => new() { above = true, quality = level };

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

bool Throws(Action action)
{
    try
    {
        action();
        return false;
    }
    catch (Exception)
    {
        return true;
    }
}

// A comp whose class shares the short name of the mod's one, in another namespace.
namespace OtherNamespace
{
    public class CompHybrid : ThingComp
    {
    }
}
