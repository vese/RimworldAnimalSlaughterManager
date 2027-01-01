// The decision table of ASM.KindPrioritySettings.FromPreset, run on the real mod and integration assemblies outside
// the game: the game's assembly is a stand-in holding the same members, the table registers the defs a preset may name.
// The second part (ASM-0044) is the rest of Specs/presets.md that is logic: the file form, the repository and its folders,
// the format versions, main's files and the kinds without a sex.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml;
using System.Xml.Linq;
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

string? RuleDefName(BasePriorityRule rule) =>
    (rule as DiseasePriorityRule)?.disease?.defName
    ?? (rule as TrainingPriorityRule)?.trainable?.defName
    ?? (rule as TraitPriorityRule)?.trait?.defName
    ?? (rule as HediffPriorityRule)?.hediff?.defName;

// The bucket as "rule type:defName" entries, in order: what the list holds after a preset is applied.
string Show(KindPrioritySettings settings, bool male, bool adult) =>
    string.Join(", ", settings.Get(male, adult).Select(r => r.GetType().Name + (RuleDefName(r) is { } def ? ":" + def : "")));

var flu = GenDefDatabase.Register(new HediffDef { defName = "Flu" });
var tameness = GenDefDatabase.Register(new TrainableDef { defName = "Tameness" });
GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_Stubborn" });

// A preset entry is a def name from a file: "Gone" names a def this game does not have; a null is an entry whose name
// the file held but the game did not resolve when the file was read (the mod that gave the def is off).
DiseaseRulePreset Disease(string? defName) => new() { Has = true, Disease = defName };
TrainingRulePreset Training(string? defName) => new() { Has = false, Trainable = defName };
PriorityTraitRulePreset Trait(string? defName) => new() { Has = true, Trait = defName };
HediffRulePreset Hediff(string? defName) => new() { Has = true, Hediff = defName };

var settings = new KindPrioritySettings();

Console.WriteLine("list preset: one bucket");
settings.FromPreset([Disease("Flu"), Disease("Gone")], (true, true));
Check("dead disease entry is skipped, live one kept", Show(settings, true, true), "DiseasePriorityRule:Flu");

settings.FromPreset([Training("Tameness"), Training("Gone")], (true, true));
Check("dead training entry is skipped, live one kept", Show(settings, true, true), "TrainingPriorityRule:Tameness");

settings.FromPreset([Trait("AnimalTrait_Stubborn"), Trait("AnimalTrait_Gone")], (true, true));
Check("dead trait entry is skipped, live one kept", Show(settings, true, true), "TraitPriorityRule:AnimalTrait_Stubborn");

// Into the adult females' list, where the pregnancy entry belongs; in any other list it is left out (below).
settings.FromPreset([new BondRulePreset(), new PregnancyRulePreset(), new DiseaseAnyRulePreset(), new TrainingGeneralRulePreset()], (false, true));
Check("entries without a def all stay", Show(settings, false, true),
    "BondPriorityRule, PregnancyPriorityRule, DiseaseAnyPriorityRule, TrainingGeneralPriorityRule");

settings.FromPreset([new BondRulePreset(), Disease("Gone"), new PregnancyRulePreset(), Disease("Flu"), Training("Gone")], (false, true));
Check("order of the kept entries", Show(settings, false, true), "BondPriorityRule, PregnancyPriorityRule, DiseasePriorityRule:Flu");

settings.FromPreset([Disease("Gone"), Trait("AnimalTrait_Gone")], (true, true));
Check("only dead entries: the bucket is emptied", Show(settings, true, true), "");

settings.Add(true, true, new BondPriorityRule());
settings.Add(false, false, new BondPriorityRule());
settings.FromPreset([Disease("Flu")], (true, true));
Check("the bucket's own rules are replaced", Show(settings, true, true), "DiseasePriorityRule:Flu");
Check("other buckets are not touched", Show(settings, false, false), "BondPriorityRule");

settings.FromPreset([Training("Tameness")], (true, true));
Check("the kept rule keeps its variant", settings.Get(true, true).OfType<TrainingPriorityRule>().All(r => !r.has), true);

settings.FromPreset([new TrainingGeneralRulePreset { Type = "Forgotten" }], (true, true));
Check("an entry with an unknown variant is not a missing def: it stays", Show(settings, true, true), "TrainingGeneralPriorityRule");

Console.WriteLine("Отсутствующие def'ы: запись без имени def (ASM-0141)");
const string MissingDefsRule = "Отсутствующие def'ы";
// The game's GenDefDatabase.GetDef ends in DefDatabase<T>.GetNamed, which goes into Dictionary.TryGetValue with the
// name as the key at any errorOnFail: a null name throws ArgumentNullException("key") there — the stand-in keeps that
// (the first check), and an entry without a name is built into a rule with no def and dropped by the same HasNullDef
// filters as a save's dead entry.
string Thrown(Action run)
{
    try
    {
        run();
        return "";
    }
    catch (ArgumentNullException e)
    {
        return $"threw ArgumentNullException({e.ParamName})";
    }
}

// A force-cull set as "count|the kinds of condition it kept".
string TellSet(SpecialRulesSet<ISpecialRule> set) =>
    $"{set.Count}|{string.Join(", ", set.rules.Select(r => (r as ConditionCullRule)?.condition?.GetType().Name ?? r.GetType().Name))}";

Check("the stand-in's lookup by a null name throws, as the game's does", Thrown(() => GenDefDatabase.GetDef(typeof(HediffDef), null, false)), "threw ArgumentNullException(key)");

Check($"{MissingDefsRule}: the disease rule without a name — applied without a throw, the entry is skipped, the neighbours stay",
    (Thrown(() => settings.FromPreset([new BondRulePreset(), Disease(null), Disease("Gone"), new PregnancyRulePreset()], (false, true))), Show(settings, false, true)),
    ("", "BondPriorityRule, PregnancyPriorityRule"));
Check($"{MissingDefsRule}: the hediff rule without a name — applied without a throw, the entry is skipped, the neighbours stay",
    (Thrown(() => settings.FromPreset([new BondRulePreset(), Hediff(null), Hediff("Gone"), new PregnancyRulePreset()], (false, true))), Show(settings, false, true)),
    ("", "BondPriorityRule, PregnancyPriorityRule"));
Check($"{MissingDefsRule}: the training rule without a name — applied without a throw, the entry is skipped, the neighbours stay",
    (Thrown(() => settings.FromPreset([new BondRulePreset(), Training(null), Training("Gone"), new PregnancyRulePreset()], (false, true))), Show(settings, false, true)),
    ("", "BondPriorityRule, PregnancyPriorityRule"));
Check($"{MissingDefsRule}: the trait rule without a name — applied without a throw, the entry is skipped, the neighbours stay",
    (Thrown(() => settings.FromPreset([new BondRulePreset(), Trait(null), Trait("AnimalTrait_Gone"), new PregnancyRulePreset()], (false, true))), Show(settings, false, true)),
    ("", "BondPriorityRule, PregnancyPriorityRule"));

Check($"{MissingDefsRule}: the disease rule without a name, and nothing else — the bucket is emptied",
    (Thrown(() => settings.FromPreset([Disease(null), Disease("Gone")], (true, true))), Show(settings, true, true)), ("", ""));
Check($"{MissingDefsRule}: the hediff rule without a name, and nothing else — the bucket is emptied",
    (Thrown(() => settings.FromPreset([Hediff(null), Hediff("Gone")], (true, true))), Show(settings, true, true)), ("", ""));
Check($"{MissingDefsRule}: the training rule without a name, and nothing else — the bucket is emptied",
    (Thrown(() => settings.FromPreset([Training(null), Training("Gone")], (true, true))), Show(settings, true, true)), ("", ""));
Check($"{MissingDefsRule}: the trait rule without a name, and nothing else — the bucket is emptied",
    (Thrown(() => settings.FromPreset([Trait(null), Trait("AnimalTrait_Gone")], (true, true))), Show(settings, true, true)), ("", ""));

var cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
Check($"{MissingDefsRule}: the disease condition without a name in a list preset — applied without a throw, the rule with it does not come, the neighbour does",
    (Thrown(() => cullSet.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [Cull(new DiseaseConditionPreset { Has = true, Disease = null }), Cull(new PregnancyConditionPreset { Has = true }), Cull(new DiseaseConditionPreset { Has = true, Disease = "Gone" })] }, null)), TellSet(cullSet)),
    ("", "1|PregnancyCondition"));
cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
Check($"{MissingDefsRule}: the hediff condition without a name in a list preset — applied without a throw, the rule with it does not come, the neighbour does",
    (Thrown(() => cullSet.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [Cull(new HediffConditionPreset { Has = true, Hediff = null }), Cull(new PregnancyConditionPreset { Has = true }), Cull(new HediffConditionPreset { Has = true, Hediff = "Gone" })] }, null)), TellSet(cullSet)),
    ("", "1|PregnancyCondition"));
cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
Check($"{MissingDefsRule}: the training condition without a name in a list preset — applied without a throw, the rule with it does not come, the neighbour does",
    (Thrown(() => cullSet.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [Cull(new TrainingConditionPreset { Has = true, Trainable = null }), Cull(new PregnancyConditionPreset { Has = true }), Cull(new TrainingConditionPreset { Has = true, Trainable = "Gone" })] }, null)), TellSet(cullSet)),
    ("", "1|PregnancyCondition"));
cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
Check($"{MissingDefsRule}: the trait condition without a name in a list preset — applied without a throw, the rule with it does not come, the neighbour does",
    (Thrown(() => cullSet.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [Cull(new TraitConditionPreset { Has = true, Trait = null }), Cull(new PregnancyConditionPreset { Has = true }), Cull(new TraitConditionPreset { Has = true, Trait = "AnimalTrait_Gone" })] }, null)), TellSet(cullSet)),
    ("", "1|PregnancyCondition"));

cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
Check($"{MissingDefsRule}: the disease condition without a name, and nothing else — the list is emptied",
    (Thrown(() => cullSet.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [Cull(new DiseaseConditionPreset { Has = true, Disease = null })] }, null)), TellSet(cullSet)), ("", "0|"));
cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
Check($"{MissingDefsRule}: the hediff condition without a name, and nothing else — the list is emptied",
    (Thrown(() => cullSet.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [Cull(new HediffConditionPreset { Has = true, Hediff = null })] }, null)), TellSet(cullSet)), ("", "0|"));
cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
Check($"{MissingDefsRule}: the training condition without a name, and nothing else — the list is emptied",
    (Thrown(() => cullSet.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [Cull(new TrainingConditionPreset { Has = true, Trainable = null })] }, null)), TellSet(cullSet)), ("", "0|"));
cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
Check($"{MissingDefsRule}: the trait condition without a name, and nothing else — the list is emptied",
    (Thrown(() => cullSet.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [Cull(new TraitConditionPreset { Has = true, Trait = null })] }, null)), TellSet(cullSet)), ("", "0|"));

Console.WriteLine("a rule that does not belong in the bucket — the one the bucket's add menu does not offer");
var everyBucket = KindPrioritySettings.GetBuckets(null);
string Suitability(BasePriorityRule rule) => string.Join(" ", everyBucket.Select(bucket => rule.IsSuitableFor(bucket) ? 1 : 0));
// of both assemblies is asked about each of the six buckets, in the settings' order. A rule that does not belong in
// the bucket is left out of the preset applied to it — with no kind too: of the bucket it needs none. The types of the
// assemblies the stand-ins cannot load are skipped, as on every enumeration outside the game.
IEnumerable<Type> Loadable(Assembly assembly)
{
    try
    {
        return assembly.GetTypes();
    }
    catch (ReflectionTypeLoadException e)
    {
        return e.Types.Where(t => t is not null).Select(t => t!);
    }
}
var ruleTypes = new[] { typeof(BasePriorityRule).Assembly, typeof(TraitPriorityRule).Assembly }
    .SelectMany(Loadable)
    .Where(t => t.IsSubclassOf(typeof(BasePriorityRule)) && !t.IsAbstract)
    .OrderBy(t => t.Name)
    .ToList();
string[] Answers() => [.. ruleTypes.Select(t => $"{t.Name}:{Suitability((BasePriorityRule)Activator.CreateInstance(t)!)}")];
Check($"{ruleTypes.Count} kinds of rule; the pregnancy one alone has a list it does not belong in",
    string.Join(" | ", Answers().Where(a => !a.EndsWith(":1 1 1 1 1 1"))), "PregnancyPriorityRule:0 0 1 0 0 0");
Check("every other kind of rule belongs in each of the six lists", Answers().Where(a => !a.StartsWith("PregnancyPriorityRule:")).All(a => a.EndsWith(":1 1 1 1 1 1")), true);

List<BasePriorityRulePreset> WithPregnancy() =>
    [new BondRulePreset(), new PregnancyRulePreset { Has = true }, Disease("Flu"), new PregnancyRulePreset { Has = false }, Training("Tameness")];
string Kept(RuleBucket bucket) => string.Join(", ", settings.Get(bucket).Select(r => r.GetType().Name));
const string withoutPregnancy = "BondPriorityRule, DiseasePriorityRule, TrainingPriorityRule";

settings.FromPreset(WithPregnancy(), RuleBucket.AdultFemale);
Check("a list preset in the adult females' list, no kind: every entry, both variants", Kept(RuleBucket.AdultFemale),
    "BondPriorityRule, PregnancyPriorityRule, DiseasePriorityRule, PregnancyPriorityRule, TrainingPriorityRule");
settings.FromPreset([new BondRulePreset()], RuleBucket.AdultFemale);

foreach (var bucket in everyBucket.Where(b => b != RuleBucket.AdultFemale))
{
    settings.FromPreset(WithPregnancy(), bucket);
    Check($"the same list preset in the {bucket} list, no kind: the two pregnancy entries are left out, the rest keep their order",
        Kept(bucket), withoutPregnancy);
}

settings.FromPreset([new PregnancyRulePreset { Has = true }], RuleBucket.YoungFemale);
Check("only entries that do not belong: the list is emptied", Kept(RuleBucket.YoungFemale), "");
settings.FromPreset(WithPregnancy(), RuleBucket.AdultMale);
Check("the other lists are not touched", $"{settings.Get(RuleBucket.AdultFemale).Count} {settings.Get(RuleBucket.AdultFemale)[0].GetType().Name}", "1 BondPriorityRule");

var sixLists = new PrioritySettingsPreset();

foreach (var bucket in everyBucket)
{
    sixLists.SetBucket(bucket, WithPregnancy());
}

settings.FromPreset(sixLists);
Check("a preset of a kind or of all kinds, no kind: the pregnancy entries stay in the adult females' list alone",
    string.Join(" ", everyBucket.Select(bucket => $"{bucket}={settings.Get(bucket).Count}")),
    "AdultMale=3 YoungMale=3 AdultFemale=5 YoungFemale=3 AdultSexless=3 YoungSexless=3");

int OfferedIn(RuleBucket bucket)
{
    var options = new List<FloatMenuOption>();
    new PregnancyRuleOptionsSource().AddRuleOptions(options, bucket, null!, _ => { });
    return options.Count;
}
Check("the add menu offers the rule in the adult females' list alone — no kind, as here",
    string.Join(" ", everyBucket.Select(bucket => $"{bucket}={OfferedIn(bucket)}")),
    "AdultMale=0 YoungMale=0 AdultFemale=1 YoungFemale=0 AdultSexless=0 YoungSexless=0");
Check("…in the very lists the rule says it belongs in", everyBucket.All(bucket => (OfferedIn(bucket) > 0) == new PregnancyPriorityRule().IsSuitableFor(bucket)), true);
Check("…and the very lists a preset brings it into", everyBucket.All(bucket =>
{
    settings.FromPreset([new PregnancyRulePreset()], bucket);
    return (settings.Get(bucket).Count > 0) == new PregnancyPriorityRule().IsSuitableFor(bucket);
}), true);

Console.WriteLine("kind and all presets: four buckets");
settings.FromPreset(new PrioritySettingsPreset
{
    PriorityRulesAdultMale = [Disease("Gone"), Disease("Flu")],
    PriorityRulesYoungMale = [Training("Gone")],
    PriorityRulesAdultFemale = [],
    PriorityRulesYoungFemale = [new BondRulePreset(), Trait("AnimalTrait_Gone")]
});
Check("adult males: dead entry skipped", Show(settings, true, true), "DiseasePriorityRule:Flu");
Check("young males: only dead entries, emptied", Show(settings, true, false), "");
Check("adult females: empty slice, stays empty", Show(settings, false, true), "");
Check("young females: entry without a def stays, dead trait skipped", Show(settings, false, false), "BondPriorityRule");

Console.WriteLine("a preset of live rules");
var saved = new KindPrioritySettings();
saved.Add(true, true, new DiseasePriorityRule { disease = flu });
saved.Add(true, true, new TrainingPriorityRule { trainable = tameness });
Check("its entries have the def names", string.Join(", ", saved.ToPreset((true, true)).Select(p => p.GetType().Name + ":" + (p as DiseaseRulePreset)?.Disease + (p as TrainingRulePreset)?.Trainable)),
    "DiseaseRulePreset:Flu, TrainingRulePreset:Tameness");

var applied = new KindPrioritySettings();
applied.FromPreset(saved.ToPreset());
Check("applies whole", Show(applied, true, true), "DiseasePriorityRule:Flu, TrainingPriorityRule:Tameness");

// ---- ASM-0044: the rules of Specs/presets.md that are logic and were not covered — on the real mod assembly. Most of
// main's files here are built from main's own DTOs through the legacy serializer — the reader's own writer: both are broken
// alike by a renamed field, and such a file stays green while a real file of main stops reading. Two kinds of text are fixed
// in the harness as literals instead. The version-2 strings of an earlier build (writtenEarlier, beforeSexless) are read in
// two rules: «Смена Settings-DTO» and «Дополнение невыпущенной версии». Main's file of an earlier build, of a kind without a
// sex (earlyMainText), is read by the version-1 readers in three: «Чтение версий», «Файл main и вид без пола» and «Старая
// раскладка» — a renamed field turns those checks red. Every other file of main in these three rules — the file of all kinds
// and its lists (mainText, conditionsText, mainListText, mainCullText), the kinds' files of the rule about the kinds without
// a sex (lumenMainText, cowMainText, goneMainText) and the plain file of the old layout (plainMain) — is still built from
// today's DTOs.
// The folders need the root of the preset tree: the stand-in's Application takes one (set here), the game's own property is
// read-only — where the Unity types come from the game's UnityStubs.dll (1.7) the folder checks are skipped with a line.
const string FileRule = "Единая форма файла", LayoutRule = "Раскладка на диске", AllRule = "All", KindRule = "Kind",
    SexlessFileRule = "Kind — файл вида без пола", ListRule = "PriorityList", SpecialRule = "SpecialList", SexlessRule = "Вид без пола",
    NoSliceRule = "Нет среза", VersionsRule = "Чтение версий", DtoRule = "Смена Settings-DTO", ModelRule = "Смена файловой модели",
    UnreleasedRule = "Дополнение невыпущенной версии", OldLayoutRule = "Старая раскладка", MainSexlessRule = "Файл main и вид без пола";

// The registrations the game runs from the mod's static constructors: the preset converters from theirs, the rule converters
// by hand — as special-conditions-check registers them; the integration's own registration asks the running mods.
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
RuleConverters.Add<IV2PriorityRuleConverter>(new V2AgeThresholdRuleConverter());
ServiceRegistry.Add<ILegacySpecialRulesReader>(new LegacySpecialRules());
// The ATS integration's registration adds this one unconditionally: a preset's trait rules convert whatever ATS's state.
ServiceRegistry.Add<ILegacyConditionConverter>(new LegacyTraitConditions());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityTraitRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityTraitGeneralRuleConverter());
RuleConverters.Add<IV2SpecialRuleConverter>(new V2TraitProtectRuleConverter());
RuleConverters.Add<IV2SpecialRuleConverter>(new V2TraitCullRuleConverter());
// The conditions' converters: the core registers its own from a constructor that asks no mod — it runs here as it does
// in the game; the integration's two are added by hand like its rules' ones above.
RuntimeHelpers.RunClassConstructor(typeof(SpecialSettingsRegistration).TypeHandle);
RuleConverters.Add<IV2ConditionConverter>(new V2TraitConditionConverter());
RuleConverters.Add<IV2ConditionConverter>(new V2TraitGeneralConditionConverter());

ThingDef Kind(string name, bool hasGenders = true) => GenDefDatabase.Register(new ThingDef
{
    defName = name,
    label = name.ToLowerInvariant(),
    race = new RaceProperties { hasGenders = hasGenders, lifeStageAges = [new LifeStageAge { def = new LifeStageDef { reproductive = true } }] }
});

var cow = Kind("Cow");
var lumen = Kind("Lumen", hasGenders: false);

