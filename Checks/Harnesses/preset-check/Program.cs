// The decision table of ASM.KindPrioritySettings.FromPreset, run on the real mod and integration assemblies outside
// the game: the game's assembly is a stand-in holding the same members, the table registers the defs a preset may name.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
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

settings.FromPreset([new BondRulePreset(), new PregnancyRulePreset(), new DiseaseAnyRulePreset(), new TrainingGeneralRulePreset()], (true, true));
Check("entries without a def all stay", Show(settings, true, true),
    "BondPriorityRule, PregnancyPriorityRule, DiseaseAnyPriorityRule, TrainingGeneralPriorityRule");

settings.FromPreset([new BondRulePreset(), Disease("Gone"), new PregnancyRulePreset(), Disease("Flu"), Training("Gone")], (true, true));
Check("order of the kept entries", Show(settings, true, true), "BondPriorityRule, PregnancyPriorityRule, DiseasePriorityRule:Flu");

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
