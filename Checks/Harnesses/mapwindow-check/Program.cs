// The windows of one map, run on the real mod assemblies outside the game (Specs/slaughter-manager-window.md,
// «Смена карты»): which windows belong to a map, and when they must close. The windows are the mod's own, built by
// their constructors as the game builds them, on the stand-in's Window and WindowStack (TryRemove walks vanilla's
// steps: OnCloseRequest, PreClose, the stack itself, PostClose); a frame is the game's own WindowsUpdate loop — by
// index over the live list. The Animal Traits System picker is built without its constructor (it reads the game's
// traits) and given its map by hand.
// Checked: every window of the mod and of the integration derives from MapWindow; a window belongs to the map that
// was current when it opened and stays while that map is current — the same map set again changes nothing, as the
// world shown over it changes nothing; with another map current, every window of the map left closes in one frame
// and without the close sound, while the windows of the new map and the windows of others stay; the current map
// removed — another made current, or none — closes its windows the same way; the closing by a map change is not
// the player's: the kind window's report on closing is not shown, while the player's own closing still shows it;
// the asking before a change of the global settings (Dialog_ConfirmGlobalChange, the game's message box with one
// more row — the one window that cannot be a MapWindow) goes with the kind window that opened it: on a map change
// the window closes it, nothing applied. The preset windows opened from the kind window (the kind's, a priorities
// list's, a special rules list's) go with it too — whichever way it closes, without the close sound — while the
// window of all the settings' presets, opened from the slaughter manager, stays (ASM-0031, Specs/presets.md,
// «Окно пресетов закрывается вместе с окном настроек вида»).
// The alert of the conflicts in the priority lists (ASM-0092, Specs/kind-settings.md, «Оповещение о конфликтах» and
// «Настройка оповещения о конфликтах»; Specs/validation-rules.md, «Оповещение о проблемах на всех картах»): the click's own
// step opens the first kind with problems of the current map, or — with a kind's window open — the kind after its own, all
// the maps of the game in their order being a ring, and goes to that kind's map as the game does for a jump of the player's;
// the kind window the click closes shows no report; the world shown or no map — the alert is inactive and the click does
// nothing; the setting off makes the alert inactive, and a settings file from before the setting reads it on.
// Not here: the drawing, and that a closed window leaves the screen in the game.
// The game's assembly is a stand-in (asm-stub).
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Runtime.CompilerServices;
using ASM;
using RimWorld;
using RimWorld.Planet;
using Verse;

var failures = 0;
var checks = 0;

// What a check compares; null is a value a window may give.
void Check(string name, object? actual, object? expected)
{
    checks++;
    var same = Equals(actual, expected);

    if (!same)
    {
        failures++;
    }

    string Show(object? value) => (value?.ToString() ?? "null").Replace("\n", "\\n");
    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {Show(actual)}{(same ? "" : $", expected [{Show(expected)}]")}");
}

// The registrations the game runs at startup, for the kind window's list of tabs.
foreach (var registration in new[] { typeof(KindPrioritySettingsRegistration), typeof(SpecialSettingsRegistration), typeof(PresetsRegistration), typeof(SpecialSettingsTabRegistration) })
{
    RuntimeHelpers.RunClassConstructor(registration.TypeHandle);
}