string Tell(BasePriorityRulePreset preset) => preset switch
{
    DiseaseRulePreset d => $"Disease:{d.Has}:{d.Disease}",
    TrainingRulePreset t => $"Training:{t.Has}:{t.Trainable}",
    PriorityTraitRulePreset t => $"Trait:{t.Has}:{t.Trait}",
    PregnancyRulePreset p => $"Pregnancy:{p.Has}",
    AgeThresholdRulePreset a => $"AgeThreshold:{a.AtLeast}:{a.Years}",
    BondRulePreset => "Bond",
    _ => preset.GetType().Name
};

string TellCondition(SpecialListConditionPreset? condition) => condition switch
{
    null => "none",
    PregnancyConditionPreset p => $"Pregnancy:{p.Has}",
    TraitConditionPreset t => $"Trait:{t.Has}:{t.Trait}",
    AgeThresholdConditionPreset a => $"AgeThreshold:{a.AtLeast}:{a.Years}",
    _ => condition.GetType().Name
};

string TellSpecial(BaseSpecialRulePreset preset) => preset switch
{
    ConditionProtectRulePreset p => $"Protect[{TellCondition(p.Condition)}:{p.KeepCount}]",
    ConditionCullRulePreset p => $"Cull[{TellCondition(p.Condition)}]",
    _ => preset.GetType().Name
};

string TellList(IEnumerable<BasePriorityRulePreset> rules) => string.Join(", ", rules.Select(Tell));
string TellSpecials(IEnumerable<BaseSpecialRulePreset> rules) => string.Join(", ", rules.Select(TellSpecial));
string TellBuckets(PrioritySettingsPreset preset) => string.Join(" ", everyBucket.Select(bucket => $"{bucket}={preset.GetBucket(bucket).Count}"));
string TellPrefs(PreferenceSettingsPreset preset) => string.Join("/", everyBucket.Select(preset.GetBucket));

ConditionProtectRulePreset Protect(SpecialListConditionPreset condition, int keep = 1) => new() { Condition = condition, KeepCount = keep };
ConditionCullRulePreset Cull(SpecialListConditionPreset condition) => new() { Condition = condition };

// A preset entry over a text written to a file of its own — as the repository's listing would give it.
var files = Path.Combine(Path.GetTempPath(), "asm-preset-check", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(files);

PresetEntry Entry(string name, string text, PresetScope scope, string? bucket = null)
{
    var path = Path.Combine(files, name + ".xml");
    File.WriteAllText(path, text);
    return new PresetEntry { name = name, path = path, scope = scope, bucket = bucket };
}

XElement Content(PresetFile file) => XElement.Parse(XElement.Parse(PresetSerializer.Serialize(file)).Element("Content")!.Value);
string Brief(PresetFile file) => $"{file.Version}|{file.Scope}|{file.Bucket}|{file.Type}";

// The root of the preset folders: where the stand-in's Application takes one, the folder checks run; where the property is
// read-only (the game's own UnityStubs.dll), they are skipped with a line.
var setRoot = typeof(UnityEngine.Application).GetProperty("persistentDataPath")?.SetMethod;
var folders = setRoot != null;
var root = Path.Combine(files, "game");
string PresetFolder(params string[] parts) => Path.Combine(root, "AnimalSlaughterManagerPresets", Path.Combine(parts));
string Rel(string path) => Path.GetRelativePath(PresetFolder(), path).Replace('\\', '/');

if (folders)
{
    setRoot!.Invoke(null, [root]);
}
else
{
    Console.WriteLine("skip: the preset folders — this build's UnityEngine.Application takes no root (the Unity types come from the game's UnityStubs.dll); the folder checks do not run");
}

bool RefusesToWrite(Func<object?> write)
{
    try
    {
        write();
        return false;
    }
    catch (NotSupportedException)
    {
        return true;
    }
}

Console.WriteLine("единая форма файла: обёртка Preset, чтение в два шага");
var cowSlice = new KindPreset
{
    AnimalDefName = "Cow",
    Preferences = new PreferenceSettingsPreset { MalePref = SlaughterPreference.YoungestFirst },
    Priorities = new PrioritySettingsPreset { PriorityRulesAdultMale = [Disease("Flu")], PriorityRulesYoungFemale = [Training("Tameness"), new BondRulePreset()] },
    ProtectRules = [Protect(new PregnancyConditionPreset { Has = true }, 2)],
    ForceCullRules = []
};
var lumenSlice = new KindPreset
{
    AnimalDefName = "Lumen",
    Priorities = new PrioritySettingsPreset { PriorityRulesAdultSexless = [new BondRulePreset()], PriorityRulesYoungSexless = [Disease("Flu")] }
};
var priorityPreset = new PriorityListPreset { Rules = [Disease("Flu"), Trait("AnimalTrait_Stubborn")] };
var specialPreset = new SpecialListPreset { List = SpecialListKind.Protect, Rules = [Protect(new PregnancyConditionPreset { Has = true }, 3)] };
var cullPreset = new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [Cull(new PregnancyConditionPreset { Has = true })] };
var allPreset = new AllKindsPreset { Kinds = [cowSlice, lumenSlice] };

var kindFile = new V2KindPresetConverter().ToFile(cowSlice, PresetScope.Kind);
var allFile = new V2AllKindsPresetConverter().ToFile(allPreset, PresetScope.All);
var priorityFile = new V2PriorityListPresetConverter().ToFile(priorityPreset, PresetScope.PriorityList, "AdultMale");
var specialFile = new V2SpecialListPresetConverter().ToFile(specialPreset, PresetScope.SpecialList, "Keep");
var cullFile = new V2SpecialListPresetConverter().ToFile(cullPreset, PresetScope.SpecialList, "ForceCull");

Check($"{FileRule}: конвертеры версии 2 пишут одну обёртку — версию формата, скоуп и тип модели контента; корзина — только у списков",
    $"{Brief(kindFile)} ; {Brief(allFile)} ; {Brief(priorityFile)} ; {Brief(specialFile)}",
    "2|Kind||Kind ; 2|All||AllKinds ; 2|PriorityList|AdultMale|PriorityList ; 2|SpecialList|Keep|SpecialList");

var kindXml = XElement.Parse(PresetSerializer.Serialize(kindFile));
Check($"{FileRule}: текст файла — корень Preset с атрибутом версии и элементами скоупа, типа и контента; Source не пишется",
    $"{kindXml.Name.LocalName}|{(string?)kindXml.Attribute("Version")}|{string.Join(",", kindXml.Elements().Select(e => e.Name.LocalName))}|{kindXml.ToString().Contains("Source")}",
    "Preset|2|Scope,Type,Content|False");

var kindContent = Content(kindFile);
var allContent = Content(allFile);
var priorityContent = Content(priorityFile);
var specialContent = Content(specialFile);
Check($"{FileRule}: контент — сериализованная модель контента: у вида — имя вида, возраст, списки и особые правила; у всех — элемент Kind на вид; у списков — правила",
    $"{kindContent.Name.LocalName}|{(string?)kindContent.Attribute("AnimalDefName")}|{string.Join(",", kindContent.Elements().Select(e => e.Name.LocalName))} ; " +
    $"{allContent.Name.LocalName}|{string.Join(",", allContent.Elements().Select(e => e.Name.LocalName))} ; " +
    $"{priorityContent.Name.LocalName}|{string.Join(",", priorityContent.Elements().Select(e => e.Name.LocalName))} ; " +
    $"{specialContent.Name.LocalName}|{string.Join(",", specialContent.Elements().Select(e => e.Name.LocalName))}",
    "V2KindPreset|Cow|Preferences,PriorityRulesAdultMale,PriorityRulesYoungMale,PriorityRulesAdultFemale,PriorityRulesYoungFemale,ProtectRules,ForceCullRules ; " +
    "V2AllKindsPreset|Kind,Kind ; PriorityList|Rules ; SpecialList|List,Rules");

var kindText = PresetSerializer.Serialize(kindFile);
var wrapper = PresetSerializer.Deserialize(kindText);
var kindBack = wrapper is null ? null : PresetSerializer.DeserializeContent<V2KindPreset>(wrapper, wrapper.Type);
var kindDto = new V2KindPresetConverter().ToModel(kindFile)!;
Check($"{FileRule}: чтение в два шага — Deserialize даёт обёртку, DeserializeContent по типу обёртки — модель контента",
    wrapper is null ? "null" : $"{Brief(wrapper)}|{kindBack?.AnimalDefName}|{(kindBack is null ? "null" : TellList(kindDto.Priorities.PriorityRulesYoungFemale))}",
    "2|Kind||Kind|Cow|Training:False:Tameness, Bond");
Check($"{FileRule}: контент с чужим именем типа не читается — null", PresetSerializer.DeserializeContent<V2KindPreset>(wrapper!, "PriorityList") is null, true);
Log.Errors.Clear();
Check($"{FileRule}: текст с иным корнем — не файл текущего формата: null, без ошибки в логе",
    (PresetSerializer.Deserialize("<SlaughterPreset><Kind animal=\"Cow\" /></SlaughterPreset>") is null, Log.Errors.Count), (true, 0));

Console.WriteLine("чтение версий: 2 — конвертером V2, новее — не читается с предупреждением, 1 — через Legacy");
string Legacy<T>(T dto)
{
    var sb = new StringBuilder();
    using (var writer = new StringWriter(sb))
    {
        PresetSectionSerialization.GetSerializer(typeof(T)).Serialize(writer, dto);
    }
    return sb.ToString();
}

XmlElement Section(string xml)
{
    var document = new XmlDocument();
    document.LoadXml(xml);
    return document.DocumentElement!;
}

ConditionDto Cond(string type, bool has = true) => new() { type = type, has = has, inheritMode = "" };

LegacyKindDto MainKind(string animal, string male = "OldestFirst", string female = "OldestFirst", string maleYoung = "OldestFirst",
    string femaleYoung = "OldestFirst", List<ConditionDto>? adultMale = null, List<ConditionDto>? youngMale = null, List<ConditionDto>? adultFemale = null,
    List<ConditionDto>? youngFemale = null, params XmlElement[] sections) => new()
{
    animal = animal, malePref = male, femalePref = female, maleYoungPref = maleYoung, femaleYoungPref = femaleYoung,
    PrioAdultMale = adultMale, PrioYoungMale = youngMale, PrioAdultFemale = adultFemale, PrioYoungFemale = youngFemale,
    IntegrationSections = [.. sections]
};

LegacyPresetDto MainFile(params LegacyKindDto[] kinds) => new() { Kinds = [.. kinds] };
var keepSection = Section("<atsTraits><KeepTraits><Trait trait=\"AnimalTrait_Stubborn\" keepCount=\"2\" /></KeepTraits></atsTraits>");
var cullSection = Section("<atsTraits><ForceCullTraits><Trait trait=\"AnimalTrait_Stubborn\" /></ForceCullTraits></atsTraits>");
// Every kind of a sample carries a section: the ATS legacy reader asks each kind for its section or its flat lists (a kind
// with neither makes the reading of the whole file fail — a finding of this harness, reported with the task).
var emptySection = Section("<atsTraits />");

