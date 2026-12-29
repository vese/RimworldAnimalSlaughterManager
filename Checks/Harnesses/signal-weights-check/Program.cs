// The weights of the measurements of the slaughter signal — Specs/slaughter-list.md, «Значение болезней» and «Веса
// измерений в настройках мода» — on the real assembly outside the game, by the names of the rules:
//  «Значение болезней» — SlaughterListBuilder.GetSignals (by reflection) on synthesized animals: a sick one (a hediff
//    with makesSickThought) is −1 as the last measurement, a healthy one is 0, two hediffs making the sick thought are
//    −1 too and hediffs that make none are 0 whatever their number — the number of the hediffs is not counted (their
//    severity is not what the stand-in's hediff has: it stays for the game);
//  «Веса измерений в настройках мода» — SlaughterSignalWeightsHelper: the weight of a dimension from the settings and its
//    bounds, a third-party dimension and no settings at the default, the signal as the weighted mean (the ratio of the
//    weights and not their sum, the weight 0, all the weights 0, a measurement without data), the snap to the step, the
//    multiplier of the log line, what is measured; ASMSettings: the file (a default is not written, another weight is
//    written and read, a file without the fields is 100 %), the reset returns 100 % and tells the change tracker once;
//    the window of the mod's settings on the stand-ins Listing / Listing_Standard: one slider without sources — the
//    diseases — with the value in its label and the tooltip, two with a registered source of the traits, a value queued on
//    the slider comes back snapped to the step and tells the change tracker once, the same value does not.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
using System.Globalization;
using System.Reflection;
using ASM;
using Verse;

var failures = 0;
var checks = 0;

void Check(string rule, string name, bool ok, string fact = "")
{
    checks++;

    if (!ok)
    {
        failures++;
    }

    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {rule}: {name}{(ok ? "" : " — " + fact)}");
}

void Same(string rule, string name, string actual, string expected)
{
    Check(rule, name, actual == expected, $"{actual}, expected {expected}");
}

void Count(string rule, string name, int actual, int expected)
{
    Check(rule, name, actual == expected, $"{actual}, expected {expected}");
}

static bool IsNear(float value, float expected) => Math.Abs(value - expected) < 1e-6;

// Specs/slaughter-list.md
const string diseasesRule = "Значение болезней";
const string weightsRule = "Веса измерений в настройках мода";

// The core's signal by reflection, as genetic-trait-signals-check reads it: the value and the parts of the log line.
const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
var builder = typeof(IPawnSlaughterSignals).Assembly.GetType("ASM.SlaughterListBuilder", throwOnError: true)!;
var coreSignals = builder.GetMethod("GetSignals", PrivateStatic)!;

(float Signal, string Parts) Core(Pawn pawn, IReadOnlyList<IPawnSlaughterSignals> list, bool describe = true) =>
    ((float Signal, string Parts))coreSignals.Invoke(null, [pawn, list, describe])!;

string Shown(Pawn pawn, IReadOnlyList<IPawnSlaughterSignals> list, bool describe = true)
{
    var (value, parts) = Core(pawn, list, describe);

    return $"{value.ToString("0.####", CultureInfo.InvariantCulture)} | {parts}";
}

// Hediffs of the table: two that make the sick thought, two that make none.
var flu = new HediffDef { defName = "Flu", label = "flu", makesSickThought = true };
var plague = new HediffDef { defName = "Plague", label = "plague", makesSickThought = true };
var scar = new HediffDef { defName = "Scar", label = "scar" };
var implant = new HediffDef { defName = "Implant", label = "implant" };

Pawn With(string label, float years, params HediffDef[] hediffs)
{
    var pawn = new Pawn { LabelShort = label };
    pawn.ageTracker.AgeBiologicalTicks = (long)(years * 3600000);

    foreach (var hediff in hediffs)
    {
        pawn.health.hediffSet.hediffs.Add(new Hediff { def = hediff });
    }

    return pawn;
}

IPawnSlaughterSignals[] none = [];

