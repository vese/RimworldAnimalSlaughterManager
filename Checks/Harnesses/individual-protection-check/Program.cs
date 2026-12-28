// The individual protection — the animal's, kept by the game — on the real mod assembly outside the game. Rules of
// Specs/individual-protection.md. «Сейв»: the protection is saved with the game's components and read back; a save
// without the component reads, the game makes it itself; the map's component writes no protectedPawnIDs anymore.
// «Мод активен»: a protected colony animal on the map makes the mod's list stand in for the game's; one on another map,
// or off the maps, does not. «Старые записи»: a save of main with protectedPawnIDs in the components of two maps — at the
// load of each map its records go to the game's store, one line of the log names the map and the count, the map's set
// is empty and is not written; a protection lifted on another map does not return at the next load. «Другая карта»:
// the protection stays with the animal that left for another map, for a caravan, for a new map in place of the old one;
// lifted on one map — lifted everywhere. «Не забивать», «Вне лимитов»: the protected animal is in neither list and
// holds no place in a limit. «Переключение»: the click protects and lifts and tells the list of the map stale; the gizmo
// (isActive, its label) and the column's checkbox (GetValue, SetValue) show that one state. «Мод активен»: the mod's
// list stands in for the game's on a map with a protected animal — on that map alone. «Только животные»: the gizmo and
// the checkbox are offered to the player's animal on a map alone. The gizmo patch's postfix and the column's worker are
// asked as the game asks them, without Harmony; their drawing and their click, the place of the column on the tab, the
// arrival of a caravan and of a gravship — in the game alone (Checks/lua/protection-travel.lua).
// The game's assembly is a stand-in (asm-stub): Game makes its components as the game's does (Game.cs there), the game's
// scribing of them is played by the table as Game.ExposeData goes, and the gizmo, the commands, the column's worker and
// the table of pawns are its own stand-ins (Gizmo.cs, Command*.cs, PawnColumnWorker*.cs). The protection of the game and its helper are taken
// by their names: the build before ASM-0067 has neither, and its run shows the engine as it was — the map's own store
// answers where there is one — red where the behaviour differs.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
#pragma warning disable CS0612, CS0618
using System.Collections.Generic;
using System.Reflection;
using System.Xml;
using ASM;
using RimWorld;
using Verse;

var mod = typeof(ASM_MapComp).Assembly;
var helper = mod.GetType("ASM.IndividualProtectionHelper");
var gameCompType = mod.GetType("ASM.ASM_GameComp");
var storeField = gameCompType?.GetField("individualProtection");
var savedProtectionField = typeof(ASM_MapComp).GetField("savedProtection", BindingFlags.NonPublic | BindingFlags.Instance);
var helperIsProtected = helper?.GetMethod("IsProtected", BindingFlags.Public | BindingFlags.Static);
var helperToggle = helper?.GetMethod("Toggle", BindingFlags.Public | BindingFlags.Static);
// The store of a map before ASM-0067: SlaughterSettings.individualProtection.
var mapStoreField = typeof(SlaughterSettings).GetField("individualProtection");
var countIndividually = typeof(SlaughterListBuilder).GetMethod(nameof(SlaughterListBuilder.CountIndividuallyProtected), BindingFlags.Public | BindingFlags.Static)!;
var canAutoSlaughterNow = typeof(SlaughterListBuilder).GetMethod("CanAutoSlaughterNow", BindingFlags.NonPublic | BindingFlags.Static)!;

var failures = 0;
var checks = 0;

void Check(string name, object? actual, object? expected)
{
    checks++;
    var same = Equals(actual, expected);

    if (!same)
    {
        failures++;
    }

    string Show(object? value) => (value?.ToString() ?? "null").Replace("\r", "").Replace("\n", "\\n");
    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {Show(actual)}{(same ? "" : $", expected [{Show(expected)}]")}");
}

ThingDef Kind(string name) => new()
{
    defName = name,
    label = name.ToLowerInvariant(),
    race = new RaceProperties { hasGenders = true, lifeStageAges = [new(), new(), new LifeStageAge { def = new LifeStageDef { reproductive = true } }] }
};

var cow = Kind("Cow");
PawnRelationDefOf.Bond = new PawnRelationDef { defName = "Bond", label = "bond" };
var nextId = 1;
var nextMapId = 7;

