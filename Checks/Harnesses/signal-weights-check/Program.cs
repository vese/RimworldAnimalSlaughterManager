// The weights of the measurements of the slaughter signal — Specs/slaughter-list.md, «Значение болезней» and «Веса
// измерений в настройках мода» — on the real assembly outside the game, by the names of the rules:
//  «Значение болезней» — SlaughterListBuilder.GetSignals (by reflection) on synthesized animals: a sick one (a hediff
//    with makesSickThought) is −1 as the last measurement, a healthy one is 0, two hediffs making the sick thought are
//    −1 too and hediffs that make none are 0 whatever their number — the number of the hediffs is not counted (their
//    severity is not what the stand-in's hediff has: it stays for the game);
//  «Веса измерений в настройках мода» — SlaughterMeasurement: the diseases are the core's own measurement; a measurement
//    defined outside the core — the harness's, as an integration brings its own next to its source — goes by its own weight
//    and under its own label, in the mean and in the window; a source without a measurement, or one the core does not
//    know, goes at the default weight and the calculation does not fail; SlaughterSignalWeightsHelper: the weight of a
//    measurement from the settings and its bounds, no settings at the default, the signal as the weighted mean (the ratio
//    of the weights and not their sum, the weight 0, all the weights 0, a measurement without data), what is measured and
//    in what order the window draws it, the snap to the step, the multiplier of the log line; ASMSettings: the file (a
//    default is not written, other weights are written as one line and read back, a file without the line is the default,
//    a weight of a measurement no source brings now is read all the same, a damaged line), the reset returns the defaults
//    and tells the change tracker once; the window of the mod's settings on the stand-ins Listing / Listing_Standard: one
//    slider without sources — the diseases — with the value in its label and the tooltip, the slider of a measurement
//    outside the core before it once its source is registered, once per measurement and in the order of the measurements;
//    a value queued on a slider comes back snapped to the step and tells the change tracker once, the same value does not;
//  «Включение сигналов» — the checkbox in the row of every measured measurement: ticked while the weight is over 0, a slider
//    dragged to 0 unticks it; a click sets the weight to 0 % (the line of the field keeps «identifier=0», the file gets it)
//    or back to the default — the weight before the click is not kept; the change is told to the change tracker once, a frame
//    without a click tells nothing; a weight of 0 read from the file draws the box unticked, the reset ticks every box;
//    a measurement outside the core — its checkbox under its own label, two sources of one measurement — one checkbox.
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
const string onRule = "Включение сигналов";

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

// Two measurements defined outside the core, as an integration brings its own next to its source: an identifier, the keys
// of the label and the tooltip of its slider, its place in the window. The core has no name for either.
var third = new SlaughterMeasurement("third", "ASM.TestThirdWeight", "ASM.TestThirdWeightDesc", order: 5);
var fourth = new SlaughterMeasurement("fourth", "ASM.TestFourthWeight", "ASM.TestFourthWeightDesc", order: 20);

Console.WriteLine("--- Веса измерений в настройках мода: the helper");
Check(weightsRule, "the constants: the default 100 %, the range 0…1000 %, the step 5 %",
    SlaughterSignalWeightsHelper.Default == 100 && SlaughterSignalWeightsHelper.Min == 0 && SlaughterSignalWeightsHelper.Max == 1000 && SlaughterSignalWeightsHelper.Step == 5);
Check(weightsRule, "the diseases are the core's own measurement: the identifier «diseases», the keys of its slider, the default weight",
    SlaughterMeasurement.Diseases.Id == "diseases" && SlaughterMeasurement.Diseases.LabelKey == ASMKeys.SettingSignalWeightDiseases
    && SlaughterMeasurement.Diseases.DescriptionKey == ASMKeys.SettingSignalWeightDiseasesDesc && SlaughterSignalWeightsHelper.GetWeight(SlaughterMeasurement.Diseases) == 100);
var fresh = new ASMSettings();
Check(weightsRule, "a fresh settings has no weight set: every measurement is at its default",
    fresh.GetSignalWeight(third) == null && fresh.GetSignalWeight(fourth) == null && fresh.GetSignalWeight(SlaughterMeasurement.Diseases) == null);
ASMMod.Settings = null!;
Check(weightsRule, "no settings of the mod (the build in a harness): every measurement keeps the default weight, a source without one too",
    SlaughterSignalWeightsHelper.GetWeight(third) == 100 && SlaughterSignalWeightsHelper.GetWeight(SlaughterMeasurement.Diseases) == 100 && SlaughterSignalWeightsHelper.GetWeight(null) == 100);