Console.WriteLine("--- Значение болезней");
Same(diseasesRule, "a healthy animal without sources: the signal is the diseases alone — 0", Shown(With("healthy", 3f), none), "0 | diseases 0.00");
Same(diseasesRule, "a sick animal — a hediff making the sick thought — is −1, the last part of the line", Shown(With("sick", 3f, flu), none), "-1 | diseases -1.00");
Same(diseasesRule, "two hediffs making the sick thought are −1 too: their number is not counted", Shown(With("sick twice", 3f, flu, plague), none), "-1 | diseases -1.00");
Same(diseasesRule, "hediffs that make no sick thought are 0, whatever their number", Shown(With("scarred", 3f, scar, implant), none), "0 | diseases 0.00");
Same(diseasesRule, "a sick animal with a bad trait of the table: the two measurements are averaged — both −1 give −1 —, the diseases after the source",
    Shown(With("sick", 3f, flu), [new Source("traits", _ => -1f)]), "-1 | traits -1.00, diseases -1.00");
Same(diseasesRule, "without describing the animal carries the signal and no text", Shown(With("sick", 3f, flu), none, describe: false), "-1 | ");

Console.WriteLine("--- Веса измерений в настройках мода: the helper");
Check(weightsRule, "the constants: the default 100 %, the range 0…1000 %, the step 5 %",
    SlaughterSignalWeightsHelper.Default == 100 && SlaughterSignalWeightsHelper.Min == 0 && SlaughterSignalWeightsHelper.Max == 1000 && SlaughterSignalWeightsHelper.Step == 5);
var fresh = new ASMSettings();
Check(weightsRule, "a fresh settings has every weight at 100 %", fresh.signalWeightTraits == 100 && fresh.signalWeightGeneticTraits == 100 && fresh.signalWeightDiseases == 100);
ASMMod.Settings = null!;
Check(weightsRule, "no settings of the mod (the build in a harness): every dimension keeps the default weight",
    SlaughterSignalWeightsHelper.GetWeight(SlaughterSignalDimension.Traits) == 100 && SlaughterSignalWeightsHelper.GetWeight(SlaughterSignalDimension.GeneticTraits) == 100
    && SlaughterSignalWeightsHelper.GetWeight(SlaughterSignalDimension.Diseases) == 100 && SlaughterSignalWeightsHelper.GetWeight(SlaughterSignalDimension.Other) == 100);
var settings = new ASMSettings { signalWeightTraits = 200, signalWeightGeneticTraits = 300, signalWeightDiseases = 0 };
ASMMod.Settings = settings;
Check(weightsRule, "the weight of each dimension comes from the settings by it",
    SlaughterSignalWeightsHelper.GetWeight(SlaughterSignalDimension.Traits) == 200 && SlaughterSignalWeightsHelper.GetWeight(SlaughterSignalDimension.GeneticTraits) == 300
    && SlaughterSignalWeightsHelper.GetWeight(SlaughterSignalDimension.Diseases) == 0);
Check(weightsRule, "a third-party source's dimension (Other) keeps the default weight", SlaughterSignalWeightsHelper.GetWeight(SlaughterSignalDimension.Other) == 100);
settings.signalWeightTraits = -50;
settings.signalWeightGeneticTraits = 5000;
Check(weightsRule, "a weight out of the range in a file edited by hand is read as the bound: −50 → 0, 5000 → 1000",
    SlaughterSignalWeightsHelper.GetWeight(SlaughterSignalDimension.Traits) == 0 && SlaughterSignalWeightsHelper.GetWeight(SlaughterSignalDimension.GeneticTraits) == 1000);

settings = new ASMSettings();
ASMMod.Settings = settings;
Check(weightsRule, "the signal is the weighted mean: equal weights — the plain mean with the diseases (0 for the healthy animal)",
    IsNear(SlaughterSignalWeightsHelper.GetSignal([(SlaughterSignalDimension.Traits, -1f), (SlaughterSignalDimension.Diseases, 0f)]), -0.5f)
    && IsNear(SlaughterSignalWeightsHelper.GetSignal([(SlaughterSignalDimension.Traits, -1f), (SlaughterSignalDimension.GeneticTraits, 1f), (SlaughterSignalDimension.Diseases, 0f)]), 0f));
Check(weightsRule, "a measurement without data stays in the mean under its weight: the traits −1 with the genetic traits at 0 give −0.5",
    IsNear(SlaughterSignalWeightsHelper.GetSignal([(SlaughterSignalDimension.Traits, -1f), (SlaughterSignalDimension.GeneticTraits, 0f)]), -0.5f));