// Main's file of all kinds: Cow with sexes — an age and two lists; Lumen without sexes — what the females' lists held was its own.
var mainText = Legacy(MainFile(
    MainKind("Cow", male: "YoungestFirst", adultMale: [Cond("Bond"), Cond("Pregnancy", has: false)], youngFemale: [Cond("Pregnancy")], sections: [keepSection]),
    MainKind("Lumen", female: "YoungestFirst", femaleYoung: "YoungestFirst", adultMale: [Cond("Pregnancy")], youngMale: [Cond("Bond")],
        adultFemale: [Cond("Bond"), Cond("Pregnancy", has: false)], youngFemale: [Cond("Pregnancy")], sections: [emptySection])));
var conditionsText = Legacy(new ConditionPresetDto { bucket = "AdultMale", conditions = [Cond("Bond"), Cond("Pregnancy", has: false)] });
var mainListText = Legacy(MainFile(MainKind("Cow", sections: [keepSection])));
var mainCullText = Legacy(MainFile(MainKind("Cow", sections: [cullSection])));

var v2 = PresetRepository.ReadKindSettings(Entry("v2 one", kindText, PresetScope.Kind), cow);
Check($"{VersionsRule}: файл версии 2 читается конвертером версии 2 — через репозиторий", v2 is null ? "null" : TellList(v2.Priorities.PriorityRulesYoungFemale), "Training:False:Tameness, Bond");
var newerText = kindText.Replace("Version=\"2\"", "Version=\"3\"");
Log.Errors.Clear();
Check($"{VersionsRule}: файл более новой версии — Deserialize даёт null и пишет предупреждение в лог",
    (PresetSerializer.Deserialize(newerText) is null, Log.Errors.Count, Log.Errors.FirstOrDefault()?.Contains("newer") ?? false), (true, 1, true));
Log.Errors.Clear();
Check($"{VersionsRule}: файл более новой версии через репозиторий — null",
    (PresetRepository.ReadKindSettings(Entry("v3 one", newerText, PresetScope.Kind), cow) is null, Log.Errors.Count(error => !error.Contains("newer"))), (true, 0));
Log.Errors.Clear();

var mainEntry = Entry("main one", mainText, PresetScope.All);
var mainKinds = PresetRepository.ReadAllKindsSettings(mainEntry)?.Kinds ?? new List<KindPreset>();
Check($"{VersionsRule}: файл main читает конвертер версии 1 всех настроек (V1AllKindsPresetConverter) — виды и возраст, срез вида без пола приведён к его корзинам",
    string.Join(", ", mainKinds.Select(k => $"{k.AnimalDefName}:{TellPrefs(k.Preferences)}")),
    "Cow:YoungestFirst/OldestFirst/OldestFirst/OldestFirst/OldestFirst/OldestFirst, Lumen:OldestFirst/OldestFirst/OldestFirst/OldestFirst/YoungestFirst/YoungestFirst");
var mainKind = PresetRepository.ReadKindSettings(Entry("main kind", mainText, PresetScope.Kind), cow);
Check($"{VersionsRule}: файл main читает конвертер версии 1 вида (V1KindPresetConverter): первый срез файла — списки из условий, возраст, спец-правила",
    mainKind is null ? "null" : $"{mainKind.AnimalDefName}|{TellList(mainKind.Priorities.PriorityRulesAdultMale)}|{mainKind.Preferences.MalePref}|{TellSpecials(mainKind.ProtectRules)}",
    "Cow|Bond, Pregnancy:False|YoungestFirst|TraitProtectRulePreset");
var conditions = PresetRepository.ReadPriorityList(Entry("conditions one", conditionsText, PresetScope.PriorityList, "AdultMale"), cow, RuleBucket.AdultMale);
Check($"{VersionsRule}: файл списка условий main читает конвертер версии 1 списка (V1PriorityListPresetConverter)", conditions is null ? "null" : TellList(conditions.Rules), "Bond, Pregnancy:False");
// The player's case (ASM-0141): a version-1 conditions list naming a trait of Animal Traits System with the mod off —
// the trait does not resolve, the entry comes with an empty name, and applying it throws no exception.
var goneConditionsText = Legacy(new ConditionPresetDto { bucket = "AdultMale", conditions = [new ConditionDto { type = "Trait", has = true, trait = "AnimalTrait_Gone", inheritMode = "" }] });
var goneConditions = PresetRepository.ReadPriorityList(Entry("conditions gone", goneConditionsText, PresetScope.PriorityList, "AdultMale"), cow, RuleBucket.AdultMale);
Check($"{VersionsRule}: файл списка условий версии 1 с чертой, которой нет в игре (Animal Traits System выключен), читается с записью без имени и применяется без исключения — список пуст",
    (goneConditions is null ? "null" : TellList(goneConditions.Rules), Thrown(() => settings.FromPreset(goneConditions?.Rules ?? [], (true, true))), Show(settings, true, true)),
    ("Trait:True:", "", ""));
var mixedConditionsText = Legacy(new ConditionPresetDto { bucket = "AdultMale", conditions = [Cond("Bond"), new ConditionDto { type = "Trait", has = true, trait = "AnimalTrait_Gone", inheritMode = "" }] });
Check($"{VersionsRule}: тот же файл с живой записью — соседняя запись приходит, без исключения",
    (Thrown(() => settings.FromPreset(PresetRepository.ReadPriorityList(Entry("conditions mixed", mixedConditionsText, PresetScope.PriorityList, "AdultMale"), cow, RuleBucket.AdultMale)?.Rules ?? [], (true, true))), Show(settings, true, true)),
    ("", "BondPriorityRule"));
var mainList = PresetRepository.ReadSpecialList(Entry("keep one", mainListText, PresetScope.SpecialList, "Keep"), cow, SpecialListKind.Protect);
Check($"{VersionsRule}: файл особого списка main (носитель одного вида) читает конвертер версии 1 списка (V1SpecialListPresetConverter)",
    mainList is null ? "null" : $"{mainList.List}|{TellSpecials(mainList.Rules)}", "Protect|TraitProtectRulePreset");
Check($"{VersionsRule}: версия 1 только читается — ToFile конвертеров V1 бросает NotSupportedException",
    $"{RefusesToWrite(() => new V1AllKindsPresetConverter().ToFile(allPreset, PresetScope.All))} {RefusesToWrite(() => new V1KindPresetConverter().ToFile(cowSlice, PresetScope.Kind))} " +
    $"{RefusesToWrite(() => new V1PriorityListPresetConverter().ToFile(priorityPreset, PresetScope.PriorityList))} {RefusesToWrite(() => new V1SpecialListPresetConverter().ToFile(specialPreset, PresetScope.SpecialList))}",
    "True True True True");
Log.Errors.Clear();
var alien = Entry("alien one", "<Something><x /></Something>", PresetScope.All);
Check($"{VersionsRule}: корень не из тех семейств — все чтения репозитория дают null, без ошибки",
    $"{PresetRepository.ReadAllKindsSettings(alien) is null} {PresetRepository.ReadKindSettings(alien, cow) is null} {PresetRepository.ReadPriorityList(alien, cow, RuleBucket.AdultMale) is null} {PresetRepository.ReadSpecialList(alien, cow, SpecialListKind.Protect) is null} {Log.Errors.Count}",
    "True True True True 0");
Log.Errors.Clear();
var ghost = new PresetEntry { name = "ghost one", path = Path.Combine(files, "missing", "ghost one.xml"), scope = PresetScope.Kind };
Check($"{VersionsRule}: файл пресета не найден — чтение даёт null и ошибку в логе с именем пресета",
    (PresetRepository.ReadKindSettings(ghost, cow) is null, Log.Errors.Count(error => error.Contains("ghost one"))), (true, 1));
Log.Errors.Clear();

Console.WriteLine("смена Settings-DTO: файл не меняется, недостающие поля DTO берут по умолчанию");
const string Xsi = "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"";
PriorityListPreset ReadList(string content) => new V2PriorityListPresetConverter().ToModel(new PresetFile { Version = 2, Scope = PresetScope.PriorityList, Type = "PriorityList", Content = content })!;
string Form(PresetFile file, string content) => string.Join(" ; ", (content is null ? Content(file) : XElement.Parse(content)).Descendants("Rule").Select(e => $"{e.Attributes().FirstOrDefault(a => a.Name.LocalName == "type")?.Value}:{string.Join(",", e.Elements().Select(c => c.Name.LocalName))}"));
var writtenEarlier = $"<PriorityList {Xsi}><Rules><Rule xsi:type=\"Bond\"><Has>true</Has></Rule><Rule xsi:type=\"Pregnancy\"><Has>false</Has></Rule></Rules></PriorityList>";
var withoutField = ReadList($"<PriorityList {Xsi}><Rules><Rule xsi:type=\"Pregnancy\" /><Rule xsi:type=\"Bond\" /></Rules></PriorityList>");
Check($"{DtoRule}: файл без полей правила (Pregnancy и Bond без Has) читается: поля DTO — по умолчанию, без ошибки",
    ($"{TellList(withoutField.Rules)}", Log.Errors.Count), ("Pregnancy:False, Bond", 0));
// The And-clause's second source of a record without a name (ASM-0141): a file of the current version whose trait rule
// has no Trait field — the reader copies the field as it is, the record comes with a null name, as from the version-1
// file of a list naming a trait of Animal Traits System with the mod off. The special list's condition is the same.
Log.Errors.Clear();
var traitNoName = ReadList($"<PriorityList {Xsi}><Rules><Rule xsi:type=\"Trait\"><Has>true</Has></Rule><Rule xsi:type=\"Bond\" /></Rules></PriorityList>");
Check($"{DtoRule}: файл текущей версии с правилом черты без атрибута Trait читается в запись без имени, без ошибки — применение без исключения, сосед приходит",
    ($"{TellList(traitNoName.Rules)}", Log.Errors.Count, Thrown(() => settings.FromPreset(traitNoName.Rules, (true, true))), Show(settings, true, true)),
    ("Trait:True:, Bond", 0, "", "BondPriorityRule"));
var traitNoNameAlone = ReadList($"<PriorityList {Xsi}><Rules><Rule xsi:type=\"Trait\"><Has>true</Has></Rule></Rules></PriorityList>");
Check($"{DtoRule}: тот же файл с одной записью без имени — список пуст, без исключения",
    ($"{TellList(traitNoNameAlone.Rules)}", Thrown(() => settings.FromPreset(traitNoNameAlone.Rules, (true, true))), Show(settings, true, true)),
    ("Trait:True:", "", ""));