var settings = new ASMSettings();
settings.SetSignalWeight(third, 200);
settings.SetSignalWeight(fourth, 300);
settings.SetSignalWeight(SlaughterMeasurement.Diseases, 0);
ASMMod.Settings = settings;
Check(weightsRule, "the weight of a measurement defined outside the core comes from the settings by its identifier: 200 % and 300 %",
    SlaughterSignalWeightsHelper.GetWeight(third) == 200 && SlaughterSignalWeightsHelper.GetWeight(fourth) == 300);
Check(weightsRule, "…the diseases too — 0 %", SlaughterSignalWeightsHelper.GetWeight(SlaughterMeasurement.Diseases) == 0);
Check(weightsRule, "a source without a measurement keeps the default weight", SlaughterSignalWeightsHelper.GetWeight(null) == 100);
settings.SetSignalWeight(third, -50);
settings.SetSignalWeight(fourth, 5000);
Check(weightsRule, "a weight out of the range in a file edited by hand is read as the bound: −50 → 0, 5000 → 1000",
    SlaughterSignalWeightsHelper.GetWeight(third) == 0 && SlaughterSignalWeightsHelper.GetWeight(fourth) == 1000);

settings = new ASMSettings();
ASMMod.Settings = settings;
Check(weightsRule, "the signal is the weighted mean: equal weights — the plain mean with the diseases (0 for the healthy animal)",
    IsNear(SlaughterSignalWeightsHelper.GetSignal([(third, -1f), (SlaughterMeasurement.Diseases, 0f)]), -0.5f)
    && IsNear(SlaughterSignalWeightsHelper.GetSignal([(third, -1f), (fourth, 1f), (SlaughterMeasurement.Diseases, 0f)]), 0f));
Check(weightsRule, "a measurement without data stays in the mean under its weight: the third −1 with the fourth at 0 give −0.5",
    IsNear(SlaughterSignalWeightsHelper.GetSignal([(third, -1f), (fourth, 0f)]), -0.5f));
settings.SetSignalWeight(third, 50);
settings.SetSignalWeight(fourth, 200);
var parts = new (SlaughterMeasurement?, float)[] { (third, -1f), (fourth, 1f), (SlaughterMeasurement.Diseases, -1f) };
Check(weightsRule, "the ratio of the weights and not their sum: the third −1 at 50 %, the fourth +1 at 200 % and the diseases −1 at 100 % give 1/7",
    IsNear(SlaughterSignalWeightsHelper.GetSignal(parts), 1f / 7));
settings.SetSignalWeight(third, 100);
settings.SetSignalWeight(fourth, 400);
settings.SetSignalWeight(SlaughterMeasurement.Diseases, 200);
Check(weightsRule, "…the weights doubled give the same signal", IsNear(SlaughterSignalWeightsHelper.GetSignal(parts), 1f / 7));
settings.SetSignalWeight(SlaughterMeasurement.Diseases, 0);
Check(weightsRule, "the weight 0 leaves its measurement out: a sick animal with a bad trait is the trait alone — −1",
    IsNear(SlaughterSignalWeightsHelper.GetSignal([(third, -1f), (SlaughterMeasurement.Diseases, -1f)]), -1f));
settings.SetSignalWeight(third, 0);
settings.SetSignalWeight(fourth, 0);
Check(weightsRule, "all the weights 0: the signal is 0 whatever the measurements say", IsNear(SlaughterSignalWeightsHelper.GetSignal(parts), 0f));
settings = new ASMSettings();
settings.SetSignalWeight(SlaughterMeasurement.Diseases, 300);
ASMMod.Settings = settings;
Same(weightsRule, "through the core with the settings: the weight of the diseases at 300 % — a sick animal without sources is −1, the line names the multiplier",
    Shown(With("sick", 3f, flu), none), "-1 | diseases -1.00 ×3");
settings.SetSignalWeight(third, 300);
settings.SetSignalWeight(SlaughterMeasurement.Diseases, 100);
Same(weightsRule, "a measurement defined outside the core goes by its own weight through the core: its source at −1 under 300 % against the diseases at 0 is −0.75, the line names its multiplier",
    Shown(With("healthy", 3f), [new Source("third", _ => -1f, third)]), "-0.75 | third -1.00 ×3, diseases 0.00");