settings.signalWeightTraits = 50;
settings.signalWeightGeneticTraits = 200;
settings.signalWeightDiseases = 100;
var parts = new (SlaughterSignalDimension, float)[] { (SlaughterSignalDimension.Traits, -1f), (SlaughterSignalDimension.GeneticTraits, 1f), (SlaughterSignalDimension.Diseases, -1f) };
Check(weightsRule, "the ratio of the weights and not their sum: the traits −1 at 50 %, the genetic traits +1 at 200 % and the diseases −1 at 100 % give 1/7",
    IsNear(SlaughterSignalWeightsHelper.GetSignal(parts), 1f / 7));
settings.signalWeightTraits = 100;
settings.signalWeightGeneticTraits = 400;
settings.signalWeightDiseases = 200;
Check(weightsRule, "…the weights doubled give the same signal", IsNear(SlaughterSignalWeightsHelper.GetSignal(parts), 1f / 7));
settings.signalWeightDiseases = 0;
Check(weightsRule, "the weight 0 leaves its measurement out: a sick animal with a bad trait is the trait alone — −1",
    IsNear(SlaughterSignalWeightsHelper.GetSignal([(SlaughterSignalDimension.Traits, -1f), (SlaughterSignalDimension.Diseases, -1f)]), -1f));
settings.signalWeightTraits = 0;
settings.signalWeightGeneticTraits = 0;
Check(weightsRule, "all the weights 0: the signal is 0 whatever the measurements say", IsNear(SlaughterSignalWeightsHelper.GetSignal(parts), 0f));
settings = new ASMSettings { signalWeightDiseases = 300 };
ASMMod.Settings = settings;
Same(weightsRule, "through the core with the settings: the weight of the diseases at 300 % — a sick animal without sources is −1, the line names the multiplier",
    Shown(With("sick", 3f, flu), none), "-1 | diseases -1.00 ×3");

Check(weightsRule, "the slider snaps to the step: 372 % → 370 %, 3.7 % → 5 %, 1234 % → 1000 %, −100 % → 0 %, 102 % → 100 %",
    SlaughterSignalWeightsHelper.Snap(372f) == 370 && SlaughterSignalWeightsHelper.Snap(3.7f) == 5 && SlaughterSignalWeightsHelper.Snap(1234f) == 1000
    && SlaughterSignalWeightsHelper.Snap(-100f) == 0 && SlaughterSignalWeightsHelper.Snap(102f) == 100);
Check(weightsRule, "the multiplier of the log line: nothing at 100 %; « ×0.05» at 5 %, « ×1.5» at 150 %, « ×3» at 300 %, « ×0» at 0 %",
    SlaughterSignalWeightsHelper.DescribeWeight(100) == "" && SlaughterSignalWeightsHelper.DescribeWeight(5) == " ×0.05" && SlaughterSignalWeightsHelper.DescribeWeight(150) == " ×1.5"
    && SlaughterSignalWeightsHelper.DescribeWeight(300) == " ×3" && SlaughterSignalWeightsHelper.DescribeWeight(0) == " ×0");
Check(weightsRule, "the diseases are measured always; a dimension of a source — while a source of it is registered: none here",
    SlaughterSignalWeightsHelper.IsMeasured(SlaughterSignalDimension.Diseases) && !SlaughterSignalWeightsHelper.IsMeasured(SlaughterSignalDimension.Traits)
    && !SlaughterSignalWeightsHelper.IsMeasured(SlaughterSignalDimension.GeneticTraits));
Check(weightsRule, "the dimension of a source is the one it names; a source without one and a source whose dimension fails on the read are Other",
    SlaughterSignalWeightsHelper.GetDimension(new Source("a", _ => 0f, SlaughterSignalDimension.GeneticTraits)) == SlaughterSignalDimension.GeneticTraits
    && SlaughterSignalWeightsHelper.GetDimension(new Source("a", _ => 0f)) == SlaughterSignalDimension.Other && SlaughterSignalWeightsHelper.GetDimension(new DimensionFails()) == SlaughterSignalDimension.Other);