// A colony cow: an adult female.
Pawn GetCowAs(string name, int id)
{
    var pawn = new Pawn { def = cow, LabelShort = name, gender = Gender.Female, thingIDNumber = id };
    pawn.ageTracker.AgeBiologicalTicks = (long)(5f * GenDate.TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = true;

    return pawn;
}

Pawn Cow(string name) => GetCowAs(name, nextId++);

// Vanilla's config of a kind: the females' limit (-1 — none).
AutoSlaughterConfig Config(ThingDef animal, int females = -1) => new() { animal = animal, maxFemales = females };

// Where each pawn of the table stands: the map whose spawned colony animals hold it; absent — it is off the maps.
var where = new Dictionary<Pawn, Map>();

// The game's protection: the store of the mod's component of the game (null before ASM-0067).
object? Store(Game game) => gameCompType == null ? null : storeField!.GetValue(game.GetComponent(gameCompType)!);

HashSet<int> GetIds(object? store) => store == null ? [] : (HashSet<int>)store.GetType().GetField("protectedPawnIDs")!.GetValue(store)!;

// The store has no counter of its own: the records themselves are counted.
bool HasAnyProtected(object? store) => GetIds(store).Count > 0;

string IdsOf(object? store) => string.Join(" ", GetIds(store).OrderBy(id => id));

// The store of the map the pawn stands on — the only one before ASM-0067 (the column read the held map's, the gizmo the
// pawn's own; one map here).
object? MapStore(Pawn pawn)
{
    var comp = where.GetValueOrDefault(pawn)?.GetComponent<ASM_MapComp>();

    return comp == null || mapStoreField == null ? null : mapStoreField.GetValue(comp.settings);
}

bool IsProtected(Pawn pawn)
{
    if (helperIsProtected != null)
    {
        return (bool)helperIsProtected.Invoke(null, [pawn])!;
    }

    var old = MapStore(pawn);

    return old != null && (bool)old.GetType().GetMethod("IsProtected")!.Invoke(old, [pawn])!;
}

// The player's click — the gizmo or the column's checkbox: the protection is switched.
void Toggle(Pawn pawn)
{
    if (helperToggle != null)
    {
        helperToggle.Invoke(null, [pawn]);
    }
    else
    {
        MapStore(pawn)?.GetType().GetMethod("Toggle")!.Invoke(MapStore(pawn), [pawn]);
    }
}

int CountIndividually(List<Pawn> pawns, ThingDef def)
{
    object?[] args = countIndividually.GetParameters().Length == 3
        ? [pawns, where[pawns[0]]!.GetComponent<ASM_MapComp>()!.settings, def]
        : [pawns, def];

    return (int)countIndividually.Invoke(null, args)!;
}

// A map is read from the save as the game reads one: the manager's configs are the save's, the component is made, the
// map's animals stand on it, then the component's nodes are read into it (LoadingVars, PostLoadInit) and FinalizeInit
// comes to it.
(Map Map, AutoSlaughterManager Manager, ASM_MapComp Comp) ReadMap(Game game, AutoSlaughterConfig[] configs, IEnumerable<Pawn> herd, XmlElement? save = null)
{
    var map = new Map { uniqueID = nextMapId++ };
    var manager = new AutoSlaughterManager { map = map, configs = [.. configs] };
    map.autoSlaughterManager = manager;
    map.mapPawns.SpawnedColonyAnimals.AddRange(herd);
    var comp = new ASM_MapComp(map);
    map.components.Add(comp);

    foreach (var pawn in map.mapPawns.SpawnedColonyAnimals)
    {
        where[pawn] = map;
    }

    game.Maps.Add(map);

    if (save != null)
    {
        ScribeTree.Load(save, comp.ExposeData);
        ScribeTree.PostLoadInit(comp.ExposeData);
    }

    MapComponentUtility.FinalizeInit(map);
    return (map, manager, comp);
}

// The animal leaves its map for another one — or comes back from a caravan, off the maps: off where it was, onto the
// new map.
void Move(Pawn pawn, Map to)
{
    if (where.TryGetValue(pawn, out var from))
    {
        from.mapPawns.SpawnedColonyAnimals.Remove(pawn);
    }

    to.mapPawns.SpawnedColonyAnimals.Add(pawn);
    where[pawn] = to;
}

// The animal joins a caravan: off every map.
void Leave(Pawn pawn)
{
    where[pawn].mapPawns.SpawnedColonyAnimals.Remove(pawn);
    where.Remove(pawn);
}

// The engine's list for a map.
List<Pawn> GetSlaughterList(AutoSlaughterManager manager, SlaughterSettings settings, Map map) =>
    SlaughterListBuilder.Build(map.mapPawns.SpawnedColonyAnimals, settings, manager, new SlaughterSelectionLog(false));

// The game's scribing of its components (Game.ExposeData): one deep list under "components", the game for the
// constructor of each; a load fills in what the save did not bring.
void ExposeComponents(Game game)
{
    var components = game.components;
    Scribe_Collections.Look(ref components, "components", LookMode.Deep, game);

    if (Scribe.mode == LoadSaveMode.LoadingVars)
    {
        game.components = components ?? [];
        game.FillComponents();
    }
}

XmlElement SaveGame(Game game) => ScribeTree.Save(() => ExposeComponents(game));

void LoadGame(XmlElement save, Game game) => ScribeTree.Load(save, () => ExposeComponents(game));

// The game's components of a save, by class name.
string ComponentsOf(XmlElement save)
{
    var components = save["components"];
    return string.Join(" ", (components == null ? [] : components.ChildNodes.Cast<XmlNode>()).Select(node => node.Attributes?["Class"]?.Value ?? "(no class)"));
}

// A map's node as the game saves it now.
XmlElement SaveMap(ASM_MapComp comp) => ScribeTree.Save(comp.ExposeData);

// A map component's node of a save of main: the individually protected pawns under protectedPawnIDs, inline.
XmlElement OfMain(params int[] ids)
{
    var document = new XmlDocument();
    var root = document.CreateElement("save");
    document.AppendChild(root);
    var node = document.CreateElement("protectedPawnIDs");
    root.AppendChild(node);

    foreach (var id in ids)
    {
        var li = document.CreateElement("li");
        li.InnerText = id.ToString();
        node.AppendChild(li);
    }

    return root;
}

string GetNewLines(int logged) => string.Join(" | ", Log.Messages.Skip(logged));

string GetCarryOverLine(Map map, int count) => LogHelper.GetLine(map, count == 1
    ? "1 individually protected animal of this map's save records is carried over to the game's protection — it stays with the animal on any map now."
    : $"{count} individually protected animals of this map's save records are carried over to the game's protection — it stays with the animals on any map now.");

// What the engine culled on a map: how many, and whether the protected one is among them.
string Culled(AutoSlaughterManager manager, SlaughterSettings settings, Map map, Pawn protectedPawn)
{
    var list = GetSlaughterList(manager, settings, map);

    return $"{list.Count} culled, the protected among them: {list.Contains(protectedPawn)}";
}

const int KeepNone = 0;
const int KeepTwo = 2;

Console.WriteLine("Rule: Другая карта — the protection stays with the animal that leaves its map");
var game = new Game();
Current.Game = game;
var f1 = Cow("F1");
var f2 = Cow("F2");
var f3 = Cow("F3");
var g1 = Cow("G1");
var g2 = Cow("G2");
var (mapA, mgrA, compA) = ReadMap(game, [], [f1, f2, f3]);
var (mapB, mgrB, compB) = ReadMap(game, [], [g1, g2]);
var settingsA = compA.settings;
var settingsB = compB.settings;
var store = Store(game);

Check("other map | the game keeps a protection of its own", store != null, true);
Check("other map | a fresh game protects nobody", HasAnyProtected(store), false);
Check("mod active | nothing protected: the game's list stands", SlaughterListBuilder.ReplacesGameList(settingsA, mgrA), false);

Console.WriteLine("Rule: Переключение — the click protects and lifts, and tells the list of the map stale");
compA.dirty = false;
Toggle(f1);
Check("toggle | the click protects the animal", IsProtected(f1), true);
Check("toggle | and nobody else", $"{IsProtected(f2)} {IsProtected(f3)}", "False False");
Check("toggle | the list of the map is told stale", compA.dirty, true);
Check("mod active | a protected animal on the map: the mod's list stands in", SlaughterListBuilder.ReplacesGameList(settingsA, mgrA), true);
Check("mod active | the other map, no protected animal there: the game's list stands", SlaughterListBuilder.ReplacesGameList(settingsB, mgrB), false);
Check("mod active | the protection is no setting of the map: AnyCustomization stays false", settingsA.AnyCustomization, false);
compA.dirty = false;
Toggle(f1);
Check("toggle | the second click lifts the protection", IsProtected(f1), false);
Check("toggle | and tells the list stale again", compA.dirty, true);

Toggle(f1);
Console.WriteLine("the protected animal travels to the other map");
Move(f1, mapB);
Check("other map | arrived on another map: still protected", IsProtected(f1), true);
Check("other map | the map it came to: the mod's list stands in", SlaughterListBuilder.ReplacesGameList(settingsB, mgrB), true);
Check("other map | the map it left: the game's list stands", SlaughterListBuilder.ReplacesGameList(settingsA, mgrA), false);
Check("other map | the manager's table counts it where it stands", $"{CountIndividually(mapB.mapPawns.SpawnedColonyAnimals, cow)} {CountIndividually(mapA.mapPawns.SpawnedColonyAnimals, cow)}", "1 0");

Console.WriteLine("it joins a caravan — off every map");
Leave(f1);
Check("other map | in a caravan: the protection stays", IsProtected(f1), true);
Check("mod active | a protected animal off the maps replaces nobody's list", $"{SlaughterListBuilder.ReplacesGameList(settingsA, mgrA)} {SlaughterListBuilder.ReplacesGameList(settingsB, mgrB)}", "False False");

Console.WriteLine("it comes back to the first map");
Move(f1, mapA);
Check("other map | back on the first map: still protected", IsProtected(f1), true);
Check("mod active | and that map's list stands in again", SlaughterListBuilder.ReplacesGameList(settingsA, mgrA), true);

Console.WriteLine("the map is left behind whole — a gravship flight: a new map takes the old one's place, the animals keep their IDs");
game.Maps.Remove(mapA);
MapComponentUtility.MapRemoved(mapA);
var (mapNew, mgrNew, compNew) = ReadMap(game, [], [f1, f2, f3]);
Check("other map | on the new map in place of the old: the animal is protected", IsProtected(f1), true);
Check("mod active | and that map's list stands in", SlaughterListBuilder.ReplacesGameList(compNew.settings, mgrNew), true);

Console.WriteLine("the protection is lifted on another map");
Move(f1, mapB);
Toggle(f1);
Check("other map | lifted where it stands now: lifted", IsProtected(f1), false);
Move(f1, mapNew);
Check("other map | lifted on one map: lifted on every map — the animal is back, unprotected", IsProtected(f1), false);
Check("mod active | no protected animal left: the lists of both maps are the game's", $"{SlaughterListBuilder.ReplacesGameList(compNew.settings, mgrNew)} {SlaughterListBuilder.ReplacesGameList(settingsB, mgrB)}", "False False");
Check("other map | the store holds no stale record", IdsOf(store), "");

Console.WriteLine("Rule: Мод активен — the mod's list stands in for the game's on a map with a protected animal, on that map alone");
Toggle(f1);
Check("mod active | one protected animal on the map: the mod's list stands in for the game's", SlaughterListBuilder.ReplacesGameList(compNew.settings, mgrNew), true);
Check("mod active | the other map, nothing protected there: the game's list stands", SlaughterListBuilder.ReplacesGameList(settingsB, mgrB), false);
Leave(f1);
Check("mod active | the protected animal in a caravan — off the maps: both maps keep the game's list", $"{SlaughterListBuilder.ReplacesGameList(compNew.settings, mgrNew)} {SlaughterListBuilder.ReplacesGameList(settingsB, mgrB)}", "False False");
Move(f1, mapB);
Check("mod active | come to the other map: that map's list stands in", SlaughterListBuilder.ReplacesGameList(settingsB, mgrB), true);
Check("mod active | and the map it left keeps the game's", SlaughterListBuilder.ReplacesGameList(compNew.settings, mgrNew), false);
Toggle(f1);
Check("mod active | lifted: both maps keep the game's list", $"{SlaughterListBuilder.ReplacesGameList(compNew.settings, mgrNew)} {SlaughterListBuilder.ReplacesGameList(settingsB, mgrB)}", "False False");
Check("mod active | the protection is no setting of either map: AnyCustomization stays false", $"{compNew.settings.AnyCustomization} {settingsB.AnyCustomization}", "False False");

Console.WriteLine("Rule: Не забивать — and Rule: Вне лимитов — on the map the animal came to");
Move(f1, mapB);
Toggle(f1);
// The arguments of the gate: the build before the round of ASM-0067 took the settings first.
object?[] GetGateArgs(Pawn pawn) => canAutoSlaughterNow.GetParameters().Length == 3 ? [settingsB, pawn, new HashSet<Pawn>()] : [pawn, new HashSet<Pawn>()];
Check("not slaughtered | the protected animal passes no list — the gate of limits, of other mods' cull and of force-cull rules",
    $"{canAutoSlaughterNow.Invoke(null, GetGateArgs(f1))} {canAutoSlaughterNow.Invoke(null, GetGateArgs(g1))}", "False True");
mgrB.configs.Clear();
mgrB.configs.Add(Config(cow, females: KeepTwo));
Check("outside limits | keep two of three: the two others fill the limit, the protected one is over it — nobody is culled", Culled(mgrB, settingsB, mapB, f1), "0 culled, the protected among them: False");
Check("mod active | with a limit set: still the mod's list — a protected animal is on the map", SlaughterListBuilder.ReplacesGameList(settingsB, mgrB), true);
mgrB.configs[0].maxFemales = KeepNone;
Check("outside limits | keep none: the two others are culled, the protected one stays — over the limit by one", Culled(mgrB, settingsB, mapB, f1), "2 culled, the protected among them: False");

Console.WriteLine("Rule: Сейв — the protection is saved with the game");
var saved = SaveGame(game);
var protectedNode = saved["components"]?["li"]?["protectedPawnIDs"];
Check("save | the mod's component of the game is in the save", ComponentsOf(saved), "ASM.ASM_GameComp");
Check("save | under its node protectedPawnIDs, by thing ID", protectedNode == null ? "no node" : string.Join(" ", protectedNode.ChildNodes.Cast<XmlNode>().Select(node => node.InnerText)), f1.thingIDNumber.ToString());
Check("save | the map's component writes no protectedPawnIDs anymore", SaveMap(compB)["protectedPawnIDs"] == null, true);

var loaded = new Game();
Current.Game = loaded;
LoadGame(saved, loaded);
Check("save | read back into another game: the animal is protected", IsProtected(f1), true);
Check("save | the store is the loaded game's", IdsOf(Store(loaded)), f1.thingIDNumber.ToString());

var loadedEmpty = new Game();
Current.Game = loadedEmpty;
LoadGame(SaveGame(new Game()), loadedEmpty);
Check("save | an empty store is saved and read as empty", HasAnyProtected(Store(loadedEmpty)), false);
Check("save | and the mod's component of the game is still there", Store(loadedEmpty) != null, true);

// A save written before the component existed: no components node of the mod's.
var oldDocument = new XmlDocument();
var oldRoot = oldDocument.CreateElement("save");
oldDocument.AppendChild(oldRoot);
var loadedOld = new Game();
Current.Game = loadedOld;
LoadGame(oldRoot, loadedOld);
Check("save | a save without the component reads: the game made the component itself", Store(loadedOld) != null, true);
Check("save | with nothing in it", HasAnyProtected(Store(loadedOld)), false);

Console.WriteLine("Rule: Старые записи — a save of main with protectedPawnIDs in the components of two maps");
// The save before ASM-0067: F1 and F2 protected on the first map, G1 on the second.
var fresh = new Game();
Current.Game = fresh;
var oldF1 = GetCowAs("F1", f1.thingIDNumber);
var oldF2 = GetCowAs("F2", f2.thingIDNumber);
var oldG1 = GetCowAs("G1", g1.thingIDNumber);
var logged = Log.Messages.Count;
var (first, firstMgr, firstComp) = ReadMap(fresh, [], [oldF1, oldF2, Cow("F3")], OfMain(f1.thingIDNumber, f2.thingIDNumber));
var (second, secondMgr, secondComp) = ReadMap(fresh, [], [oldG1, Cow("G2")], OfMain(g1.thingIDNumber));
var freshStore = Store(fresh);

Check("old records | the first map's animals are protected", $"{IsProtected(oldF1)} {IsProtected(oldF2)}", "True True");
Check("old records | the second map's animal is protected", IsProtected(oldG1), true);
Check("old records | all three are in the game's store", IdsOf(freshStore), $"{f1.thingIDNumber} {f2.thingIDNumber} {g1.thingIDNumber}");
Check("old records | one line of the log per map, naming the map and the count", GetNewLines(logged), $"{GetCarryOverLine(first, 2)} | {GetCarryOverLine(second, 1)}");
Check("old records | the map's own set is empty after the hand-over",
    savedProtectionField?.GetValue(firstComp) is not { } held ? "no field of the map's" : $"{((HashSet<int>)held.GetType().GetField("protectedPawnIDs", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(held)!).Count} records", "0 records");
Check("old records | and the map's component writes no protectedPawnIDs", SaveMap(firstComp)["protectedPawnIDs"] == null, true);
Check("mod active | both maps' lists stand in", $"{SlaughterListBuilder.ReplacesGameList(firstComp.settings, firstMgr)} {SlaughterListBuilder.ReplacesGameList(secondComp.settings, secondMgr)}", "True True");

Console.WriteLine("the protection travels: the animal of the first map is lifted on the second; the game and the first map are saved and loaded again");
Move(oldF1, second);
Toggle(oldF1);
Check("old records | lifted on the second map: lifted", IsProtected(oldF1), false);
var resaved = SaveGame(fresh);
var resavedFirst = SaveMap(firstComp);
var again = new Game();
Current.Game = again;
LoadGame(resaved, again);
logged = Log.Messages.Count;
// The game reads its maps after its components: the first map's component is read again and FinalizeInit comes to it.
var (_, againMgr, againComp) = ReadMap(again, [], [GetCowAs("F2", f2.thingIDNumber), Cow("F3")], resavedFirst);
Check("old records | loaded again: the lifted protection does not return — the animal is unprotected", IsProtected(oldF1), false);
Check("old records | the other record is still a protection", IsProtected(oldF2), true);
Check("old records | nothing to hand over: no line of the log", GetNewLines(logged), "");
Check("mod active | the first map, loaded again: its list stands in for the other animal", SlaughterListBuilder.ReplacesGameList(againComp.settings, againMgr), true);

Console.WriteLine("Rule: Только животные — and Rule: Переключение — the same state in the gizmo and in the column");
// A new game and a map without animals: the gizmo and the column are asked as the game asks them — the gizmo patch's
// postfix with the pawn and the gizmos the game gathered (none here), the column's worker made by the game's hand and
// asked through its protected members. What the game draws and the click it takes are its own.
var tabGame = new Game();
Current.Game = tabGame;
var (tabMap, _, tabComp) = ReadMap(tabGame, [], []);
var strangerFaction = new Faction();

// The game computes RaceProperties.Animal: a human and a mechanoid (a tool user, not flesh) are no animals; here it is set.
ThingDef KindOf(bool animal) => new()
{
    defName = animal ? "Beast" : "ToolUser",
    label = animal ? "beast" : "tool user",
    race = new RaceProperties { Animal = animal, hasGenders = true }
};

// An animal or a pawn of a faction, standing on the map — or off every map (a caravan): Spawned, SpawnedOrAnyParentSpawned
// and Map are what the gizmo and the column ask of it, here as the game would give them.
Pawn Standing(ThingDef kind, string name, Faction faction, bool onMap = true)
{
    var pawn = new Pawn
    {
        def = kind,
        LabelShort = name,
        gender = Gender.Female,
        thingIDNumber = nextId++,
        Faction = faction,
        HomeFaction = faction,
        Spawned = onMap,
        SpawnedOrAnyParentSpawned = onMap,
        Map = onMap ? tabMap : null
    };

    if (onMap)
    {
        tabMap.mapPawns.SpawnedColonyAnimals.Add(pawn);
        where[pawn] = tabMap;
    }

    return pawn;
}

var beast = KindOf(animal: true);
var human = KindOf(animal: false);
var mechanoid = KindOf(animal: false);
var tabCow = Standing(beast, "T1", Faction.OfPlayer);
var colonist = Standing(human, "H1", Faction.OfPlayer);
var mech = Standing(mechanoid, "M1", Faction.OfPlayer);
var stranger = Standing(beast, "S1", strangerFaction);
var inCaravan = Standing(beast, "C1", Faction.OfPlayer, onMap: false);

// What the gizmo patch adds to the gizmos the game gathered.
List<Gizmo> GizmosOf(Pawn pawn)
{
    IEnumerable<Gizmo> result = [];
    Patch_PawnGizmos.Postfix(pawn, ref result);
    return [.. result];
}

int CountToggles(Pawn pawn) => GizmosOf(pawn).OfType<Command_Toggle>().Count();

// The column's worker — the game makes it of the def's class — and its protected members.
var worker = Activator.CreateInstance(mod.GetType("ASM.PawnColumnWorker_IndivProtection")!)!;
const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
var hasCheckbox = worker.GetType().GetMethod("HasCheckbox", Hidden)!;
var getValue = worker.GetType().GetMethod("GetValue", Hidden)!;
var setValue = worker.GetType().GetMethod("SetValue", Hidden)!;
bool HasCheckbox(Pawn pawn) => (bool)hasCheckbox.Invoke(worker, [pawn])!;
bool GetValue(Pawn pawn) => (bool)getValue.Invoke(worker, [pawn])!;
void SetValue(Pawn pawn, bool value) => setValue.Invoke(worker, [pawn, value, null]);

Check("animals only | the gizmo: the player's animal on the map gets one toggle", CountToggles(tabCow), 1);
Check("animals only | the gizmo: a human colonist gets none", CountToggles(colonist), 0);
Check("animals only | the gizmo: a mechanoid gets none", CountToggles(mech), 0);
Check("animals only | the gizmo: an animal of another faction gets none", CountToggles(stranger), 0);
Check("animals only | the gizmo: an animal off the maps gets none", CountToggles(inCaravan), 0);
Check("animals only | the column: the checkbox for the player's animal on the map", HasCheckbox(tabCow), true);
Check("animals only | the column: none for a human colonist", HasCheckbox(colonist), false);
Check("animals only | the column: none for an animal of another faction", HasCheckbox(stranger), false);
Check("animals only | the column: none for an animal off the maps", HasCheckbox(inCaravan), false);

Console.WriteLine("one state in the gizmo and in the column — and the click of either switches it");
// What the helper knows, the checkbox and the gizmo show: protected, value, active, label.
Command_Toggle ToggleGizmo(Pawn pawn) => GizmosOf(pawn).OfType<Command_Toggle>().Single();
string GetState(Pawn pawn) => $"{IsProtected(pawn)} {GetValue(pawn)} {ToggleGizmo(pawn).isActive!()} {ToggleGizmo(pawn).defaultLabel}";
string Protect = ASMKeys.Protect.Translate();
string Unprotect = ASMKeys.Unprotect.Translate();
var beforeClick = GetState(tabCow);
tabComp.dirty = false;
ToggleGizmo(tabCow).toggleAction!();
Check("toggle | the gizmo before the click: inactive, Protect; after it: active, Unprotect — the helper, the checkbox and the gizmo agree, the list of the map is told stale",
    $"{beforeClick} -> {GetState(tabCow)}, stale {tabComp.dirty}", $"False False False {Protect} -> True True True {Unprotect}, stale True");
tabComp.dirty = false;
SetValue(tabCow, false);
Check("toggle | the checkbox's click lifts what the gizmo's click put — the gizmo shows it, the list of the map is told stale",
    $"{GetState(tabCow)}, stale {tabComp.dirty}", $"False False False {Protect}, stale True");
SetValue(tabCow, true);
SetValue(tabCow, true);
var afterTwice = GetState(tabCow);
SetValue(tabCow, false);
Check("toggle | SetValue: true protects — the second true lifts nothing —, false lifts", $"{afterTwice} -> {GetState(tabCow)}", $"True True True {Unprotect} -> False False False {Protect}");

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;