Same(weightsRule, "a source without a measurement — one the core does not know — goes at the default weight, and the calculation does not fail",
    Shown(With("healthy", 3f), [new Source("nobody", _ => 1f)]), "0.5 | nobody 1.00, diseases 0.00");
Same(weightsRule, "a source whose measurement fails on the read is a failed source — read in the same try as its value: 0 under the name of its type, without a measurement, no crash",
    Shown(With("healthy", 3f), [new MeasurementFails()]), "0 | MeasurementFails 0.00, diseases 0.00");

Check(weightsRule, "the slider snaps to the step and the range of the weights: 372 % → 370 %, 3.7 % → 5 %, 1234 % → 1000 %, −100 % → 0 %, 102 % → 100 %",
    SlaughterSignalWeightsHelper.Snap(372f, third) == 370 && SlaughterSignalWeightsHelper.Snap(3.7f, third) == 5 && SlaughterSignalWeightsHelper.Snap(1234f, third) == 1000
    && SlaughterSignalWeightsHelper.Snap(-100f, third) == 0 && SlaughterSignalWeightsHelper.Snap(102f, third) == 100);
Check(weightsRule, "the multiplier of the log line: nothing at 100 %; « ×0.05» at 5 %, « ×1.5» at 150 %, « ×3» at 300 %, « ×0» at 0 %",
    SlaughterSignalWeightsHelper.DescribeWeight(100) == "" && SlaughterSignalWeightsHelper.DescribeWeight(5) == " ×0.05" && SlaughterSignalWeightsHelper.DescribeWeight(150) == " ×1.5"
    && SlaughterSignalWeightsHelper.DescribeWeight(300) == " ×3" && SlaughterSignalWeightsHelper.DescribeWeight(0) == " ×0");
Check(weightsRule, "the diseases are measured always; a measurement of a source — while a source of it is registered: none here",
    SlaughterSignalWeightsHelper.IsMeasured(SlaughterMeasurement.Diseases) && !SlaughterSignalWeightsHelper.IsMeasured(third) && !SlaughterSignalWeightsHelper.IsMeasured(fourth));
Same(weightsRule, "without sources the measured list is the diseases alone", Measurements(), "diseases");
Check(weightsRule, "the measurement of a source is the one it names; a source without one and a source whose measurement fails on the read are without a measurement",
    SlaughterSignalWeightsHelper.GetMeasurement(new Source("a", _ => 0f, fourth)) == fourth
    && SlaughterSignalWeightsHelper.GetMeasurement(new Source("a", _ => 0f)) == null && SlaughterSignalWeightsHelper.GetMeasurement(new MeasurementFails()) == null);

Console.WriteLine("--- Веса измерений в настройках мода: the file and the reset");
var saved = Scribe_Values.Save(fresh.ExposeData);
Check(weightsRule, "a weight at its default is not written to the file", !saved.ContainsKey("signalWeights"));
fresh.SetSignalWeight(third, 200);
fresh.SetSignalWeight(fourth, 0);
fresh.SetSignalWeight(SlaughterMeasurement.Diseases, 1000);
saved = Scribe_Values.Save(fresh.ExposeData);
Check(weightsRule, "a weight that is not the default is written as one line — «identifier=weight» by the identifiers: diseases=1000;fourth=0;third=200",
    saved.TryGetValue("signalWeights", out var written) && written is "diseases=1000;fourth=0;third=200" && saved.Count == 1, $"{string.Join(",", saved.Select(pair => $"{pair.Key}={pair.Value}"))}");
// A file without the line leaves every weight at the default of a fresh settings: the game's Look reads what is in the
// file and leaves the rest as the field was made.
var loaded = new ASMSettings();
Scribe_Values.Load(new Dictionary<string, object?>(), loaded.ExposeData);
Check(weightsRule, "a file without the line is read with every weight at its default", loaded.GetSignalWeight(third) == null && loaded.GetSignalWeight(fourth) == null && loaded.GetSignalWeight(SlaughterMeasurement.Diseases) == null);
Scribe_Values.Load(saved, loaded.ExposeData);
Check(weightsRule, "…and every written weight is read back by the identifier of its measurement", loaded.GetSignalWeight(third) == 200 && loaded.GetSignalWeight(fourth) == 0 && loaded.GetSignalWeight(SlaughterMeasurement.Diseases) == 1000);
// The sources register after the settings are read: a weight whose measurement no source brings now — its mod is off —
// is read all the same and kept for when the source registers.
var foreign = new SlaughterMeasurement("AnimalTraitsSystem.traits", "ASM.TestForeignWeight", "ASM.TestForeignWeightDesc");
Scribe_Values.Load(new Dictionary<string, object?> { ["signalWeights"] = "AnimalTraitsSystem.traits=250;diseases=300" }, loaded.ExposeData);
Check(weightsRule, "a weight of a measurement no source brings now is read all the same: the file is read before the sources register",
    loaded.GetSignalWeight(foreign) == 250 && loaded.GetSignalWeight(SlaughterMeasurement.Diseases) == 300);
