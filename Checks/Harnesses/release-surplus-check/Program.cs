// The kinds set to release their surplus to the wild rather than be slaughtered by it (Specs/surplus-release.md), run on
// the real mod assembly outside the game: what the limits stage does for such a kind — the same animals the slaughter
// gets, into the release list and not into the slaughter one; the protections as in slaughter; the force-cull keeping its
// animals — the designation of the game the mod sets and removes (ReleaseDesignationHelper.Sync against the stand-in's
// DesignationManager), the kind's reset, the save, the preset, the choice log, and the geometry of the table's new column.
// Not here: the map's tick that asks for the list (the game run's release-surplus.lua), the checkbox itself.
// The game's assembly is a stand-in (asm-stub).
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using ASM;
using RimWorld;
using Verse;

var failures = 0;
var checks = 0;

// What a check compares; null is a value a notice may give.
void Check(string name, object? actual, object? expected)
{
    checks++;
    var same = Equals(actual, expected);

    if (!same)
    {
        failures++;
    }

    string Show(object? value) => (value?.ToString() ?? "null").Replace("\r\n", "\n").Replace("\n", "\\n");
    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {Show(actual)}{(same ? "" : $", expected [{Show(expected)}]")}");
}

// What the game logs in red must not appear where the game would show none: the check counts the lines.
void CheckNoErrors(string name)
{
    Check(name, Log.Errors.Count, 0);
    Log.Errors.Clear();
}

ThingDef Kind(string name) => new() { defName = name, label = name.ToLowerInvariant(), race = new RaceProperties { lifeStageAges = [new LifeStageAge { def = new LifeStageDef { reproductive = false } }, new LifeStageAge { def = new LifeStageDef { reproductive = true } }] } };

// The kinds of the save round trip are registered: the dictionary of a kind's settings keeps them by def name.
var cow = GenDefDatabase.Register(Kind("Cow"));
var hen = GenDefDatabase.Register(Kind("Hen"));

PawnRelationDefOf.Bond = new PawnRelationDef { defName = "Bond", label = "bond" };
HediffDefOf.Pregnant = new HediffDef { defName = "Pregnant", label = "pregnant" };
DesignationDefOf.Slaughter = new DesignationDef { defName = "Slaughter" };
DesignationDefOf.ReleaseAnimalToWild = new DesignationDef { defName = "ReleaseAnimalToWild" };

int nextId = 1;