var cullNoName = new V2SpecialListPresetConverter().ToModel(new PresetFile
{
    Version = 2, Scope = PresetScope.SpecialList, Type = "SpecialList",
    Content = $"<SpecialList {Xsi}><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\"><Condition xsi:type=\"TraitCondition\"><Has>true</Has></Condition></Rule><Rule xsi:type=\"ConditionCull\"><Condition xsi:type=\"PregnancyCondition\"><Has>true</Has></Condition></Rule></Rules></SpecialList>"
})!;
cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
Check($"{DtoRule}: то же в особом списке — условие черты без атрибута Trait читается в запись без имени, без ошибки — применение без исключения, сосед приходит",
    ($"{TellSpecials(cullNoName.Rules)}", Log.Errors.Count, Thrown(() => cullSet.FromPreset(cullNoName, null)), TellSet(cullSet)),
    ("Cull[Trait:True:], Cull[Pregnancy:True]", 0, "", "1|PregnancyCondition"));
var cullNoNameAlone = new V2SpecialListPresetConverter().ToModel(new PresetFile
{
    Version = 2, Scope = PresetScope.SpecialList, Type = "SpecialList",
    Content = $"<SpecialList {Xsi}><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\"><Condition xsi:type=\"TraitCondition\"><Has>true</Has></Condition></Rule></Rules></SpecialList>"
})!;
cullSet = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
Check($"{DtoRule}: тот же список с одной записью без имени — список пуст, без исключения",
    ($"{TellSpecials(cullNoNameAlone.Rules)}", Thrown(() => cullSet.FromPreset(cullNoNameAlone, null)), TellSet(cullSet)),
    ("Cull[Trait:True:]", "", "0|"));
var earlier = ReadList(writtenEarlier);
var todayFile = new V2PriorityListPresetConverter().ToFile(new PriorityListPreset { Rules = [new BondRulePreset { Has = true }, new PregnancyRulePreset { Has = false }] }, PresetScope.PriorityList);
var today = new V2PriorityListPresetConverter().ToModel(todayFile)!;
Check($"{DtoRule}: файл, записанный раньше (строка-эталон), читается теми же DTO, что даёт сегодняшняя запись", $"{TellList(earlier.Rules)} = {TellList(today.Rules)}", "Bond, Pregnancy:False = Bond, Pregnancy:False");
var todayForm = Form(todayFile, null);
Check($"{DtoRule}: файловая модель не меняется — сегодняшняя запись даёт те же элементы Rule с теми же полями, что строка-эталон",
    $"{Form(todayFile, writtenEarlier)} = {todayForm}", "Bond:Has ; Pregnancy:Has = Bond:Has ; Pregnancy:Has");

Console.WriteLine("смена файловой модели: версия 2 пишется и читается, 1 только читается, прочих конвертеров нет");
Check($"{ModelRule}: текущая версия формата — 2", PresetFormat.CurrentVersion, 2);
Check($"{ModelRule}: конвертеры версии 2 пишут и читают — модель через файл та же",
    $"{new V2KindPresetConverter().ToModel(kindFile)!.AnimalDefName}|{TellList(new V2PriorityListPresetConverter().ToModel(priorityFile)!.Rules)}|{new V2SpecialListPresetConverter().ToModel(specialFile)!.List}|{new V2AllKindsPresetConverter().ToModel(allFile)!.Kinds.Count}",
    "Cow|Disease:True:Flu, Trait:True:AnimalTrait_Stubborn|Protect|2");
Check($"{ModelRule}: модели и конвертеры прежних версий остались — файлы версий 1 и 2 читаются оба",
    $"{(mainKind is null ? "null" : mainKind.AnimalDefName)}|{(v2 is null ? "null" : v2.AnimalDefName)}", "Cow|Cow");
Check($"{ModelRule}: версии 0 и 3 — конвертера нет: null", $"{PresetRepository.ReadKindSettings(Entry("v0 one", kindText.Replace("Version=\"2\"", "Version=\"0\""), PresetScope.Kind), cow) is null} {PresetRepository.ReadKindSettings(Entry("v3 two", newerText, PresetScope.Kind), cow) is null}", "True True");
Log.Errors.Clear();
Check($"{ModelRule}: версия 1 только читается — её конвертер не пишет", RefusesToWrite(() => new V1AllKindsPresetConverter().ToFile(allPreset, PresetScope.All)), true);

Console.WriteLine("дополнение невыпущенной версии: файл версии 2 без полей вида без пола читается");
// The content of a version-2 file as an earlier build wrote it, before the kinds without a sex had their fields.
var beforeSexless = $"<V2KindPreset AnimalDefName=\"Cow\" {Xsi}><Preferences MalePref=\"YoungestFirst\" FemalePref=\"OldestFirst\" MaleYoungPref=\"OldestFirst\" FemaleYoungPref=\"OldestFirst\" /><PriorityRulesAdultMale><Rule xsi:type=\"Disease\"><Has>true</Has><Disease>Flu</Disease></Rule></PriorityRulesAdultMale><PriorityRulesYoungMale /><PriorityRulesAdultFemale /><PriorityRulesYoungFemale /><ProtectRules /><ForceCullRules /></V2KindPreset>";
var beforeModel = new V2KindPresetConverter().ToModel(new PresetFile { Version = 2, Scope = PresetScope.Kind, Type = "Kind", Content = beforeSexless })!;
var beforeWrapper = PresetSerializer.Deserialize(PresetSerializer.Serialize(new PresetFile { Version = 2, Scope = PresetScope.Kind, Type = "Kind", Content = beforeSexless }))!;
Check($"{UnreleasedRule}: списки вида без пола пусты", $"{TellList(beforeModel.Priorities.PriorityRulesAdultSexless)}|{TellList(beforeModel.Priorities.PriorityRulesYoungSexless)}", "|");
Check($"{UnreleasedRule}: возраст его корзин — значение по умолчанию", $"{beforeModel.Preferences.SexlessPref}|{beforeModel.Preferences.SexlessYoungPref}|{default(SlaughterPreference)}", "OldestFirst|OldestFirst|OldestFirst");
Check($"{UnreleasedRule}: версия файла осталась 2, остальное прочитано", $"{beforeWrapper.Version}|{beforeModel.AnimalDefName}|{TellList(beforeModel.Priorities.PriorityRulesAdultMale)}|{beforeModel.Preferences.MalePref}", "2|Cow|Disease:True:Flu|YoungestFirst");

Console.WriteLine("файл main и вид без пола");
// Main's file of a kind without sexes: its working lists and directions were the females' when it was written.
var lumenMainText = Legacy(MainFile(MainKind("Lumen", male: "YoungestFirst", maleYoung: "YoungestFirst", female: "YoungestFirst", femaleYoung: "YoungestFirst",
    adultMale: [Cond("Pregnancy")], youngMale: [Cond("Bond")], adultFemale: [Cond("Bond"), Cond("Pregnancy", has: false)], youngFemale: [Cond("Pregnancy")], sections: [emptySection])));
var cowMainText = Legacy(MainFile(MainKind("Cow", male: "YoungestFirst", adultMale: [Cond("Bond"), Cond("Pregnancy", has: false)], sections: [emptySection])));
var goneMainText = Legacy(MainFile(MainKind("Gone", female: "YoungestFirst", adultFemale: [Cond("Bond")], sections: [emptySection])));
var lumenSliceV1 = PresetRepository.ReadKindSettings(Entry("lumen main", lumenMainText, PresetScope.Kind), lumen)!;
Check($"{MainSexlessRule}: срез вида без пола — его две корзины получают списки женских корзин файла того же возраста",
    $"{TellList(lumenSliceV1.Priorities.PriorityRulesAdultSexless)}|{TellList(lumenSliceV1.Priorities.PriorityRulesYoungSexless)}", "Bond, Pregnancy:False|Pregnancy:True");
Check($"{MainSexlessRule}: и направления возраста женских корзин того же возраста", $"{lumenSliceV1.Preferences.SexlessPref}|{lumenSliceV1.Preferences.SexlessYoungPref}", "YoungestFirst|YoungestFirst");
Check($"{MainSexlessRule}: женские и мужские корзины пусты и по умолчанию",
    $"{TellList(lumenSliceV1.Priorities.PriorityRulesAdultMale)}/{TellList(lumenSliceV1.Priorities.PriorityRulesYoungMale)}/{TellList(lumenSliceV1.Priorities.PriorityRulesAdultFemale)}/{TellList(lumenSliceV1.Priorities.PriorityRulesYoungFemale)}|{TellPrefs(lumenSliceV1.Preferences)}",
    "///|OldestFirst/OldestFirst/OldestFirst/OldestFirst/YoungestFirst/YoungestFirst");
var currentSlice = new V2KindPresetConverter().ToModel(new V2KindPresetConverter().ToFile(new KindPreset
{
    AnimalDefName = "Lumen",
    Priorities = new PrioritySettingsPreset { PriorityRulesAdultSexless = [new BondRulePreset(), new PregnancyRulePreset { Has = false }], PriorityRulesYoungSexless = [new PregnancyRulePreset { Has = true }] }
}, PresetScope.Kind))!;
Check($"{MainSexlessRule}: срез такой, как у пресета текущей версии, сохранённого с этого вида", $"{TellBuckets(lumenSliceV1.Priorities)} = {TellBuckets(currentSlice.Priorities)}",
    $"{TellBuckets(currentSlice.Priorities)} = {TellBuckets(currentSlice.Priorities)}");
var cowSliceV1 = PresetRepository.ReadKindSettings(Entry("cow main", cowMainText, PresetScope.Kind), cow)!;
Check($"{MainSexlessRule}: вид с полом читается как прежде — свои списки и возраст", $"{cowSliceV1.AnimalDefName}|{TellList(cowSliceV1.Priorities.PriorityRulesAdultMale)}|{cowSliceV1.Preferences.MalePref}", "Cow|Bond, Pregnancy:False|YoungestFirst");
var goneSliceV1 = PresetRepository.ReadKindSettings(Entry("gone main", goneMainText, PresetScope.Kind), cow)!;
Check($"{MainSexlessRule}: вид, которого игра больше не знает, читается как прочитано", $"{goneSliceV1.AnimalDefName}|{TellList(goneSliceV1.Priorities.PriorityRulesAdultFemale)}|{goneSliceV1.Preferences.FemalePref}|{TellList(goneSliceV1.Priorities.PriorityRulesAdultSexless)}", "Gone|Bond|YoungestFirst|");
var sexlessBucket = PresetRepository.ReadPriorityList(Entry("lumen all", lumenMainText, PresetScope.All), lumen, RuleBucket.AdultSexless);
Check($"{MainSexlessRule}: срез корзины AdultSexless из пресета Kind/All берётся из женской взрослой файла", sexlessBucket is null ? "null" : TellList(sexlessBucket.Rules), "Bond, Pregnancy:False");
var cowToLumen = PresetRepository.ReadKindSettings(Entry("cow to lumen", cowMainText, PresetScope.Kind), lumen)!;
var sexlessTarget = new SlaughterSettings().GetKindSettings(lumen);
sexlessTarget.FromPreset(cowToLumen, lumen);
Check($"{MainSexlessRule}: файл main вида с полом, применённый к виду без пола, не заполняет ни одного списка вида",
    $"{sexlessTarget.ToPreset(lumen).AnimalDefName}|{TellBuckets(sexlessTarget.prioritySettings.ToPreset(null))}",
    "Lumen|AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0 AdultSexless=0 YoungSexless=0");