// The field is the one store of the weights: a line written into it from outside — by the bridge of the game, as
// update_mod_settings does — is read at once and is what the file keeps; it is not lost behind a table of the settings.
var external = new ASMSettings();
external.signalWeights = "AnimalTraitsSystem.traits=250;diseases=300";
Check(weightsRule, "an external write of the line is read at once: the weights come from the field, whoever set it",
    external.GetSignalWeight(foreign) == 250 && external.GetSignalWeight(SlaughterMeasurement.Diseases) == 300 && external.HasSignalWeights(),
    $"{external.GetSignalWeight(foreign)?.ToString() ?? "none"}, {external.GetSignalWeight(SlaughterMeasurement.Diseases)?.ToString() ?? "none"}");
var externalSaved = Scribe_Values.Save(external.ExposeData);
Check(weightsRule, "…and is what the file keeps: saved, the file holds the external line as it was written",
    externalSaved.TryGetValue("signalWeights", out var externalLine) && externalLine is "AnimalTraitsSystem.traits=250;diseases=300",
    $"{string.Join(",", externalSaved.Select(pair => $"{pair.Key}={pair.Value}"))}");
external.SetSignalWeight(fourth, 400);
// A line written under a culture with digits of its own keeps the digits of the file: the weights are written in the
// invariant culture, as the rest of the mod writes its numbers.
var savedCulture = CultureInfo.CurrentCulture;
var savedUiCulture = CultureInfo.CurrentUICulture;

try
{
    CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
    CultureInfo.CurrentUICulture = new CultureInfo("ar-SA");
    Same(weightsRule, "the line is written with the digits of the file whatever the culture of the game: under ar-SA the weight 250 is «third=250»",
        Weighted(third, 250).signalWeights, "third=250");
}
finally
{
    CultureInfo.CurrentCulture = savedCulture;
    CultureInfo.CurrentUICulture = savedUiCulture;
}

// A measurement without an identifier — a broken integration brought it — is no measurement: the default weight, no crash.
var nullId = new SlaughterMeasurement(null!, "ASM.TestNullId", "ASM.TestNullIdDesc");
var emptyId = new SlaughterMeasurement("", "ASM.TestEmptyId", "ASM.TestEmptyIdDesc");
settings = Weighted(third, 200);
ASMMod.Settings = settings;
Check(weightsRule, "a measurement without an identifier (null or empty) is no measurement: no weight is kept for it, the default weight, no crash",
    settings.GetSignalWeight(nullId) == null && settings.GetSignalWeight(emptyId) == null
    && SlaughterSignalWeightsHelper.GetWeight(nullId) == 100 && SlaughterSignalWeightsHelper.GetWeight(emptyId) == 100);
Same(weightsRule, "…its sources go at the default weight through the core, and the list is built",
    Shown(With("healthy", 3f), [new Source("no id", _ => -1f, nullId), new Source("empty id", _ => 1f, emptyId)]), "0 | no id -1.00, empty id 1.00, diseases 0.00");
Check(weightsRule, "…and draw no slider: the measurement of such a source is read as none",
    SlaughterSignalWeightsHelper.GetMeasurement(new Source("no id", _ => 0f, nullId)) == null && SlaughterSignalWeightsHelper.GetMeasurement(new Source("empty id", _ => 0f, emptyId)) == null);
// The other side of it: setting the weight of such a measurement keeps nothing — the line of the field and the file get no
// entry. Without the guard the weight went under the empty identifier — «=250;third=200», an entry the next read drops, the
// weight lost in silence — and the null identifier threw.
var noId = Weighted(third, 200);
noId.SetSignalWeight(emptyId, 250);
string noIdFact = $"{noId.signalWeights} | {string.Join(",", Scribe_Values.Save(noId.ExposeData).Select(pair => $"{pair.Key}={pair.Value}"))}";