// A colony animal of the kind: its sex, whether its stage can breed, its age in years, and how many bonds it has.
Pawn Animal(ThingDef kind, string name, Gender gender, bool reproductive, float years, int bonds = 0)
{
    var pawn = new Pawn { def = kind, LabelShort = name, gender = gender, thingIDNumber = nextId++ };
    pawn.ageTracker.AgeBiologicalTicks = (long)(years * GenDate.TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = reproductive;

    if (bonds > 0)
    {
        pawn.relations.Counts[PawnRelationDefOf.Bond] = bonds;
    }

    return pawn;
}

void MakePregnant(Pawn pawn) => pawn.health.hediffSet.hediffs.Add(new Hediff { def = HediffDefOf.Pregnant! });

// Seven adult females of the cow, the first the oldest: the order the limits cut them in by default.
List<Pawn> Cows(int count = 7, float oldest = 10f) =>
    [.. Enumerable.Range(1, count).Select(i => Animal(cow, $"F{i}", Gender.Female, true, oldest - i))];

// Vanilla's config of the kind: the limits (-1 — none) and the two flags.
AutoSlaughterConfig Config(ThingDef animal, int total = -1, int males = -1, int malesYoung = -1, int females = -1, int femalesYoung = -1, bool bonded = false, bool pregnant = false) => new()
{
    animal = animal,
    maxTotal = total,
    maxMales = males,
    maxMalesYoung = malesYoung,
    maxFemales = females,
    maxFemalesYoung = femalesYoung,
    allowSlaughterBonded = bonded,
    allowSlaughterPregnant = pregnant
};

KindSettings Release(SlaughterSettings settings, ThingDef kind)
{
    var kindSettings = settings.GetKindSettings(kind);
    kindSettings.surplusAction = SurplusAction.Release;

    return kindSettings;
}

string Names(IEnumerable<Pawn> pawns) => string.Join(", ", pawns.Select(pawn => pawn.LabelShort));

// The engine's two lists, by name, and — under verbose logging — the breakdown as one text.
(string Slaughter, string Release, string Text) Build(List<Pawn> pawns, SlaughterSettings settings, bool log, params AutoSlaughterConfig[] configs)
{
    var manager = new AutoSlaughterManager { configs = [.. configs] };
    var selectionLog = new SlaughterSelectionLog(log);
    var writer = new StringWriter();
    var original = Console.Out;
    Console.SetOut(writer);
    List<Pawn> slaughter;
    var release = new List<Pawn>();

    try
    {
        slaughter = SlaughterListBuilder.Build(pawns, settings, manager, selectionLog, release);
        selectionLog.Write($"{slaughter.Count} of {pawns.Count} animals");
    }
    finally
    {
        Console.SetOut(original);
    }

    return (Names(slaughter), Names(release), writer.ToString().Replace("\r\n", "\n").TrimEnd('\n'));
}

// The engine's slaughter list alone, as before the release mode: the callers that pass no release list.
string Run(List<Pawn> pawns, SlaughterSettings settings, params AutoSlaughterConfig[] configs)
{
    var list = SlaughterListBuilder.Build(pawns, settings, new AutoSlaughterManager { configs = [.. configs] }, new SlaughterSelectionLog(false));

    return Names(list);
}

var globals = new GlobalSettings();

Console.WriteLine("Излишек — в отпускание");
var releaseSettings = new SlaughterSettings();
Release(releaseSettings, cow);
var seven = Cows();
var result = Build(seven, releaseSettings, true, Config(cow, females: 5));
Check("seven females at the limit of five: the first two of the bucket go to the release list", result.Release, "F1, F2");
Check("and none to the slaughter list", result.Slaughter, "");
Check("the older build without a release list gives the same two to the slaughter one", Run(seven, releaseSettings, Config(cow, females: 5)), "F1, F2");
Check("the total limit: four over it, the oldest first", Build(seven, releaseSettings, false, Config(cow, total: 3)).Release, "F1, F2, F3, F4");
Check("a kind without limits releases nothing", Build(seven, releaseSettings, false, Config(cow)).Release, "");
Check("a limit no animal exceeds releases nothing", Build(seven, releaseSettings, false, Config(cow, females: 7)).Release, "");

// The same animals the slaughter gets: two builds of one herd, with a direction of age and with rules, are one list.
var herd = Cows();
herd.Add(Animal(cow, "y1", Gender.Female, false, 0.9f));
herd.Add(Animal(cow, "y2", Gender.Female, false, 0.5f));
herd.Add(Animal(cow, "M3", Gender.Male, true, 3f, bonds: 2));
var slaughterSettings = new SlaughterSettings();
var cowSettings = slaughterSettings.GetKindSettings(cow);
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
cowSettings.prioritySettings.Add(RuleBucket.AdultFemale, new BondPriorityRule { has = false });
cowSettings.preferenceSettings.Set(RuleBucket.YoungFemale, SlaughterPreference.YoungestFirst);
Release(slaughterSettings, cow);
var withRules = Config(cow, females: 4, femalesYoung: 1, males: 0);
var slaughtered = Run(herd, slaughterSettings, withRules);
Check("with a direction of age and rules: the release list is what the slaughter list was — the same animals, the same order",
    Build(herd, slaughterSettings, false, withRules).Release, slaughtered);
Check("…and the slaughter list of the kind is empty then", Build(herd, slaughterSettings, false, withRules).Slaughter, "");
var otherKind = new SlaughterSettings();
Release(otherKind, hen);
Check("another kind in the release mode leaves the cow's list the slaughter's", Run(seven, otherKind, Config(cow, females: 5)), "F1, F2");
Check("and releases nothing of it here — no hens, and no limits", Build(seven, otherKind, false, Config(cow, females: 5), Config(hen, females: 1)).Release, "");
CheckNoErrors("the release list raises no error in the log");

Console.WriteLine("Защиты действуют как при забое");
SlaughterSettings Fresh()
{
    var settings = new SlaughterSettings();
    Release(settings, cow);

    return settings;
}

// An individually protected animal: the game's protection, as the protection column gives it.
var game = new Game();
game.components.Add(new ASM_GameComp(game));
Current.Game = game;
var protectedHerd = Cows();
IndividualProtectionHelper.Toggle(protectedHerd[1]);
Check("an individually protected animal is no candidate", Build(protectedHerd, Fresh(), false, Config(cow, females: 5)).Release, "F1");
Check("…as in slaughter: the release list is what the slaughter list is", Build(protectedHerd, Fresh(), false, Config(cow, females: 5)).Release, Run(protectedHerd, new SlaughterSettings(), Config(cow, females: 5)));
IndividualProtectionHelper.Toggle(protectedHerd[1]);

// A pregnant female in Never mode is no candidate at all.
var pregnantHerd = Cows();
MakePregnant(pregnantHerd[1]);
Check("a pregnant female in Never mode is no candidate", Build(pregnantHerd, Fresh(), false, Config(cow, females: 5)).Release, "F1");

// Defer mode: she counts toward the limit and is spared when it comes up at her — deferred, not released.
var deferSettings = Fresh();
deferSettings.pregnantSlaughter.Set(cow, PregnantSlaughterMode.Defer);
var deferred = Build(pregnantHerd, deferSettings, true, Config(cow, females: 5));
Check("in Defer mode a pregnant female the limit comes up at is dropped instead of released", deferred.Release, "F1");
Check("the line of the bucket names her among the deferred", deferred.Text.Contains("to release 1: F1; pregnant deferred: F2"), true);
Check("and the line of the animal says so", deferred.Text.Contains("F2 — ") && deferred.Text.Contains("deferred as pregnant"), true);

// Always mode, with the vanilla pregnant flag on: she closes her bucket, released last.
var alwaysSettings = Fresh();
alwaysSettings.pregnantSlaughter.Set(cow, PregnantSlaughterMode.Always);
Check("in Always mode the pregnant female is released — last, behind the others", Build(pregnantHerd, alwaysSettings, false, Config(cow, females: 5, pregnant: true)).Release, "F1, F3");

// A bonded animal with the vanilla bonded checkbox off.
var bondedHerd = Cows();
bondedHerd[1] = Animal(cow, "F2", Gender.Female, true, 9f, bonds: 1);
Check("a bonded animal with the checkbox off is no candidate", Build(bondedHerd, Fresh(), false, Config(cow, females: 5)).Release, "F1");
Check("with the checkbox on she is one", Build(bondedHerd, Fresh(), false, Config(cow, females: 5, bonded: true)).Release, "F1, F2");

// The protection rules keep their animals, and these fill the limit.
var ruleSettings = Fresh();
ruleSettings.GetKindSettings(cow).specialRules.protectRules.Add([new ConditionProtectRule { condition = new BondCondition { has = true }, keepCount = 2 }]);
var keptHerd = Cows();
keptHerd[1] = Animal(cow, "F2", Gender.Female, true, 9f, bonds: 1);
keptHerd[2] = Animal(cow, "F3", Gender.Female, true, 8f, bonds: 1);
Check("two the protection rules keep and five more at the limit of seven: nothing to release", Build(keptHerd, ruleSettings, false, Config(cow, females: 7)).Release, "");
Check("at the limit of five: two — and none of the kept", Build(keptHerd, ruleSettings, false, Config(cow, females: 5)).Release, "F1, F4");

Console.WriteLine("Обязательный забой остаётся забоем");
var cullSettings = Fresh();
cullSettings.GetKindSettings(cow).specialRules.forceCullRules.Add([new ConditionCullRule { condition = new BondCondition { has = true } }]);
var cullHerd = Cows();
cullHerd[1] = Animal(cow, "F2", Gender.Female, true, 9f, bonds: 1);
// The bonded checkbox is on, so the limit takes her too: the force-cull wins over the release.
var culled = Build(cullHerd, cullSettings, true, Config(cow, females: 5, bonded: true));
Check("an animal under a force-cull rule is slaughtered", culled.Slaughter, "F2");
Check("and not released — though the limit took it too", culled.Release, "F1");
Check("the log tells that it left the release list for the slaughter one",
    culled.Text.Split('\n').FirstOrDefault(line => line.Contains("release list"))?.Trim() ?? "none",
    "left the release list for the slaughter list — the force-cull is stronger: F2");
var cullAlone = Build(cullHerd, cullSettings, false, Config(cow));
Check("under a force-cull rule alone, without limits: slaughtered, nothing released", $"{cullAlone.Slaughter}|{cullAlone.Release}", "F2|");
Check("without a release list the limits go to the slaughter list, whatever the mode — the callers that pass none",
    Run(cullHerd, cullSettings, Config(cow, females: 5)), "F1, F2");
CheckNoErrors("the force-cull over the release list raises no error in the log");

Console.WriteLine("Обозначение „Отпустить на волю“");
var map = new Map();
var manager = map.designationManager;
Designation? On(Pawn pawn) => manager.DesignationOn(pawn, DesignationDefOf.ReleaseAnimalToWild);
Pawn OnMap(string name)
{
    var pawn = Animal(cow, name, Gender.Female, true, 2f);
    pawn.Map = map;

    return pawn;
}

var a = OnMap("A");
var b = OnMap("B");
var c = OnMap("C");
var d = OnMap("D");
var e = OnMap("E");
var none = new List<Pawn>();
var own = ReleaseDesignationHelper.Sync(map, [a, b], none);
Check("an animal of the list without the designation gets it", $"{On(a) != null}|{On(b) != null}", "True|True");
Check("it is the game's «Release to the wild» on the animal", $"{On(a)!.def.defName}|{On(a)!.target.Thing == a}", "ReleaseAnimalToWild|True");
Check("the call returns the animals whose designation is the mod's own", Names(own), "A, B");

// The player's «Slaughter» is stronger.
manager.AddDesignation(new Designation(c, DesignationDefOf.Slaughter));
manager.Calls = 0;
Check("an animal under the player's «Slaughter» gets no release designation — and the mod's own list is empty for it",
    $"{On(c) == null}|{Names(ReleaseDesignationHelper.Sync(map, [c], none))}|{manager.Calls}", "True||0");
manager.RemoveDesignation(manager.DesignationOn(c, DesignationDefOf.Slaughter)!);

// What left the list loses the designation; what stays keeps it.
manager.Calls = 0;
own = ReleaseDesignationHelper.Sync(map, [a], own);
Check("an animal that left the list loses its designation", $"{On(a) != null}|{On(b) == null}", "True|True");
Check("the call that took one down touched the designations once and returned the one left", $"{manager.Calls}|{Names(own)}", "1|A");

// The player's own designation: set by hand to an animal that was not in the mod's list.
manager.AddDesignation(new Designation(d, DesignationDefOf.ReleaseAnimalToWild));
manager.Calls = 0;
Check("a designation the player set by hand is left where it is — not adopted, not doubled",
    $"{On(d) != null}|{Names(ReleaseDesignationHelper.Sync(map, [d], none))}|{manager.Calls}|{Log.Errors.Count}", "True||0|0");
Check("…and not taken down when the animal is no longer in the list",
    (ReleaseDesignationHelper.Sync(map, [], none).Count, On(d) != null, manager.Calls), (0, true, 0));

// An animal off the map: nothing is set, nothing is taken down.
var off = OnMap("OFF");
off.Map = null;
Check("an animal off the map gets no designation", On(off) == null && Names(ReleaseDesignationHelper.Sync(map, [off], none)) == "", true);
off.Map = map;
ReleaseDesignationHelper.Sync(map, [off], none);
off.Map = null;
manager.Calls = 0;
Check("one that left the map keeps what it has — the map does not reach it",
    (ReleaseDesignationHelper.Sync(map, [], [off]).Count, On(off) != null, manager.Calls), (0, true, 0));
off.Map = map;

// An unchanged list: no write at all.
manager.Calls = 0;
Check("an unchanged list writes nothing to the designations", $"{manager.Calls}|{Names(ReleaseDesignationHelper.Sync(map, [a], [a]))}", "0|A");
CheckNoErrors("the designations raise no error in the log");
Current.Game = null;

Console.WriteLine("Сброс вида");
var resetSettings = Fresh();
var resetKind = resetSettings.GetKindSettings(cow);
Check("a kind with the release mode alone is customized", $"{resetKind.Customized}|{resetKind.IsPrioritiesCustomized(cow, globals)}|{resetKind.HasSomethingToReset(cow, globals)}", "True|False|True");
Check("…so the mod's list stands in for the game's", SlaughterListBuilder.ReplacesGameList(resetSettings, new AutoSlaughterManager { map = map }), true);
Check("a fresh kind's does not", SlaughterListBuilder.ReplacesGameList(new SlaughterSettings(), new AutoSlaughterManager { map = map }), false);
resetKind.Reset();
Check("the reset of the kind returns the slaughter", resetKind.surplusAction, SurplusAction.Slaughter);
Check("…nothing customized or to reset any more", $"{resetKind.Customized}|{resetKind.HasSomethingToReset(cow, globals)}", "False|False");
Release(resetSettings, cow);
resetKind.Reset(globals);
Check("the reset with the globals returns the slaughter", resetKind.surplusAction, SurplusAction.Slaughter);
Check("whether a map has designations of the mod to bring in line",
    $"{ReleaseDesignationHelper.IsInUse(new SlaughterSettings(), [])}|{ReleaseDesignationHelper.IsInUse(Fresh(), [])}|{ReleaseDesignationHelper.IsInUse(new SlaughterSettings(), [a])}",
    "False|True|True");
ReleaseDesignationHelper.Sync(map, [], []);

Console.WriteLine("Старые сейвы");
var savedKind = Fresh().GetKindSettings(cow);
var tree = ScribeTree.Save(savedKind.ExposeData);
var node = tree.SelectSingleNode("surplusAction");
Check("the release mode is written in the node surplusAction", node?.InnerText, "Release");
var loaded = new KindSettings();
ScribeTree.Load(tree, loaded.ExposeData);
Check("and reads back", loaded.surplusAction, SurplusAction.Release);
// A save from before the mode: no such node.
var oldTree = ScribeTree.Save(new KindSettings().ExposeData);
Check("the settings of a kind in the slaughter mode write no node — the default is not written, and that is the old save's shape", oldTree.SelectSingleNode("surplusAction"), null);
var oldNode = tree.SelectSingleNode("surplusAction")!;
tree.RemoveChild(oldNode);
var oldLoaded = new KindSettings();
ScribeTree.Load(tree, oldLoaded.ExposeData);
Check("a save without the node reads as slaughter — as it was", oldLoaded.surplusAction, SurplusAction.Slaughter);
CheckNoErrors("the save round trip raises no error in the log");

Console.WriteLine("Режим излишка вида");
var written = new KindSettings();
written.surplusAction = SurplusAction.Release;
var writtenTree = ScribeTree.Save(written.ExposeData);
var read = new KindSettings();
ScribeTree.Load(writtenTree, read.ExposeData);
Check("the mode of a kind's surplus is written and reads back by the same value", (writtenTree.SelectSingleNode("surplusAction")?.InnerText, read.surplusAction), ("Release", SurplusAction.Release));
var noNode = new KindSettings();
var noNodeTree = ScribeTree.Save(new KindSettings().ExposeData);
ScribeTree.Load(noNodeTree, noNode.ExposeData);
Check("a save of the slaughter mode has no node and reads as the slaughter", (noNodeTree.SelectSingleNode("surplusAction") == null, noNode.surplusAction), (true, SurplusAction.Slaughter));

Console.WriteLine("Пресет вида");
var presetSettings = Fresh();
var slice = presetSettings.GetKindSettings(cow).ToPreset(cow);
Check("the kind's slice carries the release mode", slice.SurplusAction, SurplusAction.Release);
var file = new V2KindPresetConverter().ToFile(slice, PresetScope.Kind);
var content = XElement.Parse(XElement.Parse(PresetSerializer.Serialize(file)).Element("Content")!.Value);
Check("the file of version 2 carries it as an attribute of the kind", (string?)content.Attribute("SurplusAction"), "Release");
var back = new V2KindPresetConverter().ToModel(file);
Check("and reads it back", back?.SurplusAction, SurplusAction.Release);
Check("a slice of a kind in the slaughter mode writes the slaughter", (string?)XElement.Parse(XElement.Parse(PresetSerializer.Serialize(new V2KindPresetConverter().ToFile(new SlaughterSettings().GetKindSettings(hen).ToPreset(hen), PresetScope.Kind))).Element("Content")!.Value).Attribute("SurplusAction"), "Slaughter");
// A file from before the mode: no such attribute.
var text = PresetSerializer.Serialize(file).Replace(" SurplusAction=\"Release\"", "");
var wrapper = PresetSerializer.Deserialize(text);
var oldContent = wrapper is null ? null : PresetSerializer.DeserializeContent<V2KindPreset>(wrapper, wrapper.Type);
Check("a file without the attribute reads as slaughter", (text.Contains("SurplusAction"), oldContent is null ? "null" : oldContent.SurplusAction.ToString()), (false, "Slaughter"));
Check("the model a file of version 1 fills — no such member there — is the slaughter", new KindPreset().SurplusAction, SurplusAction.Slaughter);
Check("the preset of all kinds takes a kind with the release mode alone",
    (string.Join(", ", presetSettings.ToPreset().Kinds.Select(k => k.AnimalDefName)), presetSettings.ToPreset().Kinds.Single().SurplusAction), ("Cow", SurplusAction.Release));
Check("…and one of a kind in the slaughter mode with nothing else has no kind", new SlaughterSettings().ToPreset().Kinds.Count, 0);
var applied = new SlaughterSettings();
applied.GetKindSettings(hen).FromPreset(slice, hen);
Check("a preset read into a kind sets its mode", applied.GetKindSettings(hen).surplusAction, SurplusAction.Release);
applied.GetKindSettings(hen).FromPreset(new KindPreset { AnimalDefName = "Hen" }, hen);
Check("and a preset without the mode returns it to the slaughter", applied.GetKindSettings(hen).surplusAction, SurplusAction.Slaughter);
CheckNoErrors("the preset round trip raises no error in the log");

Console.WriteLine("Журнал выбора");
var logResult = Build(seven, Fresh(), true, Config(cow, females: 5));
Check("the header of the kind in the release mode ends with the mode", logResult.Text.Contains("cow: total limit none, females 5 / young none, males none / young none; pregnant: Never; bonded: spared; surplus: release"), true);
Check("the line of the bucket says «to release»", logResult.Text.Contains("females: limit 5 (0 protected) — 7 candidates, to release 2: F1, F2; pregnant deferred: none"), true);
Check("the line of the animal names its outcome", (logResult.Text.Contains("F1 — "), logResult.Text.Contains("; release"), logResult.Text.Contains("; culled")), (true, true, false));
var totalLog = Build(seven, Fresh(), true, Config(cow, total: 3));
Check("the line of the total limit says it too", totalLog.Text.Contains("total: limit 3 (0 protected) — 7 left after the buckets, to release 4: F1, F2, F3, F4; pregnant deferred: none"), true);
var slaughterLog = Build(seven, new SlaughterSettings(), true, Config(cow, females: 5));
Check("the lines of a kind in the slaughter mode are as before", (slaughterLog.Text.Contains("bonded: spared"), slaughterLog.Text.Contains("to release"), slaughterLog.Text.Contains("culled 2: F1, F2"), slaughterLog.Text.Contains("; culled")), (true, false, true, true));
Check("…and no surplus in its header", slaughterLog.Text.Contains("surplus"), false);
CheckNoErrors("the choice log raises no error in the log");

Console.WriteLine("Переключатель вида — the geometry of the column");
var mod = typeof(KindSettings).Assembly;
var columns = mod.GetType("ASM.SlaughterColumns")!;
object Const(string name) => columns.GetField(name, BindingFlags.Public | BindingFlags.Static)!.GetRawConstantValue()!;
Check("the «Surplus» group stands between the protection and the configure button",
    $"{Const("XRelT")}|{Const("XConfig")}|{Const("TableWidth")}|{(float)Const("XRelT") + (float)Const("WToggle") == (float)Const("XConfig")}|{(float)Const("XProtT") + 2 * (float)Const("WProt") == (float)Const("XRelT")}",
    "1166|1238|1338|True|True");
var header = mod.GetType("ASM.SlaughterTableHeader")!;
var groups = (Array)header.GetField("Groups", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
var subCells = (Array)header.GetField("SubCells", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
string Tell(Array array) => string.Join(" ; ", array.Cast<object>().Select(item => $"({string.Join("|", Enumerable.Range(0, ((ITuple)item).Length).Select(i => ((ITuple)item)[i]))})"));
Check("the header has the group's title", Tell(groups).Contains("(1166|72|ASM.ReleaseSurplusHeader)"), true);
Check("…and its sub-column with the label and the tip", Tell(subCells).Contains("(1166|72|ASM.ReleaseSurplusAllow|ASM.ReleaseSurplusTip)"), true);
Check("the group is the last before the button: nothing between them", $"{groups.Length}|{subCells.Length}", "9|18");
var row = mod.GetType("ASM.SlaughterTableRow")!;
var rowPaint = row.GetField("ReleasePaintCol", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue();
Check("the row's surplus toggle paints as the bonded one does — in a column of its own", ((int)rowPaint!, row.GetMethod("ReleaseToggle", BindingFlags.NonPublic | BindingFlags.Static) != null), (3, true));
Check("the three keys are named", (ASMKeys.ReleaseSurplusHeader, ASMKeys.ReleaseSurplusAllow, ASMKeys.ReleaseSurplusTip), ("ASM.ReleaseSurplusHeader", "ASM.ReleaseSurplusAllow", "ASM.ReleaseSurplusTip"));

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;
