// The decision table of ASM.KindPrioritySettings.FromPreset, run on the real mod and integration assemblies outside
// the game: the game's assembly is a stand-in holding the same members, the table registers the defs a preset may name.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Reflection;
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
    ?? (rule as TraitPriorityRule)?.trait?.defName;

// The bucket as "rule type:defName" entries, in order: what the list holds after a preset is applied.
string Show(KindPrioritySettings settings, bool male, bool adult) =>
    string.Join(", ", settings.Get(male, adult).Select(r => r.GetType().Name + (RuleDefName(r) is { } def ? ":" + def : "")));

var flu = GenDefDatabase.Register(new HediffDef { defName = "Flu" });
var tameness = GenDefDatabase.Register(new TrainableDef { defName = "Tameness" });
GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_Stubborn" });

// A preset entry is a def name from a file: "Gone" names a def this game does not have.
DiseaseRulePreset Disease(string defName) => new() { Has = true, Disease = defName };
TrainingRulePreset Training(string defName) => new() { Has = false, Trainable = defName };
PriorityTraitRulePreset Trait(string defName) => new() { Has = true, Trait = defName };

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

Console.WriteLine($"{checks} checks, {failures} mismatch(es)");
return failures;