try
{
    noId.SetSignalWeight(nullId, 0);
    noIdFact += $" / null: {noId.signalWeights}";
}
catch (Exception e)
{
    noIdFact += $" / null: {e.GetType().Name}";
}

Same(weightsRule, "…and setting the weight of such a measurement changes nothing: the line of the field and the file get no entry",
    noIdFact, "third=200 | signalWeights=third=200 / null: third=200");

// An identifier off the contract — «a;b», «a=b», spaces — is no identifier either: the file keeps «Id=weight» and
// reads the line apart by «;» and «=», so the weight of such a measurement is lost in silence or read as the weight
// of a foreign one — «a;b=250» ties 250 to the measurement «b».
var semiId = new SlaughterMeasurement("a;b", "ASM.TestBadId", "ASM.TestBadIdDesc");
var equalsId = new SlaughterMeasurement("a=b", "ASM.TestBadId", "ASM.TestBadIdDesc");
var spacedId = new SlaughterMeasurement(" ", "ASM.TestBadId", "ASM.TestBadIdDesc");
var badIds = Weighted(third, 200);
badIds.SetSignalWeight(semiId, 250);
badIds.SetSignalWeight(equalsId, 250);
badIds.SetSignalWeight(spacedId, 250);
string badIdFact = $"{badIds.signalWeights} | {string.Join(",", Scribe_Values.Save(badIds.ExposeData).Select(pair => $"{pair.Key}={pair.Value}"))}";
Check(weightsRule, "an identifier off the contract («a;b», «a=b», spaces) is no measurement: no weight is kept, no slider, and the weight of another measurement stands",
    badIds.GetSignalWeight(semiId) == null && badIds.GetSignalWeight(equalsId) == null && badIds.GetSignalWeight(spacedId) == null
    && SlaughterSignalWeightsHelper.GetMeasurement(new Source("semi", _ => 0f, semiId)) == null
    && SlaughterSignalWeightsHelper.GetMeasurement(new Source("equals", _ => 0f, equalsId)) == null
    && SlaughterSignalWeightsHelper.GetMeasurement(new Source("spaced", _ => 0f, spacedId)) == null
    && badIdFact == "third=200 | signalWeights=third=200", badIdFact);

// A field written to null from outside is read as the empty line: every weight at its default, no crash in the reset or the
// file. In the game the null line is written as an element with IsNull="True" and read back as null (Verse.Scribe_Values,
// Look) — and goes as the empty line, as the checks «a field written to null from outside…» read it; the stand-in's Save
// writes nothing for null. What holds in both: the file gets no entry of a weight.
var nulled = Weighted(third, 200);
nulled.signalWeights = null!;
var nulledSaved = Scribe_Values.Save(nulled.ExposeData);
Check(weightsRule, "a field written to null from outside is read as the empty line: no weight is kept, nothing to reset, the file gets no entry of a weight, no crash",
    nulled.GetSignalWeight(third) == null && !nulled.HasSomethingToReset() && (!nulledSaved.TryGetValue("signalWeights", out var nulledLine) || nulledLine is null or ""));
nulled.Reset();
Check(weightsRule, "…and the reset of it does not crash: nothing to reset afterwards", !nulled.HasSomethingToReset());
ASMMod.Settings = null!;

Check(weightsRule, "…a weight set through the settings after an external write goes on top of the external line, in the file too",
    external.GetSignalWeight(fourth) == 400 && external.GetSignalWeight(foreign) == 250
    && Scribe_Values.Save(external.ExposeData).TryGetValue("signalWeights", out var merged) && merged is "AnimalTraitsSystem.traits=250;diseases=300;fourth=400",
    $"{external.signalWeights}");
Scribe_Values.Load(new Dictionary<string, object?> { ["signalWeights"] = "third=abc;diseases=300;;=5;fourth" }, loaded.ExposeData);
Check(weightsRule, "a damaged line is read as what it has: an entry without an identifier or without a number is skipped",
    loaded.GetSignalWeight(third) == null && loaded.GetSignalWeight(SlaughterMeasurement.Diseases) == 300 && loaded.GetSignalWeight(fourth) == null);
Check(weightsRule, "a weight that is not the default leaves something to reset; at the defaults there is nothing",
    new ASMSettings().HasSomethingToReset() == false && Weighted(third, 300).HasSomethingToReset());