Console.WriteLine("--- Веса измерений в настройках мода: the file and the reset");
var saved = Scribe_Values.Save(fresh.ExposeData);
Check(weightsRule, "a weight at its default is not written to the file",
    !saved.ContainsKey("signalWeightTraits") && !saved.ContainsKey("signalWeightGeneticTraits") && !saved.ContainsKey("signalWeightDiseases"));
fresh.signalWeightTraits = 200;
fresh.signalWeightGeneticTraits = 0;
fresh.signalWeightDiseases = 1000;
saved = Scribe_Values.Save(fresh.ExposeData);
// Every key of the three is read through TryGetValue: a key the file lacks fails this check by its own line, with the
// name of the key — not with a KeyNotFoundException before the FAIL line and the total (a dropped Look is caught by the
// line of the check that waits for it).
string[] weightKeys = ["signalWeightTraits", "signalWeightGeneticTraits", "signalWeightDiseases"];
Check(weightsRule, "a weight that is not the default is written under the name of its field — each of the three",
    saved.TryGetValue(weightKeys[0], out var written) && written is 200
    && saved.TryGetValue(weightKeys[1], out var writtenGenetic) && writtenGenetic is 0
    && saved.TryGetValue(weightKeys[2], out var writtenDiseases) && writtenDiseases is 1000 && saved.Count == 3,
    $"missing: {weightKeys.FirstOrDefault(key => !saved.ContainsKey(key)) ?? "none"}; {string.Join(",", saved.Select(pair => $"{pair.Key}={pair.Value}"))}");
// A file without the fields leaves every weight at the default of a fresh settings: the game's Look reads what is in the
// file and leaves the rest as the field was made.
var loaded = new ASMSettings();
Scribe_Values.Load(new Dictionary<string, object?>(), loaded.ExposeData);
Check(weightsRule, "a file without the fields is read with 100 % at every weight", loaded.signalWeightTraits == 100 && loaded.signalWeightGeneticTraits == 100 && loaded.signalWeightDiseases == 100);
Scribe_Values.Load(saved, loaded.ExposeData);
Check(weightsRule, "…and every written weight is read back", loaded.signalWeightTraits == 200 && loaded.signalWeightGeneticTraits == 0 && loaded.signalWeightDiseases == 1000);
Check(weightsRule, "a weight that is not the default leaves something to reset; at the defaults there is nothing",
    new ASMSettings { signalWeightDiseases = 300 }.HasSomethingToReset() && !new ASMSettings().HasSomethingToReset());
var reset = new ASMSettings { signalWeightTraits = 200, signalWeightGeneticTraits = 0, signalWeightDiseases = 1000 };
var version = SettingsChangeTracker.Version;
reset.Reset();
Check(weightsRule, "the reset returns every weight to 100 %", reset.signalWeightTraits == 100 && reset.signalWeightGeneticTraits == 100 && reset.signalWeightDiseases == 100);
Count(weightsRule, "…and tells the change tracker once", SettingsChangeTracker.Version - version, 1);
version = SettingsChangeTracker.Version;
reset.Reset();
Count(weightsRule, "a reset with nothing to undo tells the tracker nothing", SettingsChangeTracker.Version - version, 0);

Console.WriteLine("--- Веса измерений в настройках мода: the window");
var settingsWindow = typeof(ASMMod).GetMethod("DoSettingsWindowContents")!;
var frame = settingsWindow.GetParameters()[0].ParameterType;
var mod = new ASMMod(new ModContentPack());
void Draw() => settingsWindow.Invoke(mod, [Activator.CreateInstance(frame)]);
string Label(string key, int weight) => $"{key}: {(weight / 100f).ToStringPercent()}";
string Sliders() => string.Join(" | ", Listing_Standard.Drawn.Where(line => line.StartsWith("slider")));
string[] boxes = [ASMKeys.SettingHideVanillaSlaughterButton, ASMKeys.SettingConfirmGlobalChange, ASMKeys.SettingShowImpossibleItems, ASMKeys.SettingShowRuleProblemsAlert, ASMKeys.SettingLogging, ASMKeys.SettingUseSlaughterSignals];
string Frame(int diseases, int traits = -1) =>
    $"{string.Join(" | ", boxes.Select(key => $"box {key}"))} | button {ASMKeys.GravshipSettingsStay}"
    + (traits < 0 ? "" : $" | slider {Label(ASMKeys.SettingSignalWeightTraits, traits)}") + $" | slider {Label(ASMKeys.SettingSignalWeightDiseases, diseases)} | button {ASMKeys.ResetModSettings}";