// Main's file of a kind without a sex as an earlier build wrote it — a literal, not what today's DTOs give through the legacy
// serializer: a renamed field of the DTOs breaks that writer and the reader alike, and the files built above stay green, while
// this one stops reading. The kind carries a protection section of the ATS integration and a condition list in every bucket.
const string earlyMainText = """<SlaughterPreset><Kind animal="Lumen"><malePref>YoungestFirst</malePref><femalePref>YoungestFirst</femalePref><maleYoungPref>YoungestFirst</maleYoungPref><femaleYoungPref>YoungestFirst</femaleYoungPref><PrioAdultMale><Cond type="Pregnancy" has="true" inheritMode="" /></PrioAdultMale><PrioYoungMale><Cond type="Bond" has="true" inheritMode="" /></PrioYoungMale><PrioAdultFemale><Cond type="Bond" has="true" inheritMode="" /><Cond type="Pregnancy" has="false" inheritMode="" /></PrioAdultFemale><PrioYoungFemale><Cond type="Pregnancy" has="true" inheritMode="" /></PrioYoungFemale><atsTraits><KeepTraits><Trait trait="AnimalTrait_Stubborn" keepCount="2" /></KeepTraits></atsTraits></Kind></SlaughterPreset>""";
var earlySlice = PresetRepository.ReadKindSettings(Entry("early main", earlyMainText, PresetScope.Kind), lumen)!;
Check($"{VersionsRule}: файл main ранней сборки (буквальная строка, не файл сегодняшних DTO) читает конвертер версии 1 вида — имя вида, возраст, спец-правила секции atsTraits",
    $"{earlySlice.AnimalDefName}|{TellPrefs(earlySlice.Preferences)}|{TellSpecials(earlySlice.ProtectRules)}",
    "Lumen|OldestFirst/OldestFirst/OldestFirst/OldestFirst/YoungestFirst/YoungestFirst|TraitProtectRulePreset");
Check($"{VersionsRule}: он же — конвертером версии 1 всех настроек (V1AllKindsPresetConverter): один вид с его возрастом и спец-правилами",
    string.Join(", ", (PresetRepository.ReadAllKindsSettings(Entry("early all", earlyMainText, PresetScope.All))?.Kinds ?? []).Select(k => $"{k.AnimalDefName}:{TellPrefs(k.Preferences)}:{k.ProtectRules.Count}")),
    "Lumen:OldestFirst/OldestFirst/OldestFirst/OldestFirst/YoungestFirst/YoungestFirst:1");
Check($"{MainSexlessRule}: срез вида без пола буквального файла main — обе его корзины с женскими списками того же возраста",
    $"{TellList(earlySlice.Priorities.PriorityRulesAdultSexless)}|{TellList(earlySlice.Priorities.PriorityRulesYoungSexless)}", "Bond, Pregnancy:False|Pregnancy:True");
Check($"{MainSexlessRule}: срез корзины YoungSexless из пресета Kind/All берётся из женской молодой файла",
    TellList(PresetRepository.ReadPriorityList(Entry("early all sexless", earlyMainText, PresetScope.All), lumen, RuleBucket.YoungSexless)?.Rules ?? []), "Pregnancy:True");

Console.WriteLine("нет среза: репозиторий");
var allEntry = Entry("all slice", PresetSerializer.Serialize(allFile), PresetScope.All);
var hen = Kind("Hen");
Check($"{NoSliceRule}: пресет All без этого вида — среза нет (null); с видом — срез вида",
    $"{PresetRepository.ReadKindSettings(allEntry, hen) is null}|{PresetRepository.ReadKindSettings(allEntry, cow)?.AnimalDefName}", "True|Cow");
var emptySliceText = PresetSerializer.Serialize(new V2KindPresetConverter().ToFile(new KindPreset { AnimalDefName = "Cow" }, PresetScope.Kind));
var sliceEntry = Entry("slice empty", emptySliceText, PresetScope.Kind);
Check($"{NoSliceRule}: пустой срез правил не читается — ReadPriorityList даёт null", PresetRepository.ReadPriorityList(sliceEntry, cow, RuleBucket.AdultMale) is null, true);
Check($"{NoSliceRule}: пустой список особых правил не читается — ReadSpecialList даёт null", PresetRepository.ReadSpecialList(sliceEntry, cow, SpecialListKind.Protect) is null, true);
Check($"{NoSliceRule}: вид вне пресета — и его списки не читаются", $"{PresetRepository.ReadPriorityList(allEntry, hen, RuleBucket.AdultMale) is null} {PresetRepository.ReadSpecialList(allEntry, hen, SpecialListKind.Protect) is null}", "True True");

Console.WriteLine("All: настройки настроенных видов карты");
var map = new ASM_MapComp(new Map()).settings;
var cowSettings = map.GetKindSettings(cow);
_ = map.GetKindSettings(lumen);
cowSettings.prioritySettings.Add(RuleBucket.AdultMale, new BondPriorityRule());
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
Check($"{AllRule}: ToPreset — только настроенные виды: вид с правилом и своим направлением возраста в пресете, вид без настроек — нет",
    string.Join(",", map.ToPreset().Kinds.Select(k => k.AnimalDefName)), "Cow");
Check($"{AllRule}: файл — элемент Kind на каждый вид пресета; читается тем же конвертером версии 2",
    $"{string.Join(",", allContent.Elements().Select(e => (string?)e.Attribute("AnimalDefName")))} ; {string.Join(",", new V2AllKindsPresetConverter().ToModel(allFile)!.Kinds.Select(k => k.AnimalDefName))}",
    "Cow,Lumen ; Cow,Lumen");
Log.Errors.Clear();
map.FromPreset(new AllKindsPreset { Kinds = [new KindPreset { AnimalDefName = "Gone" }, cowSlice] });
Check($"{AllRule}: FromPreset — вид, которого игра не знает, пропускает: без ошибки, настроек ему не завелось; вид вне пресета не тронут",
    (Log.Errors.Count, map.AllKindSettings.Keys.Any(d => d.defName == "Gone"), string.Join(",", map.AllKindSettings.Keys.OrderBy(d => d.defName, StringComparer.Ordinal).Select(d => d.defName))),
    (0, false, "Cow,Lumen"));
Console.WriteLine("      (на замене игры DefDatabase.GetNamed всегда промахивается — замена настроек известного вида проверена у KindSettings.FromPreset в правиле «Kind»)");

Console.WriteLine("Kind: настройки одного вида");
var one = new ASM_MapComp(new Map()).settings.GetKindSettings(cow);
one.preferenceSettings.Set(RuleBucket.AdultMale, SlaughterPreference.YoungestFirst);
one.prioritySettings.Add(RuleBucket.AdultMale, new DiseasePriorityRule { disease = flu });
one.prioritySettings.Add(RuleBucket.YoungFemale, new TrainingPriorityRule { trainable = tameness });
one.specialRules.protectRules.Add([new ConditionProtectRule(Protect(new PregnancyConditionPreset { Has = true }, 2))]);
var kindPreset = one.ToPreset(cow);
Check($"{KindRule}: ToPreset вида с полом — имя вида, возраст, шесть корзин (заполнены его; вида без пола пусты), оба списка особых правил",
    $"{kindPreset.AnimalDefName}|{TellPrefs(kindPreset.Preferences)}|{TellBuckets(kindPreset.Priorities)}|{kindPreset.ProtectRules.Count}/{kindPreset.ForceCullRules.Count}",
    "Cow|YoungestFirst/OldestFirst/OldestFirst/OldestFirst/OldestFirst/OldestFirst|AdultMale=1 YoungMale=0 AdultFemale=0 YoungFemale=1 AdultSexless=0 YoungSexless=0|1/0");
var lumenOne = new ASM_MapComp(new Map()).settings.GetKindSettings(lumen);
lumenOne.prioritySettings.Add(RuleBucket.AdultSexless, new BondPriorityRule());
lumenOne.prioritySettings.Add(RuleBucket.YoungSexless, new DiseasePriorityRule { disease = flu });
lumenOne.preferenceSettings.Set(RuleBucket.AdultSexless, SlaughterPreference.YoungestFirst);
var lumenPreset = lumenOne.ToPreset(lumen);
Check($"{KindRule}: виду без пола ToPreset даёт его две корзины — прочие пусты", TellBuckets(lumenPreset.Priorities), "AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0 AdultSexless=1 YoungSexless=1");
// The preset is taken; then the kind gets rules of its own the preset does not hold.
one.prioritySettings.Add(RuleBucket.YoungMale, new BondPriorityRule());
one.specialRules.forceCullRules.Add([new ConditionCullRule(Cull(new PregnancyConditionPreset { Has = true }))]);
one.FromPreset(kindPreset, cow);
Check($"{KindRule}: FromPreset заменяет настройки вида: прежнее правило ушло, списки, возраст и особые правила — из пресета",
    $"{TellList(one.prioritySettings.ToPreset(cow).PriorityRulesAdultMale)}|{TellBuckets(one.prioritySettings.ToPreset(cow))}|{one.preferenceSettings.Get(RuleBucket.AdultMale)}|{one.specialRules.protectRules.Count}/{one.specialRules.forceCullRules.Count}",
    "Disease:True:Flu|AdultMale=1 YoungMale=0 AdultFemale=0 YoungFemale=1 AdultSexless=0 YoungSexless=0|YoungestFirst|1/0");