var same = Weighted(third, 200);
same.SetSignalWeight(third, 100);
Check(weightsRule, "a weight set back to its default is no setting any more: nothing is kept, nothing to reset", same.GetSignalWeight(third) == null && !same.HasSomethingToReset());
var reset = Weighted(third, 200);
reset.SetSignalWeight(fourth, 0);
reset.SetSignalWeight(SlaughterMeasurement.Diseases, 1000);
var version = SettingsChangeTracker.Version;
reset.Reset();
Check(weightsRule, "the reset returns every weight to its default: nothing is set and the file gets no entry of a weight",
    reset.GetSignalWeight(third) == null && reset.GetSignalWeight(fourth) == null && reset.GetSignalWeight(SlaughterMeasurement.Diseases) == null && Scribe_Values.Save(reset.ExposeData).Count == 0);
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
string Frame(params (string Key, int Weight)[] sliders) =>
    $"{string.Join(" | ", boxes.Select(key => $"box {key}"))} | button {ASMKeys.GravshipSettingsStay}"
    + (sliders.Length == 0 ? "" : " | " + string.Join(" | ", sliders.SelectMany(slider => new[] { $"slider {Label(slider.Key, slider.Weight)}", $"check {Label(slider.Key, slider.Weight)}" }))) + $" | button {ASMKeys.ResetModSettings}";
(string Key, int Weight)[] SlidersOf(params (SlaughterMeasurement Measurement, int Weight)[] of) =>
    of.Select(slider => (slider.Measurement.LabelKey, slider.Weight)).ToArray();
// The checkboxes of the frame as the stand-in remembers them: the label of the row's slider and "(unticked)" for a bare box.
string ChecksDrawn() => string.Join(" | ", Widgets.Checks.Select(check => $"check {check.row}{(check.ticked ? "" : " (unticked)")}"));
string ChecksOf(params (string Key, int Weight)[] rows) =>
    string.Join(" | ", rows.Select(row => $"check {Label(row.Key, row.Weight)}{(row.Weight == 0 ? " (unticked)" : "")}"));
bool LastCheck(int weight, bool ticked) => Widgets.Checks.Count > 0 && Widgets.Checks[^1].row == Label(ASMKeys.SettingSignalWeightDiseases, weight) && Widgets.Checks[^1].ticked == ticked;
void ClickCheck(int weight) => Listing_Standard.Clicks.Add($"check {Label(ASMKeys.SettingSignalWeightDiseases, weight)}");

Widgets.Checks.Clear();
TooltipHandler.Tips.Clear();
Draw();
Same(weightsRule, "without sources the window draws one slider — the diseases — after the gravship row and before the reset button", string.Join(" | ", Listing_Standard.Drawn), Frame((ASMKeys.SettingSignalWeightDiseases, 100)));
Check(weightsRule, "…with its weight 100 % in the label, the slider from 0 to 10 and the value 1",
    Listing_Standard.Sliders.Count == 1 && Listing_Standard.Sliders[0] == (Label(ASMKeys.SettingSignalWeightDiseases, 100), 1f, 0f, 10f), $"{Listing_Standard.Sliders.Count} slider(s)");
Check(weightsRule, "…and the tooltip of the weight on its label",
    Listing_Standard.Tips.Any(tip => tip.Label == Label(ASMKeys.SettingSignalWeightDiseases, 100) && tip.Tooltip == ASMKeys.SettingSignalWeightDiseasesDesc));
Check(onRule, "one checkbox in the row of the weight — the size of the game's checkbox, ticked at 100 % — with the tooltip common to every row",
    Widgets.Checks.Count == 1 && Widgets.Checks[0].row == Label(ASMKeys.SettingSignalWeightDiseases, 100) && Widgets.Checks[0].ticked
    && Widgets.Checks[0].rect.width == Widgets.CheckboxSize && TooltipHandler.Tips.Contains(ASMKeys.SettingSignalOffDesc), ChecksDrawn());
