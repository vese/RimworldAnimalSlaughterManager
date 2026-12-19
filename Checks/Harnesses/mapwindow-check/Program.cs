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
// the window closes it, nothing applied.
// Not here: the drawing, and that a closed window leaves the screen in the game.
// The game's assembly is a stand-in (asm-stub).
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Runtime.CompilerServices;
using ASM;
using RimWorld;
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
// one more row. It goes with the kind window that opened it — the last section.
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

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

// A window that is not the mod's: the stack's own business.
sealed class ForeignWindow : Window;