// All six buckets live in a kind's settings; the preset fills the kind's own, the others are emptied with the rest.
lumenOne.prioritySettings.FromPreset([new BondRulePreset()], RuleBucket.AdultMale);
lumenOne.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
lumenOne.FromPreset(lumenPreset, lumen);
Check($"{KindRule}: виду без пола приходят только его корзины — прочие пусты и по умолчанию, как у его пресета",
    $"{TellBuckets(lumenOne.prioritySettings.ToPreset(null))}|{TellPrefs(lumenOne.preferenceSettings.ToPreset(null))}",
    "AdultMale=0 YoungMale=0 AdultFemale=0 YoungFemale=0 AdultSexless=1 YoungSexless=1|OldestFirst/OldestFirst/OldestFirst/OldestFirst/YoungestFirst/OldestFirst");

Console.WriteLine("Kind — файл вида без пола: элементы списков вида без пола — только с правилами, атрибуты возраста — всегда");
Check($"{SexlessFileRule}: файл вида с полом — без элементов списков вида без пола; атрибуты SexlessPref и SexlessYoungPref пишутся всегда",
    $"{kindContent.Element("PriorityRulesAdultSexless") is null} {kindContent.Element("PriorityRulesYoungSexless") is null} {string.Join(",", kindContent.Element("Preferences")!.Attributes().Select(a => a.Name.LocalName))}",
    "True True MalePref,FemalePref,MaleYoungPref,FemaleYoungPref,SexlessPref,SexlessYoungPref");
var lumenFile = new V2KindPresetConverter().ToFile(lumenPreset, PresetScope.Kind);
var lumenContent = Content(lumenFile);
Check($"{SexlessFileRule}: вид без пола с правилами — оба элемента в файле, каждый со своими Rule; возраст его корзин — атрибутами",
    $"{lumenContent.Element("PriorityRulesAdultSexless")?.Elements("Rule").Count()} {lumenContent.Element("PriorityRulesYoungSexless")?.Elements("Rule").Count()} {(string?)lumenContent.Element("Preferences")!.Attribute("SexlessPref")}",
    "1 1 YoungestFirst");
var lumenBack = new V2KindPresetConverter().ToModel(lumenFile)!;
var cowBack = new V2KindPresetConverter().ToModel(kindFile)!;
Check($"{SexlessFileRule}: читаются назад: списки вида без пола — те, возраст его корзин — тот; у вида с полом списки без пола пусты",
    $"{TellList(lumenBack.Priorities.PriorityRulesAdultSexless)}|{TellList(lumenBack.Priorities.PriorityRulesYoungSexless)}|{lumenBack.Preferences.SexlessPref}|{cowBack.Priorities.PriorityRulesAdultSexless.Count}/{cowBack.Priorities.PriorityRulesYoungSexless.Count}",
    "Bond|Disease:True:Flu|YoungestFirst|0/0");

Console.WriteLine("PriorityList: упорядоченный список правил корзины");
Check($"{ListRule}: ToFile — правила в порядке списка, корзина — в файле",
    $"{TellList(new V2PriorityListPresetConverter().ToModel(priorityFile)!.Rules)}|{(string?)XElement.Parse(PresetSerializer.Serialize(priorityFile)).Element("Bucket")}",
    "Disease:True:Flu, Trait:True:AnimalTrait_Stubborn|AdultMale");
Check($"{ListRule}: ReadPriorityList пресета своего скоупа возвращает тот же порядок",
    TellList(PresetRepository.ReadPriorityList(Entry("list two", PresetSerializer.Serialize(priorityFile), PresetScope.PriorityList, "AdultMale"), cow, RuleBucket.AdultMale)?.Rules ?? []), "Disease:True:Flu, Trait:True:AnimalTrait_Stubborn");

Console.WriteLine("SpecialList: правила только своего списка");
var protectSet = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
protectSet.Add([new ConditionProtectRule(Protect(new PregnancyConditionPreset { Has = true }, 3))]);
Check($"{SpecialRule}: ToPreset — правила только своего списка, список назван",
    $"{protectSet.ToPreset().List}|{TellSpecials(protectSet.ToPreset().Rules)}", "Protect|Protect[Pregnancy:True:3]");
Check($"{SpecialRule}: файл — элемент List с именем списка", specialContent.Element("List")?.Value, "Protect");
Check($"{SpecialRule}: пресет другого списка не применяется — ReadSpecialList даёт null",
    PresetRepository.ReadSpecialList(Entry("cull one", PresetSerializer.Serialize(cullFile), PresetScope.SpecialList, "ForceCull"), cow, SpecialListKind.Protect) is null, true);
Check($"{SpecialRule}: пресет другого списка не применяется — FromPreset отвечает false, список прежний",
    (protectSet.FromPreset(cullPreset, cow), protectSet.Count), (false, 1));

if (folders)
{
    Console.WriteLine("корень папок пресетов задан обёрткой: запись репозитория, папки скоупов, файлы main");
    PresetRepository.Save("kind one", PresetScope.Kind, cowSlice);
    var savedPath = PresetFolder("Kind", "kind one.xml");
    var savedWrapper = File.Exists(savedPath) ? PresetSerializer.Deserialize(File.ReadAllText(savedPath)) : null;
    Check($"{FileRule}: репозиторий пишет файл <имя>.xml — обёртка текущей версии, читается назад тем же конвертером",
        (File.Exists(savedPath), savedWrapper is null ? "null" : Brief(savedWrapper),
            PresetRepository.ReadKindSettings(new PresetEntry { name = "kind one", path = savedPath, scope = PresetScope.Kind }, cow)?.AnimalDefName),
        (true, "2|Kind||Kind", "Cow"));

    PresetRepository.Save("all one", PresetScope.All, allPreset);
    PresetRepository.Save("list one", PresetScope.PriorityList, priorityPreset, "AdultMale");
    PresetRepository.Save("special one", PresetScope.SpecialList, specialPreset, "Keep");
    Check($"{LayoutRule}: запись каждого скоупа кладёт файл в папку скоупа — списки в папку своей корзины",
        $"{File.Exists(PresetFolder("All", "all one.xml"))} {File.Exists(PresetFolder("Kind", "kind one.xml"))} {File.Exists(PresetFolder("PriorityList", "AdultMale", "list one.xml"))} {File.Exists(PresetFolder("SpecialList", "Keep", "special one.xml"))}",
        "True True True True");
    Check($"{LayoutRule}: GetScopeFolder — та папка: папка скоупа, у списка — со своей корзиной",
        $"{Rel(PresetRepository.GetScopeFolder(PresetScope.All))} {Rel(PresetRepository.GetScopeFolder(PresetScope.Kind))} {Rel(PresetRepository.GetScopeFolder(PresetScope.PriorityList, "AdultMale"))} {Rel(PresetRepository.GetScopeFolder(PresetScope.SpecialList, "Keep"))}",
        "All Kind PriorityList/AdultMale SpecialList/Keep");
    Check($"{LayoutRule}: списки читают каждую папку корзины и ставят корзину именем папки; вид и все — только свою папку",
        $"{string.Join(",", PresetRepository.ListPresets(PresetScope.PriorityList).OrderBy(e => e.name, StringComparer.Ordinal).Select(e => $"{e.name}/{e.bucket}"))} ; " +
        $"{string.Join(",", PresetRepository.ListPresets(PresetScope.SpecialList).Select(e => $"{e.name}/{e.bucket}"))} ; " +
        $"{string.Join(",", PresetRepository.ListPresets(PresetScope.Kind).Select(e => $"{e.name}/{e.bucket}"))} ; " +
        $"{string.Join(",", PresetRepository.ListPresets(PresetScope.All).Select(e => $"{e.name}/{e.bucket}"))}",
        "list one/AdultMale ; special one/Keep ; kind one/ ; all one/");
    var missingFolder = PresetFolder("PriorityList", "YoungFemale");
    var existed = Directory.Exists(missingFolder);
    PresetRepository.OpenFolder(missingFolder);
    Check($"{LayoutRule}: OpenFolder папки, которой ещё нет, создаёт её", (existed, Directory.Exists(missingFolder)), (false, true));
    var listEntry = new PresetEntry { name = "list one", path = PresetFolder("PriorityList", "AdultMale", "list one.xml"), scope = PresetScope.PriorityList, bucket = "AdultMale" };
    Check($"{ListRule}: Save пишет пресет корзины в её папку, ReadPriorityList своего скоупа читает его оттуда тем же порядком",
        (Rel(listEntry.path), TellList(PresetRepository.ReadPriorityList(listEntry, cow, RuleBucket.AdultMale)?.Rules ?? [])), ("PriorityList/AdultMale/list one.xml", "Disease:True:Flu, Trait:True:AnimalTrait_Stubborn"));

    Console.WriteLine("вид без пола: корзины AdultSexless и YoungSexless — папки свои");
    Check($"{SexlessRule}: корзины вида без пола — AdultSexless и YoungSexless, папки носят их имена",
        $"{PriorityPresetBuckets.GetBucket(RuleBucket.AdultSexless)} {PriorityPresetBuckets.GetBucket(RuleBucket.YoungSexless)} {PriorityPresetBuckets.GetKey("AdultSexless")}",
        "AdultSexless YoungSexless AdultSexless");
    PresetRepository.Save("sexless one", PresetScope.PriorityList, new PriorityListPreset { Rules = [new BondRulePreset()] }, "AdultSexless");
    Check($"{SexlessRule}: файл лежит в PriorityList/AdultSexless/ и в списке с этой корзиной",
        (File.Exists(PresetFolder("PriorityList", "AdultSexless", "sexless one.xml")), string.Join(",", PresetRepository.ListPresets(PresetScope.PriorityList).OrderBy(e => e.name, StringComparer.Ordinal).Select(e => $"{e.name}/{e.bucket}"))),
        (true, "list one/AdultMale,sexless one/AdultSexless"));

    Console.WriteLine("старая раскладка: файлы main в корне и в дереве List/");
    foreach (var (place, text) in new[]
    {
        ("old main.xml", mainText), ("List/Keep/old keep.xml", mainListText), ("List/ForceCull/old cull.xml", mainCullText),
        ("List/Cull/old cull list.xml", mainListText), ("List/Spare/old spare.xml", mainListText),
        ("early build.xml", earlyMainText),
        ("List/Conditions/AdultFemale/old conditions.xml", Legacy(new ConditionPresetDto { bucket = "AdultFemale", conditions = [Cond("Bond"), Cond("Pregnancy", has: false)] }))
    })
    {
        var placePath = PresetFolder(place.Split('/'));
        Directory.CreateDirectory(Path.GetDirectoryName(placePath)!);
        File.WriteAllText(placePath, text);
    }
    var oldMain = PresetRepository.ListPresets(PresetScope.All).Single(e => e.name == "old main");
    Check($"{OldLayoutRule}: файл main в корне показывается окном всех настроек — скоуп All", $"{oldMain.scope}|{oldMain.bucket}", "All|");
    Check($"{OldLayoutRule}: и читается — все виды файла",
        string.Join(",", (PresetRepository.ReadAllKindsSettings(oldMain)?.Kinds ?? new List<KindPreset>()).Select(k => k.AnimalDefName)), "Cow,Lumen");
    var earlyOld = PresetRepository.ListPresets(PresetScope.All).Single(e => e.name == "early build");
    var earlyOldSlice = PresetRepository.ReadKindSettings(earlyOld, lumen);
    Check($"{OldLayoutRule}: файл main ранней сборки (буквальная строка) в корне читается — вид без пола с его двумя корзинами",
        earlyOldSlice is null ? "null" : $"{earlyOldSlice.AnimalDefName}|{TellList(earlyOldSlice.Priorities.PriorityRulesAdultSexless)}|{TellList(earlyOldSlice.Priorities.PriorityRulesYoungSexless)}", "Lumen|Bond, Pregnancy:False|Pregnancy:True");
    var specialEntries = PresetRepository.ListPresets(PresetScope.SpecialList).OrderBy(e => e.name, StringComparer.Ordinal).ToList();
    Check($"{OldLayoutRule}: List/Keep и List/ForceCull — окном особого списка с корзинами Keep и ForceCull",
        string.Join(", ", specialEntries.Select(e => $"{e.name}/{e.bucket}")), "old cull/ForceCull, old keep/Keep, special one/Keep");
    Check($"{OldLayoutRule}: читаются своими списками",
        $"{PresetRepository.ReadSpecialList(specialEntries.Single(e => e.name == "old keep"), cow, SpecialListKind.Protect)?.List}|{PresetRepository.ReadSpecialList(specialEntries.Single(e => e.name == "old cull"), cow, SpecialListKind.ForceCull)?.List}",
        "Protect|ForceCull");
    var oldConditions = PresetRepository.ListPresets(PresetScope.PriorityList).Single(e => e.name == "old conditions");
    var oldConditionsList = PresetRepository.ReadPriorityList(oldConditions, cow, RuleBucket.AdultFemale);
    Check($"{OldLayoutRule}: List/Conditions/<папка> — окном правил с именем папки; читается списком",
        $"{oldConditions.bucket}|{(oldConditionsList is null ? "null" : TellList(oldConditionsList.Rules))}", "AdultFemale|Bond, Pregnancy:False");
    Check($"{OldLayoutRule}: пресеты списков Cull и Spare не показываются",
        $"{PresetRepository.ListPresets(PresetScope.SpecialList).Count(e => e.bucket is "Cull" or "Spare")}|{PresetRepository.ListPresets(PresetScope.PriorityList).Count(e => e.bucket is "Cull" or "Spare")}", "0|0");
    Check($"{OldLayoutRule}: новые пресеты особых списков пишутся только в папки Keep и ForceCull",
        $"{SpecialListPresetBuckets.GetBucket(SpecialListKind.Protect)} {SpecialListPresetBuckets.GetBucket(SpecialListKind.ForceCull)}", "Keep ForceCull");
    // A file of main without condition lists: the age and the protection rules alone.
    var plainMain = PresetRepository.ReadAllKindsSettings(Entry("plain main", Legacy(MainFile(MainKind("Cow", male: "YoungestFirst", female: "YoungestFirst", sections: [keepSection]))), PresetScope.All))?.Kinds.SingleOrDefault();
    Check($"{OldLayoutRule}: файл main без списков условий читается по возрасту и правилам защиты",
        plainMain is null ? "null" : $"{TellPrefs(plainMain.Preferences)}|{string.Join(" ", everyBucket.Select(bucket => plainMain.Priorities.GetBucket(bucket).Count))}|{plainMain.ProtectRules.Count}|{string.Join(",", plainMain.ProtectRules.OfType<TraitProtectRulePreset>().Select(r => r.keepCount))}",
        "YoungestFirst/OldestFirst/YoungestFirst/OldestFirst/OldestFirst/OldestFirst|0 0 0 0 0 0|1|2");
}