version = SettingsChangeTracker.Version;
Draw();
Count(weightsRule, "a frame without a change tells the change tracker nothing", SettingsChangeTracker.Version - version, 0);
// A field written to null from outside: the window draws the default frame and does not crash.
ASMMod.Settings.signalWeights = null!;
Draw();
Same(weightsRule, "…with the field written to null from outside the window draws the default frame, no crash", Sliders(), $"slider {Label(ASMKeys.SettingSignalWeightDiseases, 100)}");
ASMMod.Settings.SetSignalWeight(SlaughterMeasurement.Diseases, 100);
Listing_Standard.SliderValues[Label(ASMKeys.SettingSignalWeightDiseases, 100)] = 3.72f;
version = SettingsChangeTracker.Version;
Draw();
Same(weightsRule, "a value queued on the slider (3.72) comes back snapped to the step — 370 %", ASMMod.Settings.GetSignalWeight(SlaughterMeasurement.Diseases)?.ToString(), "370");
Count(weightsRule, "…and tells the change tracker once", SettingsChangeTracker.Version - version, 1);
Draw();
Same(weightsRule, "…the next frame's label shows the new value", Sliders(), $"slider {Label(ASMKeys.SettingSignalWeightDiseases, 370)}");
version = SettingsChangeTracker.Version;
Draw();
Count(weightsRule, "the same value on the next frame tells the tracker nothing", SettingsChangeTracker.Version - version, 0);
Listing_Standard.SliderValues[Label(ASMKeys.SettingSignalWeightDiseases, 370)] = 12.34f;
Draw();
Same(weightsRule, "a value over the range (1234 %) comes back at the bound — 1000 %", ASMMod.Settings.GetSignalWeight(SlaughterMeasurement.Diseases)?.ToString(), "1000");
Listing_Standard.SliderValues[Label(ASMKeys.SettingSignalWeightDiseases, 1000)] = 0f;
Draw();
Same(weightsRule, "the least value of the slider is 0 %", ASMMod.Settings.GetSignalWeight(SlaughterMeasurement.Diseases)?.ToString(), "0");

// «Включение сигналов»: the checkbox of the row, a click on it queued by the line the frame drew. The stand-in remembers
// the box as it was drawn — before the click of its frame —, so the state after a click is read on the next frame.
Widgets.Checks.Clear();
Draw();
Check(onRule, "the slider dragged to 0 unticks the checkbox of its row: the next frame shows it unticked at 0 %", LastCheck(0, false), ChecksDrawn());
ClickCheck(0);
version = SettingsChangeTracker.Version;
Draw();
Draw();
Check(onRule, "a click on the unticked box sets the weight back to its default: nothing is kept, the line of the field is empty, the file gets no entry; the next frame shows the box ticked at 100 %",
    ASMMod.Settings.GetSignalWeight(SlaughterMeasurement.Diseases) == null && ASMMod.Settings.signalWeights == "" && Scribe_Values.Save(ASMMod.Settings.ExposeData).Count == 0 && LastCheck(100, true),
    $"{ASMMod.Settings.GetSignalWeight(SlaughterMeasurement.Diseases)} | {ASMMod.Settings.signalWeights} | {ChecksDrawn()}");
Count(onRule, "…and tells the change tracker once — the frame after the click adds nothing", SettingsChangeTracker.Version - version, 1);
ClickCheck(100);
version = SettingsChangeTracker.Version;
Draw();
Draw();
Check(onRule, "a click on the ticked box sets the weight to 0 % — the line of the field keeps «diseases=0» and the file gets it; the next frame shows the box unticked at 0 % — and tells the change tracker once",
    ASMMod.Settings.GetSignalWeight(SlaughterMeasurement.Diseases) == 0 && ASMMod.Settings.signalWeights == "diseases=0"
    && Scribe_Values.Save(ASMMod.Settings.ExposeData).TryGetValue("signalWeights", out var off) && off is "diseases=0"
    && SettingsChangeTracker.Version - version == 1 && LastCheck(0, false),
    $"{ASMMod.Settings.signalWeights} | tracker +{SettingsChangeTracker.Version - version} | {ChecksDrawn()}");
version = SettingsChangeTracker.Version;
Draw();
Check(onRule, "a frame without a click and without a change tells the change tracker nothing — the unticked box is still in the frame",
    SettingsChangeTracker.Version - version == 0 && LastCheck(0, false), $"{SettingsChangeTracker.Version - version} | {ChecksDrawn()}");
var fromFile = new ASMSettings();
Scribe_Values.Load(new Dictionary<string, object?> { ["signalWeights"] = "diseases=0" }, fromFile.ExposeData);
ASMMod.Settings = fromFile;
Draw();
Check(onRule, "a weight of 0 read from the file — «diseases=0» in the line of the field — draws the box unticked at 0 %, and there is something to reset",
    LastCheck(0, false) && fromFile.HasSomethingToReset(), ChecksDrawn());
fromFile.Reset();
Draw();
Check(onRule, "the reset ticks every box: the weight is back at its default and the checkbox is ticked at 100 %",
    fromFile.GetSignalWeight(SlaughterMeasurement.Diseases) == null && LastCheck(100, true), ChecksDrawn());