Draw();
Same(weightsRule, "without sources the window draws one slider — the diseases — after the gravship row and before the reset button", string.Join(" | ", Listing_Standard.Drawn), Frame(100));
Check(weightsRule, "…with its weight 100 % in the label, the slider from 0 to 10 and the value 1",
    Listing_Standard.Sliders.Count == 1 && Listing_Standard.Sliders[0] == (Label(ASMKeys.SettingSignalWeightDiseases, 100), 1f, 0f, 10f), $"{Listing_Standard.Sliders.Count} slider(s)");
Check(weightsRule, "…and the tooltip of the weight on its label",
    Listing_Standard.Tips.Any(tip => tip.Label == Label(ASMKeys.SettingSignalWeightDiseases, 100) && tip.Tooltip == ASMKeys.SettingSignalWeightDiseasesDesc));
version = SettingsChangeTracker.Version;
Draw();
Count(weightsRule, "a frame without a change tells the change tracker nothing", SettingsChangeTracker.Version - version, 0);
Listing_Standard.SliderValues[Label(ASMKeys.SettingSignalWeightDiseases, 100)] = 3.72f;
version = SettingsChangeTracker.Version;
Draw();
Same(weightsRule, "a value queued on the slider (3.72) comes back snapped to the step — 370 %", ASMMod.Settings.signalWeightDiseases.ToString(), "370");
Count(weightsRule, "…and tells the change tracker once", SettingsChangeTracker.Version - version, 1);
Draw();
Same(weightsRule, "…the next frame's label shows the new value", Sliders(), $"slider {Label(ASMKeys.SettingSignalWeightDiseases, 370)}");
version = SettingsChangeTracker.Version;
Draw();
Count(weightsRule, "the same value on the next frame tells the tracker nothing", SettingsChangeTracker.Version - version, 0);
Listing_Standard.SliderValues[Label(ASMKeys.SettingSignalWeightDiseases, 370)] = 12.34f;
Draw();
Same(weightsRule, "a value over the range (1234 %) comes back at the bound — 1000 %", ASMMod.Settings.signalWeightDiseases.ToString(), "1000");
Listing_Standard.SliderValues[Label(ASMKeys.SettingSignalWeightDiseases, 1000)] = 0f;
Draw();
Same(weightsRule, "the least value of the slider is 0 %", ASMMod.Settings.signalWeightDiseases.ToString(), "0");

ServiceRegistry.Add<IPawnSlaughterSignals>(new Source("traits", _ => 0f, SlaughterSignalDimension.Traits));
Check(weightsRule, "with a registered source of the traits the dimension is measured; the genetic traits, without a source, are not",
    SlaughterSignalWeightsHelper.IsMeasured(SlaughterSignalDimension.Traits) && !SlaughterSignalWeightsHelper.IsMeasured(SlaughterSignalDimension.GeneticTraits));
Listing_Standard.SliderValues.Clear();
Draw();
Same(weightsRule, "the window draws the slider of the traits before the one of the diseases; no source of the genetic traits — no slider of them", string.Join(" | ", Listing_Standard.Drawn), Frame(0, 100));

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

// A source of the contract by a table: the value an animal is given, under the name the log line shows; the dimension it
// names — none by default: Other, the default weight.
sealed class Source(string name, Func<Pawn, float> of, SlaughterSignalDimension? dimension = null) : IPawnSlaughterSignals
{
    public string Name => name;

    public SlaughterSignalDimension Dimension => dimension ?? SlaughterSignalDimension.Other;

    public float GetSignals(Pawn pawn) => of(pawn);
}

// A source whose dimension fails on the read.
sealed class DimensionFails : IPawnSlaughterSignals
{
    public string Name => "dimension fails";

    public SlaughterSignalDimension Dimension => throw new InvalidOperationException("the dimension is broken");

    public float GetSignals(Pawn pawn) => 0f;
}