try
{
    if (folders)
    {
        Directory.Delete(root, true);
    }

    Directory.Delete(files, true);
}
catch
{
    // The tables' own files under the temp folder: nothing to do when one stays.
}

Console.WriteLine("правило и условие по порогу возраста (ASM-0145): Specs/presets.md, «Правило по порогу возраста в пресете», «Условие по порогу возраста в пресете»");
const string AgeRule = "Правило по порогу возраста в пресете", AgeConditionRule = "Условие по порогу возраста в пресете";
// The file's elements of one name, each with its type and its child elements with their values.
string Fields(XElement e) => string.Join(",", e.Elements().Select(c => $"{c.Name.LocalName}={c.Value}"));
string Typed(XElement root, string name) => string.Join(" ; ", root.Descendants(name).Select(e => $"{e.Attributes().FirstOrDefault(a => a.Name.LocalName == "type")?.Value}[{Fields(e)}]"));
SpecialListPreset ReadSpecial(string content) => new V2SpecialListPresetConverter().ToModel(new PresetFile { Version = 2, Scope = PresetScope.SpecialList, Type = "SpecialList", Content = content })!;
var ageFile = new V2PriorityListPresetConverter().ToFile(new PriorityListPreset { Rules = [new AgeThresholdRulePreset { AtLeast = false, Years = 3 }, new BondRulePreset()] }, PresetScope.PriorityList);
Check($"{AgeRule}: the file of version 2 names the type AgeThreshold with its direction and its years, and reads back the same rule; the version of the format is not changed",
    $"{ageFile.Version}|{Typed(Content(ageFile), "Rule")}|{TellList(new V2PriorityListPresetConverter().ToModel(ageFile)!.Rules)}", "2|AgeThreshold[AtLeast=false,Years=3] ; Bond[Has=false]|AgeThreshold:False:3, Bond");
Check($"{AgeRule}: a rule without its elements is the new one — «not less than», one year",
    TellList(ReadList($"<PriorityList {Xsi}><Rules><Rule xsi:type=\"AgeThreshold\" /></Rules></PriorityList>").Rules), "AgeThreshold:True:1");
Check($"{AgeRule}: a threshold beyond the field is read as the file has it — the preset model keeps it, the rule built of it comes to the nearest bound (the list of the kind below)",
    TellList(ReadList($"<PriorityList {Xsi}><Rules><Rule xsi:type=\"AgeThreshold\"><Years>0</Years></Rule><Rule xsi:type=\"AgeThreshold\"><AtLeast>false</AtLeast><Years>99999</Years></Rule></Rules></PriorityList>").Rules),
    "AgeThreshold:True:0, AgeThreshold:False:99999");
var ageSettings = new KindPrioritySettings();
ageSettings.FromPreset([new AgeThresholdRulePreset { AtLeast = false, Years = 0 }, new AgeThresholdRulePreset { Years = 99999 }], RuleBucket.AdultFemale);
Check($"{AgeRule}: the rules reach the list of a kind with sexes within the field — the turned one at 1, the other at 5000",
    string.Join(", ", ageSettings.Get(RuleBucket.AdultFemale).Select(r => $"{r.GetType().Name}:{((AgeThresholdPriorityRule)r).atLeast}:{((AgeThresholdPriorityRule)r).years}")), "AgeThresholdPriorityRule:False:1, AgeThresholdPriorityRule:True:5000");
var ageSexless = new KindPrioritySettings();
ageSexless.FromPreset([new AgeThresholdRulePreset { Years = 7 }], RuleBucket.AdultSexless);
Check($"{AgeRule}: the list of a kind without a sex takes the rule too", string.Join(", ", ageSexless.Get(RuleBucket.AdultSexless).Select(r => $"{r.GetType().Name}:{((AgeThresholdPriorityRule)r).atLeast}:{((AgeThresholdPriorityRule)r).years}")), "AgeThresholdPriorityRule:True:7");
var ageProtectFile = new V2SpecialListPresetConverter().ToFile(new SpecialListPreset { List = SpecialListKind.Protect, Rules = [Protect(new AgeThresholdConditionPreset { Years = 4 }, 2)] }, PresetScope.SpecialList, "Keep");
var ageCullFile = new V2SpecialListPresetConverter().ToFile(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [Cull(new AgeThresholdConditionPreset { AtLeast = false, Years = 3 })] }, PresetScope.SpecialList, "ForceCull");
Check($"{AgeConditionRule}: inside ConditionProtect the condition is of the type AgeThresholdCondition with its direction and its years, and reads back the same; the version of the format is not changed",
    $"{ageProtectFile.Version}|{string.Join(",", Content(ageProtectFile).Descendants("Rule").Select(e => $"{e.Attributes().FirstOrDefault(a => a.Name.LocalName == "type")?.Value}:{(string?)e.Attribute("KeepCount")}"))}|{Typed(Content(ageProtectFile), "Condition")} = {TellSpecials(new V2SpecialListPresetConverter().ToModel(ageProtectFile)!.Rules)}",
    "2|ConditionProtect:2|AgeThresholdCondition[AtLeast=true,Years=4] = Protect[AgeThreshold:True:4:2]");
Check($"{AgeConditionRule}: inside ConditionCull — the same",
    $"{string.Join(",", Content(ageCullFile).Descendants("Rule").Select(e => e.Attributes().FirstOrDefault(a => a.Name.LocalName == "type")?.Value))}|{Typed(Content(ageCullFile), "Condition")} = {TellSpecials(new V2SpecialListPresetConverter().ToModel(ageCullFile)!.Rules)}",
    "ConditionCull|AgeThresholdCondition[AtLeast=false,Years=3] = Cull[AgeThreshold:False:3]");
Check($"{AgeConditionRule}: a condition without its elements is the new one — «not less than», one year; a threshold beyond the field is read as the file has it — the rule's bringing is special-conditions-check's",
    $"{TellSpecials(ReadSpecial($"<SpecialList {Xsi}><List>Protect</List><Rules><Rule xsi:type=\"ConditionProtect\" KeepCount=\"1\"><Condition xsi:type=\"AgeThresholdCondition\" /></Rule></Rules></SpecialList>").Rules)}|{TellSpecials(ReadSpecial($"<SpecialList {Xsi}><List>ForceCull</List><Rules><Rule xsi:type=\"ConditionCull\"><Condition xsi:type=\"AgeThresholdCondition\"><Years>99999</Years></Condition></Rule></Rules></SpecialList>").Rules)}",
    "Protect[AgeThreshold:True:1:1]|Cull[AgeThreshold:True:99999]");
Check($"{AgeRule}, {AgeConditionRule}: no error in the log", Log.Errors.Count, 0);

Console.WriteLine($"{checks} checks, {failures} mismatch(es)");
return failures;