ASMMod.Settings.SetSignalWeight(SlaughterMeasurement.Diseases, 200);
ClickCheck(200);
Draw();
var afterOff = ASMMod.Settings.GetSignalWeight(SlaughterMeasurement.Diseases);
ClickCheck(0);
Draw();
Draw();
Check(onRule, "the weight before the click is not kept: 200 % unticked — 0 %, ticked again — the default 100 %, not 200 %",
    afterOff == 0 && ASMMod.Settings.GetSignalWeight(SlaughterMeasurement.Diseases) == null && LastCheck(100, true),
    $"{afterOff} | {ASMMod.Settings.GetSignalWeight(SlaughterMeasurement.Diseases)} | {ChecksDrawn()}");
// Back to the weight 0 the checks of the sources below are written against.
ASMMod.Settings.SetSignalWeight(SlaughterMeasurement.Diseases, 0);

ServiceRegistry.Add<IPawnSlaughterSignals>(new Source("fourth", _ => 0f, fourth));
Check(weightsRule, "with a registered source of a measurement it is measured; another one, without a source, is not",
    SlaughterSignalWeightsHelper.IsMeasured(fourth) && !SlaughterSignalWeightsHelper.IsMeasured(third));
Same(weightsRule, "…and the measured list names it before the diseases", Measurements(), "fourth, diseases");
Listing_Standard.SliderValues.Clear();
Draw();
Same(weightsRule, "the window draws the slider of the measurement outside the core under its own label before the one of the diseases; a measurement without a source — no slider of it",
    string.Join(" | ", Listing_Standard.Drawn), Frame(SlidersOf((fourth, 100), (SlaughterMeasurement.Diseases, 0))));
Check(weightsRule, "…with the tooltip of the measurement on its label",
    Listing_Standard.Tips.Any(tip => tip.Label == Label(fourth.LabelKey, 100) && tip.Tooltip == fourth.DescriptionKey));
Listing_Standard.SliderValues[Label(fourth.LabelKey, 100)] = 2.5f;
version = SettingsChangeTracker.Version;
Draw();
Same(weightsRule, "a value queued on the slider of the measurement outside the core (2.5) comes back under its identifier — 250 %", ASMMod.Settings.GetSignalWeight(fourth)?.ToString(), "250");
Count(weightsRule, "…and tells the change tracker once", SettingsChangeTracker.Version - version, 1);
ServiceRegistry.Add<IPawnSlaughterSignals>(new Source("third", _ => 0f, third));
ServiceRegistry.Add<IPawnSlaughterSignals>(new Source("third again", _ => 0f, third));
Draw();
Same(weightsRule, "two sources of one measurement — one slider; the measurements go by the place they name, not by the order of their registration — the third before the fourth, the diseases last",
    Sliders(), string.Join(" | ", SlidersOf((third, 100), (fourth, 250), (SlaughterMeasurement.Diseases, 0)).Select(slider => $"slider {Label(slider.Key, slider.Weight)}")));
Widgets.Checks.Clear();
Draw();
Same(onRule, "one checkbox per measured measurement, in the row of its own slider — a measurement outside the core before the diseases; two sources of one measurement — one checkbox",
    ChecksDrawn(), ChecksOf((third.LabelKey, 100), (fourth.LabelKey, 250), (ASMKeys.SettingSignalWeightDiseases, 0)));

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

string Measurements() => string.Join(", ", SlaughterSignalWeightsHelper.GetMeasured().Select(measurement => measurement.Id));

static ASMSettings Weighted(SlaughterMeasurement measurement, int weight)
{
    var settings = new ASMSettings();
    settings.SetSignalWeight(measurement, weight);
    return settings;
}

// A source of the contract by a table: the value an animal is given, under the name the log line shows; the measurement
// it names — none by default: the default weight.
sealed class Source(string name, Func<Pawn, float> of, SlaughterMeasurement? measurement = null) : IPawnSlaughterSignals
{
    public string Name => name;

    public SlaughterMeasurement? Measurement => measurement;

    public float GetSignals(Pawn pawn) => of(pawn);
}

// A source whose measurement fails on the read.
sealed class MeasurementFails : IPawnSlaughterSignals
{
    public string Name => "measurement fails";

    public SlaughterMeasurement? Measurement => throw new InvalidOperationException("the measurement is broken");

    public float GetSignals(Pawn pawn) => 0f;
}