var stack = Find.WindowStack;
var integration = Assembly.Load("AnimalSlaughterManager.Integrations.AnimalTraitsSystem");
var pickerType = integration.GetType("ASM.Dialog_TraitPicker", true)!;
var mapProperty = typeof(MapWindow).GetProperty("Map", BindingFlags.Instance | BindingFlags.NonPublic)!;
var mapField = typeof(MapWindow).GetField("<Map>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!;

// The game's WindowsUpdate: once a frame, by index over the live list.
void Frames(int count)
{
    for (var frame = 0; frame < count; frame++)
    {
        for (var i = 0; i < stack.Windows.Count; i++)
        {
            stack.Windows[i].WindowUpdate();
        }
    }
}

// A new state: nothing open, nothing closed, nothing reported, this map current.
void Reset(Map? current)
{
    stack.Windows.Clear();
    stack.Removals.Clear();
    Messages.Shown.Clear();
    Find.CurrentMap = current;
}

T Open<T>(T window) where T : Window
{
    stack.Add(window);
    return window;
}

string OpenOf(params Window[] windows) => $"{windows.Count(stack.Windows.Contains)}/{windows.Length} open";
string Names(IEnumerable<Window> windows) => string.Join(", ", windows.Select(window => window.GetType().Name).OrderBy(name => name, StringComparer.Ordinal));
string Sounds() => $"{stack.Removals.Count(removal => removal.Sound)}/{stack.Removals.Count} with the close sound";

// A kind with sexes: the settings of its lists are split by sex and age.
var cow = GenDefDatabase.Register(new ThingDef
{
    defName = "Cow",
    label = "cow",
    race = new RaceProperties
    {
        hasGenders = true,
        lifeStageAges = [new LifeStageAge(), new LifeStageAge(), new LifeStageAge { def = new LifeStageDef { reproductive = true } }]
    }
});
var mapA = new Map();
var mapB = new Map();
var compA = new ASM_MapComp(mapA);
var compB = new ASM_MapComp(mapB);

// Every window of the mod on map A: six built by their constructors, the picker by hand.
Window[] OpenMapA()
{
    var settings = compA.settings;
    var kind = settings.GetKindSettings(cow);
    var picker = (Window)RuntimeHelpers.GetUninitializedObject(pickerType);
    mapField.SetValue(picker, mapA);

    return
    [
        Open(new Dialog_SlaughterManager(compA)),
        Open(new Dialog_KindSlaughterSettings(settings, cow)),
        Open(new Dialog_SettingsPresetBrowser(compA)),
        Open(new Dialog_KindSettingsPresetBrowser(cow, kind)),
        Open(new Dialog_KindPrioritiesListPresetBrowser(cow, RuleBucket.AdultMale, kind.prioritySettings)),
        Open(new Dialog_SpecialSettingsListPresetBrowser(cow, "ASM.CondPresetTitle", SpecialListKind.Protect, _ => { }, _ => true)),
        Open(picker),
    ];
}

Console.WriteLine("Смена карты: which windows belong to a map");
// What the two assemblies hold; a type the stand-in cannot load is not asked of.
Type[] WindowTypesOf(Assembly assembly)
{
    try
    {
        return assembly.GetTypes();
    }
    catch (ReflectionTypeLoadException e)
    {
        return [.. e.Types.Where(type => type is not null).Select(type => type!)];
    }
}

string TypeNames(IEnumerable<Type> types) => string.Join(", ", types.Select(type => type.Name).OrderBy(name => name, StringComparer.Ordinal));
var windowTypes = new[] { typeof(MapWindow).Assembly, integration }
    .SelectMany(WindowTypesOf)
    .Where(type => type.IsClass && !type.IsAbstract && typeof(Window).IsAssignableFrom(type))
    .ToList();
Check("the windows of the mod and of the integration", TypeNames(windowTypes),
    "Dialog_ConfirmGlobalChange, Dialog_KindPrioritiesListPresetBrowser, Dialog_KindSettingsPresetBrowser, Dialog_KindSlaughterSettings, Dialog_SettingsPresetBrowser, " +
    "Dialog_SlaughterManager, Dialog_SpecialSettingsListPresetBrowser, Dialog_TraitPicker");
// The one window not on MapWindow is the asking before a change of the global settings: the game's message box with
// one more row. It goes with the kind window that opened it — the last of the "Смена карты" blocks.
var notOnMap = windowTypes.Where(type => !typeof(MapWindow).IsAssignableFrom(type)).ToList();
Check("each derives from MapWindow: those that do not", TypeNames(notOnMap), "Dialog_ConfirmGlobalChange");
Check("…and the one that does not is the game's message box", notOnMap.Count == 1 && typeof(Dialog_MessageBox).IsAssignableFrom(notOnMap[0]), true);

Console.WriteLine("Смена карты: a window belongs to the map current when it opened, and stays while that map is current");
Reset(mapA);
var mapAWindows = OpenMapA();
var foreign = Open(new ForeignWindow());

foreach (var window in mapAWindows)
{
    Check($"{window.GetType().Name}: its map is the one current when it opened", mapProperty.GetValue(window), mapA);
}

Frames(3);
Check("three frames on: every window is still open", OpenOf(mapAWindows), "7/7 open");
Find.CurrentMap = mapA;
Frames(3);
Check("the same map current again (the world shown over it changes nothing — the map is still current): still open", OpenOf(mapAWindows), "7/7 open");
Check("and nothing was closed", $"{stack.Removals.Count} closed", "0 closed");

Console.WriteLine("Смена карты: the switch to another map");
Find.CurrentMap = mapB;
Frames(1);
Check("one frame after the switch: no window of the map left is open", OpenOf(mapAWindows), "0/7 open");
Check("the windows closed are those of the map left, all of them", $"{stack.Removals.Count} closed: {Names(stack.Removals.Select(removal => removal.Window))}",
    $"7 closed: {Names(mapAWindows)}");
Check("each closed without the close sound", Sounds(), "0/7 with the close sound");
Check("the window of another (not a MapWindow) stays", OpenOf(foreign), "1/1 open");
var onB = Open(new Dialog_SlaughterManager(compB));
Frames(3);
Check("a window opened on the new map stays", OpenOf(onB), "1/1 open");
Check("and belongs to that map", mapProperty.GetValue(onB), mapB);

Console.WriteLine("Смена карты: the current map removed");
Reset(mapA);
mapAWindows = OpenMapA();
foreign = Open(new ForeignWindow());
// As the game does it (Game.DeinitAndRemoveMap): another map is made current, then the components of the removed one are told.
Find.CurrentMap = mapB;
compA.MapRemoved();
Frames(1);
Check("another map made current: no window of the removed map is open", OpenOf(mapAWindows), "0/7 open");
Check("closed without the close sound", Sounds(), "0/7 with the close sound");
Check("the other's window stays", OpenOf(foreign), "1/1 open");
Reset(mapA);
mapAWindows = OpenMapA();
foreign = Open(new ForeignWindow());
// The last map: nothing is made current.
Find.CurrentMap = null;
compA.MapRemoved();
Frames(1);
Check("no map left current: no window of the removed map is open", OpenOf(mapAWindows), "0/7 open");
Check("the other's window stays", OpenOf(foreign), "1/1 open");

Console.WriteLine("Смена карты: closed by a map change is not the player's closing");
var withProblems = new SlaughterSettings();
var lists = withProblems.GetKindSettings(cow).prioritySettings;
lists.Add(RuleBucket.AdultMale, new BondPriorityRule());
lists.Add(RuleBucket.AdultMale, new BondPriorityRule());
Check("the kind's lists have problems to report on closing", lists.GetProblemsCountsMessage(cow), "ASM.AdultMales (2)");
Reset(mapA);
var reported = Open(new Dialog_KindSlaughterSettings(withProblems, cow));
reported.Close();
Check("the player closes the window: the report", Messages.Shown.Count, 1);
Check("and the message box", stack.Windows.OfType<Dialog_MessageBox>().Count(), 1);
Check("the window is out of the stack", stack.Windows.Contains(reported), false);
Check("with the close sound", Sounds(), "1/1 with the close sound");
Reset(mapA);
reported = Open(new Dialog_KindSlaughterSettings(withProblems, cow));
Find.CurrentMap = mapB;
Frames(1);
Check("the map changes: the window is closed", stack.Windows.Contains(reported), false);
Check("but no report", Messages.Shown.Count, 0);
Check("and no message box", stack.Windows.OfType<Dialog_MessageBox>().Count(), 0);
Check("without the close sound", Sounds(), "0/1 with the close sound");

Console.WriteLine("Смена карты: the asking before a change of the global settings goes with the window that opened it");
// The asking is not a MapWindow: the kind window closes it with itself (its PreClose), whichever way the window
// closes — on a map change too, and then nothing is applied.
ASMMod.Settings = new ASMSettings();
Reset(mapA);
var asked = Open(new Dialog_KindSlaughterSettings(compA.settings, cow));
var globals = compA.settings.GlobalSettings;
var other = globals.preferenceSettings.Get(RuleBucket.AdultMale) == SlaughterPreference.YoungestFirst ? SlaughterPreference.OldestFirst : SlaughterPreference.YoungestFirst;
GlobalSettingsChangeHelper.Change(globals, compA.settings.AllKindSettings, RuleBucket.AdultMale, other);
var askings = stack.Windows.OfType<Dialog_ConfirmGlobalChange>().ToArray();
Check("a change on the «General» tab: one asking over the kind window", $"{askings.Length} asking, {(askings.Length == 1 && stack.Windows[^1] == askings[0] ? "on top" : "not on top")}", "1 asking, on top");
Check("nothing applied before the confirming", globals.preferenceSettings.Get(RuleBucket.AdultMale) != other, true);
Frames(3);
Check("three frames on: the asking is still up — it is not a window of the map", OpenOf(askings), "1/1 open");
Find.CurrentMap = mapB;
Frames(1);
Check("the map changes: the kind window is closed", stack.Windows.Contains(asked), false);
Check("and the asking with it, though it is not a MapWindow — closed by its window", OpenOf(askings), "0/1 open");
Check("nothing applied", globals.preferenceSettings.Get(RuleBucket.AdultMale) != other, true);
Check("without the close sound — neither of the two", Sounds(), "0/2 with the close sound");
Check("and the setting of the asking stays on — nothing was confirmed", ASMMod.Settings.confirmGlobalChange, true);

Console.WriteLine("Оповещение о конфликтах: the click opens the next kind with problems, and the window it closes reports nothing");
// The alert of the conflicts in the priority lists (Alert_PriorityRuleProblems; «Оповещение о конфликтах» and «Настройка
// оповещения о конфликтах» Specs/kind-settings.md; «Оповещение о проблемах на всех картах» Specs/validation-rules.md): the
// click opens the settings of a kind with problems — the first line of the current map's, or, with a kind's window open,
// the line after that kind's, all the maps of the game in their order being a ring — and goes to that kind's map as the
// game does for a jump of the player's. The game draws the alert and takes the click itself; what the click does is the
// alert's own static step, the whole of OnClick — called here. The kind window the click closes is not the player's
// closing: no report, no message box («Проверка при закрытии»).
var pig = GenDefDatabase.Register(new ThingDef
{
    defName = "Pig",
    label = "pig",
    race = new RaceProperties
    {
        hasGenders = true,
        lifeStageAges = [new LifeStageAge(), new LifeStageAge(), new LifeStageAge { def = new LifeStageDef { reproductive = true } }]
    }
});

var chicken = GenDefDatabase.Register(new ThingDef
{
    defName = "Chicken",
    label = "chicken",
    race = new RaceProperties
    {
        hasGenders = true,
        lifeStageAges = [new LifeStageAge(), new LifeStageAge(), new LifeStageAge { def = new LifeStageDef { reproductive = true } }]
    }
});
// Three maps of one game in the game's order, each with the mod's component as a table adds it.
var gameMaps = new List<Map>();
var gameComps = new List<ASM_MapComp>();

for (var i = 1; i <= 3; i++)
{
    var map = new Map { uniqueID = i };
    var comp = new ASM_MapComp(map);
    map.components.Add(comp);
    gameMaps.Add(map);
    gameComps.Add(comp);
}

var settingsOf = gameComps.Select(comp => comp.settings).ToArray();
Current.Game = new Game { maps = gameMaps };

// The kinds in the order of each map's settings — cow, chicken, pig; where the map has problems, one rule twice: two.
void ProblemsOn(int map, params ThingDef[] kinds)
{
    foreach (var kind in new[] { cow, chicken, pig })
    {
        settingsOf[map].GetKindSettings(kind);
    }

    foreach (var kind in kinds)
    {
        var lists = settingsOf[map].GetKindSettings(kind).prioritySettings;
        lists.Add(RuleBucket.AdultMale, new BondPriorityRule());
        lists.Add(RuleBucket.AdultMale, new BondPriorityRule());
    }
}

// Problems: on the first map — cow and pig, on the second — cow, on the third — chicken and pig.
ProblemsOn(0, cow, pig);
ProblemsOn(1, cow);
ProblemsOn(2, chicken, pig);

// The click's step, and what it left.
void Click() => Alert_PriorityRuleProblems.OpenNextProblemKind([]);
string GetWhere() => $"map {Find.CurrentMap?.uniqueID}";
string GetKindsOpen() => string.Join(", ", stack.Windows.OfType<Dialog_KindSlaughterSettings>().Select(window => $"{window.GetAnimalDef().defName} on map {((Map)mapProperty.GetValue(window)!).uniqueID}"));
string GetReports() => $"{Messages.Shown.Count} messages, {GetMessageBoxes()} message boxes";
var plays = 0;
string GetStep() => $"{GetKindsOpen()} ({GetWhere()}; {SoundDefOf.MapSelected.PlaysOnCamera - plays} plays of the switch sound; {GetReports()})";
int GetMessageBoxes() => stack.Windows.OfType<Dialog_MessageBox>().Count();

const string Ring = "Cow on map 1, Pig on map 1, Cow on map 2, Chicken on map 3, Pig on map 3";
var alert = new Alert_PriorityRuleProblems();
WorldRendererUtility.WorldSelected = false;

// The lines the click goes round: the helper's list of all the maps in the game's order.
var ring = new List<MapKindProblems>();
MapKindProblemsHelper.GetProblems(gameMaps, null, ring);
Check("the lines the click goes round: every kind with problems, map by map in the game's order", string.Join(", ", ring.Select(line => $"{line.Kind.defName} on map {line.Map.uniqueID}")), Ring);
Check("the choice of the empty list: nothing to go to", MapKindProblemsHelper.GetNextProblem([], gameMaps[0], null, null).Kind, null);

Reset(gameMaps[0]);
var maps = string.Join(", ", gameMaps.Select(map => Find.CurrentMap = map).Select(_ => alert.GetReport().Equals(AlertReport.Active)));
Check("the setting on, on every map of the game: the alert is active", maps, "True, True, True");
Reset(gameMaps[0]);
alert.GetReport();
var explanation = (string)alert.GetExplanation();
var blocks = gameMaps.Select(map => explanation.IndexOf($"Map-{map.uniqueID}:", StringComparison.Ordinal)).ToArray();
Check("the description names the kinds with problems and the maps, the current map's block first, then the other maps in the game's order",
    $"{explanation.Contains("Cow")}, {explanation.Contains("Pig")}, {explanation.Contains("Chicken")}; the blocks' places: {blocks[0] >= 0}, {blocks[0] < blocks[1] && blocks[1] < blocks[2]}",
    "True, True, True; the blocks' places: True, True");
Reset(gameMaps[1]);
alert.GetReport();
explanation = (string)alert.GetExplanation();
Check("on another map its block is the first", explanation.IndexOf("Map-2:", StringComparison.Ordinal) < explanation.IndexOf("Map-1:", StringComparison.Ordinal), true);

Reset(gameMaps[0]);
plays = SoundDefOf.MapSelected.PlaysOnCamera;
Click();
Check("no kind's window open: the click opens the first kind with problems of the current map — no switch, nothing closed, no report", GetStep(),
    "Cow on map 1 (map 1; 0 plays of the switch sound; 0 messages, 0 message boxes)");
Click();
Check("a second click with the window open: the next kind with problems of the map", GetStep(), "Pig on map 1 (map 1; 0 plays of the switch sound; 0 messages, 0 message boxes)");
Check("the window of the first kind is out — one kind's window in the stack", $"{stack.Windows.Count} in the stack: {Names(stack.Windows)}", "1 in the stack: Dialog_KindSlaughterSettings");
Check("closed by the click, not by the player — it had problems, but no message", Messages.Shown.Count, 0);
Check("and no message box", GetMessageBoxes(), 0);
Check("with the close sound — as the game closes the window of the type being added", Sounds(), "1/1 with the close sound");
Click();
Check("behind the last kind of the map: the first kind with problems of the next map, and the game goes there — the switch sounds", GetStep(),
    "Cow on map 2 (map 2; 1 plays of the switch sound; 0 messages, 0 message boxes)");
Check("and the window opened there belongs to that map", mapProperty.GetValue(stack.Windows[^1]), gameMaps[1]);
Click();
Check("…and on to the third map", GetStep(), "Chicken on map 3 (map 3; 2 plays of the switch sound; 0 messages, 0 message boxes)");
Click();
Check("then its second kind — no switch", GetStep(), "Pig on map 3 (map 3; 2 plays of the switch sound; 0 messages, 0 message boxes)");
Click();
Check("behind the last line comes the first — the ring is closed, back on the first map", GetStep(), "Cow on map 1 (map 1; 3 plays of the switch sound; 0 messages, 0 message boxes)");
Click();
Click();
Click();
Click();
Check("clicking on goes round the same five lines again: every kind with problems on every map is reached, from the first map too — "
    + "by the description's order the click would come back to the first kind of the first map behind the last kind of the "
    + "second map, the map between the first and the last with problems, and would never reach the third", GetStep(),
    "Pig on map 3 (map 3; 5 plays of the switch sound; 0 messages, 0 message boxes)");
Check("the whole round: no report, no message box", GetReports(), "0 messages, 0 message boxes");

Reset(gameMaps[1]);
plays = SoundDefOf.MapSelected.PlaysOnCamera;
Click();
Check("no kind's window open on a map that is not the first: the first kind with problems of that map — no switch to another", GetStep(),
    "Cow on map 2 (map 2; 0 plays of the switch sound; 0 messages, 0 message boxes)");

Reset(gameMaps[2]);
plays = SoundDefOf.MapSelected.PlaysOnCamera;
Open(new Dialog_KindSlaughterSettings(settingsOf[2], pig));
Click();
Check("the window of the last line is open, opened whichever way: the click goes round to the first", GetStep(),
    "Cow on map 1 (map 1; 1 plays of the switch sound; 0 messages, 0 message boxes)");

Reset(gameMaps[0]);
plays = SoundDefOf.MapSelected.PlaysOnCamera;
Open(new Dialog_KindSlaughterSettings(settingsOf[0], chicken));
Click();
Check("the window of a kind without problems is open — opened whichever way: the first kind with problems, the current map's", GetStep(),
    "Cow on map 1 (map 1; 0 plays of the switch sound; 0 messages, 0 message boxes)");
Check("that window went with it", $"{stack.Windows.Count} in the stack: {Names(stack.Windows)}", "1 in the stack: Dialog_KindSlaughterSettings");

Reset(gameMaps[0]);
Open(new Dialog_KindSlaughterSettings(settingsOf[0], cow));
var presetsOnCow = Open(new Dialog_KindSettingsPresetBrowser(cow, settingsOf[0].GetKindSettings(cow)));
Click();
Check("the preset window opened from the kind window goes with it when the click closes the window", OpenOf(presetsOnCow), "0/1 open");
Check("and the click's window opened all the same", GetKindsOpen(), "Pig on map 1");

// A map of the player without problems, current: the click goes to the first line of all — the first map's (as it always went).
var calmMap = new Map { uniqueID = 4 };
Reset(calmMap);
plays = SoundDefOf.MapSelected.PlaysOnCamera;
Click();
Check("no kind's window open on a map without problems: the first line of all, and the game goes to its map", GetStep(),
    "Cow on map 1 (map 1; 1 plays of the switch sound; 0 messages, 0 message boxes)");

Reset(gameMaps[0]);
Click();
Click();
Check("two clicks: the second kind of the map", GetKindsOpen(), "Pig on map 1");
stack.Windows.OfType<Dialog_KindSlaughterSettings>().Single().Close();
Check("the player closes that window: its report is shown — the setting of the alert does not touch it", Messages.Shown.Count, 1);
Check("and the message box", GetMessageBoxes(), 1);
Click();
Check("the next click after the player's closing starts from the first kind: the position is the open window, not kept", GetKindsOpen(), "Cow on map 1");

Reset(gameMaps[0]);
Open(new Dialog_KindSlaughterSettings(settingsOf[0], pig));
plays = SoundDefOf.MapSelected.PlaysOnCamera;
WorldRendererUtility.WorldSelected = true;
Check("the world shown over the current map: the alert is inactive", alert.GetReport().Equals(AlertReport.Inactive), true);
Click();
Check("and the click does nothing — the open window stays, nothing is opened, no switch", GetStep(), "Pig on map 1 (map 1; 0 plays of the switch sound; 0 messages, 0 message boxes)");
WorldRendererUtility.WorldSelected = false;
Find.CurrentMap = null;
Check("no current map — no maps are left in the game: the alert is inactive", alert.GetReport().Equals(AlertReport.Inactive), true);
Click();
Check("and the click does nothing", GetKindsOpen(), "Pig on map 1");

Reset(gameMaps[0]);
ASMMod.Settings.showRuleProblemsAlert = false;
Check("the setting off: the alert is inactive, problems or not", alert.GetReport().Equals(AlertReport.Inactive), true);
Open(new Dialog_KindSlaughterSettings(settingsOf[0], cow)).Close();
Check("with the setting off the player's closing still shows the report", Messages.Shown.Count, 1);
Check("and the message box", GetMessageBoxes(), 1);
ASMMod.Settings.showRuleProblemsAlert = true;
Check("the setting back on: the alert is active again", alert.GetReport().Equals(AlertReport.Active), true);

Check("on by default, the setting is not written to the file", Scribe_Values.Save(new ASMSettings().ExposeData).ContainsKey("showRuleProblemsAlert"), false);
var fromOldFile = new ASMSettings();
Scribe_Values.Load(new Dictionary<string, object?> { ["enableLogging"] = true, ["hideVanillaSlaughterButton"] = true, ["showImpossibleItems"] = false }, fromOldFile.ExposeData);
Check("a file from before the setting is read without an error: the alert is on", fromOldFile.showRuleProblemsAlert, true);
Check("…and the settings of that file are read as they were", $"{fromOldFile.enableLogging}, {fromOldFile.hideVanillaSlaughterButton}, {fromOldFile.showImpossibleItems}", "True, True, False");
fromOldFile.showRuleProblemsAlert = false;
var saved = Scribe_Values.Save(fromOldFile.ExposeData);
Check("turned off, the setting is written under its name", saved.TryGetValue("showRuleProblemsAlert", out var written) && written is false, true);
var reread = new ASMSettings();
Scribe_Values.Load(saved, reread.ExposeData);
Check("and read back after a restart of the game", reread.showRuleProblemsAlert, false);

// The file as the game reads it — through the loader of the save tree: the fields of the time before the setting under the
// root, no node of the setting.
var oldFile = ScribeTree.Save(new SettingsFileBeforeTheSetting().ExposeData);
var fromXml = new ASMSettings();
ScribeTree.Load(oldFile, fromXml.ExposeData);
Check("the settings file without the setting's field, read by the loader: no error, the alert is on — the default", fromXml.showRuleProblemsAlert, true);
Check("…and the fields of that file are read as they were", $"{fromXml.enableLogging}, {fromXml.hideVanillaSlaughterButton}, {fromXml.showImpossibleItems}", "True, True, False");
ScribeTree.Load(ScribeTree.Save(fromOldFile.ExposeData), fromXml.ExposeData);
Check("the file with the setting turned off, read by the loader: off", fromXml.showRuleProblemsAlert, false);

Console.WriteLine("Окно настроек вида: the preset windows opened from it go with it");
// The three preset windows of the kind window — the kind's, a priorities list's, a special rules list's — go with the
// window that opened them, whichever way it closes, and without the close sound: the player closed the settings, not
// the presets. The window of all the settings' presets is opened from the slaughter manager: it stays.
var kindOfCow = compA.settings.GetKindSettings(cow);

// Built after the reset, as the kind window is: a MapWindow takes the map that is current when it is built.
for (var which = 0; which < 3; which++)
{
    Reset(mapA);
    var kind = Open(new Dialog_KindSlaughterSettings(compA.settings, cow));
    Window preset = which switch
    {
        0 => new Dialog_KindSettingsPresetBrowser(cow, kindOfCow),
        1 => new Dialog_KindPrioritiesListPresetBrowser(cow, RuleBucket.AdultMale, kindOfCow.prioritySettings),
        _ => new Dialog_SpecialSettingsListPresetBrowser(cow, "ASM.CondPresetTitle", SpecialListKind.Protect, _ => { }, _ => true),
    };
    Open(preset);
    var name = preset.GetType().Name;
    Frames(3);
    Check($"{name}: opened over the kind window, three frames on — both are still open", OpenOf(kind, preset), "2/2 open");
    kind.Close();
    Check($"{name}: the player closes the kind window — the preset window goes with it", OpenOf(preset), "0/1 open");
    Check($"{name}: it left the stack as closed", stack.Removals.Count(removal => removal.Window == preset), 1);
    Check($"{name}: without the close sound — only the kind window's own closing is heard", Sounds(), "1/2 with the close sound");
}

Reset(mapA);
var allSettings = Open(new Dialog_SettingsPresetBrowser(compA));
var kindWindow = Open(new Dialog_KindSlaughterSettings(compA.settings, cow));
kindWindow.Close();
Check("the window of all the settings' presets (opened from the slaughter manager, not from the kind window) stays", OpenOf(allSettings), "1/1 open");
Check("and only the kind window was closed", $"{stack.Removals.Count} closed: {Names(stack.Removals.Select(removal => removal.Window))}", "1 closed: Dialog_KindSlaughterSettings");

// As the game does it when the settings of another kind open: it closes the window of the type being added.
Reset(mapA);
kindWindow = Open(new Dialog_KindSlaughterSettings(compA.settings, cow));
var presetsOfCow = Open(new Dialog_KindSettingsPresetBrowser(cow, kindOfCow));
kindWindow.Close();
var otherKind = Open(new Dialog_KindSlaughterSettings(compA.settings, chicken));
Check("the settings of another kind open: the first kind window is out", OpenOf(kindWindow), "0/1 open");
Check("and its preset window went with it", OpenOf(presetsOfCow), "0/1 open");
Check("without the close sound — only the kind window's own closing is heard", Sounds(), "1/2 with the close sound");
Check("the new kind window is open, with no preset window over it", $"{stack.Windows.Count} in the stack: {Names(stack.Windows)}", "1 in the stack: Dialog_KindSlaughterSettings");

Reset(mapA);
kindWindow = Open(new Dialog_KindSlaughterSettings(compA.settings, cow));
presetsOfCow = Open(new Dialog_KindSettingsPresetBrowser(cow, kindOfCow));
Find.CurrentMap = mapB;
Frames(1);
Check("the map changes: the kind window and its preset window are both out", OpenOf(kindWindow, presetsOfCow), "0/2 open");
Check("without the close sound — neither of the two", Sounds(), "0/2 with the close sound");

Reset(mapA);
kindWindow = Open(new Dialog_KindSlaughterSettings(compA.settings, cow));
presetsOfCow = Open(new Dialog_KindSettingsPresetBrowser(cow, kindOfCow));
presetsOfCow.Close();
Check("the reverse is not the rule: the player closes the preset window — the kind window stays", OpenOf(kindWindow), "1/1 open");
Check("with the close sound of the preset window's own", Sounds(), "1/1 with the close sound");

Reset(mapA);
kindWindow = Open(new Dialog_KindSlaughterSettings(withProblems, cow));
presetsOfCow = Open(new Dialog_KindSettingsPresetBrowser(cow, withProblems.GetKindSettings(cow)));
kindWindow.Close();
Check("with problems to report: the report is shown as the window closes", Messages.Shown.Count, 1);
Check("and the message box is up", stack.Windows.OfType<Dialog_MessageBox>().Count(), 1);
Check("and the preset window went with the kind window all the same", OpenOf(presetsOfCow), "0/1 open");


Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

// A window that is not the mod's: the stack's own business.
sealed class ForeignWindow : Window;

// The file of the mod's settings as the version before the setting of the alert wrote it: the fields of that time.
sealed class SettingsFileBeforeTheSetting : IExposable
{
    public void ExposeData()
    {
        var enableLogging = true;
        var hideVanillaSlaughterButton = true;
        var confirmGlobalChange = true;
        var showImpossibleItems = false;
        Scribe_Values.Look(ref enableLogging, "enableLogging", false);
        Scribe_Values.Look(ref hideVanillaSlaughterButton, "hideVanillaSlaughterButton", false);
        Scribe_Values.Look(ref confirmGlobalChange, "confirmGlobalChange", true);
        Scribe_Values.Look(ref showImpossibleItems, "showImpossibleItems", true);
    }
}
