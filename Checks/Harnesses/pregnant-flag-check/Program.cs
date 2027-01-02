// The vanilla flag of the pregnant against the mod's table, run on the real mod assembly outside the game. Five rules of
// Specs/pregnant-slaughter.md. «Отступление к ванили»: a kind without a choice made in the table takes its mode from
// the vanilla flag — at any time, after any number of loads; the load of a map makes no choice of the flag. «Последнее
// изменение»: a choice in the table and the vanilla checkbox write the flag together, and the one changed last is the
// mode — the vanilla checkbox after the table's Defer gives Always or Never. «Старые сейвы»: the records a save of the
// version that adopted the flags at every load brought are dropped when the map is loaded — a kind whose mode this
// changes is named in a line of the log with its map, the records equal to their flags in one line —; a Defer stays a
// choice, and only what stayed counts for whether the mod's list stands in for the game's. «Переключатель меняет
// список»: the vanilla checkbox makes the mod's list stale. «Посадка гравикорабля» (ASM-0062): a gravship lands — the
// map's manager gets the list of configs the ship took off with and the game tells it the configs changed —; a kind
// without a record takes the brought flag and gets none, a record the brought flag disagrees with follows it, a Defer
// the brought flag leaves off stays, the list is made stale, and nothing of the mod's is set on a new map.
// The game's assembly is a stand-in (asm-stub). The Harmony patches themselves run in the game alone; their steps are
// played by hand, as the decompiled source of the window goes (1.7; the members are the same in the ref assembly of
// 1.6) and as the gravship landing goes (1.7, GravshipPlacementUtility.PlaceGravshipInMap): the checkbox of a row (Dialog_AutoSlaughter.DoAnimalRow) writes the kind's flag and recounts the window's
// columns — it does not tell the manager; the mod's patch of the window asks its helper (PregnantFlagHelper) whether a
// flag changed and tells the manager when one did; what the game runs after the manager's Notify_ConfigChanged is called
// as it is (Patch_AutoSlaughter_Notify.Notify_ConfigChanged.Postfix); the list is built by the engine as the component
// builds it (the component's own rebuild wants the mod's entry, which the stand-in has no base of). The helper is taken
// by its name: the build before the fix has none, and its run shows the engine as it was — red.
// The toggle of a row of the table (ASM-0094, Specs/slaughter-manager-window.md): one click is one step of the cycle
// («Беременные»), the drag it starts gives every row it passes the pressed row's mode («Протягивание беременных»), and
// both write the row as the table does — the record and the vanilla flag together («Переключатель мода пишет ванильный
// флаг»). The mouse events are the game's; their steps are played here through the toggle's helper, by its name too.
// The row of the manager's table (ASM-0046, nine rules of the same spec): what the row works out about its kind is asked
// of SlaughterRowHelper — the indicator of the name, a count over its limit, a kind away from the map, the egg —, the rows'
// order of SlaughterTable.GetOrderedConfigs, the row's counts of SlaughterTable.CountKind, the kind set up by priorities
// (SlaughterSettings.KindHasCustomPreferenceSettings) and the two protection counts of SlaughterListBuilder against the
// engine's list; the helpers are taken by their names too. The tips are the keys' texts, and the stand-in's translator
// returns a key as it is: the expected lines are the constants of ASMKeys. «Подсказка прочерка»: the dash is drawn in the
// game alone, so the row's drawing is read from its code by reflection — the tip of every dash is a key the translator
// takes right before the call. The row on the screen — the colors, the dashes, the egg icon, the tips under the mouse — is
// the game's.
// Grouping of the manager's table (Specs/slaughter-manager-window.md, spec 10 — «Переключатель», «Заголовки групп»,
// «По видам», «По ресурсам», «По модам»): SlaughterGroupingHelper classifies kinds by mod, type category, or gatherable
// body resource, partitions an already-ordered config list into non-empty groups preserving row order, formats headers,
// computes scroll content height, and writes mod settings immediately in SetMode.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using ASM;
using RimWorld;
using UnityEngine;
using Verse;

var mod = typeof(PregnantSlaughterSettings).Assembly;
var helper = mod.GetType("ASM.PregnantFlagHelper");
var getFlags = helper?.GetMethod("GetFlags", BindingFlags.Public | BindingFlags.Static);
var hasChange = helper?.GetMethod("HasChange", BindingFlags.Public | BindingFlags.Static);
// The toggle of the table's row: one click's step of the cycle, whether a passed row is written and with what, and
// the write of a row. Taken by its name: the build before the drag has none, and its run is red.
var toggle = mod.GetType("ASM.PregnantSlaughterToggleHelper");
var getNext = toggle?.GetMethod("GetNext", BindingFlags.Public | BindingFlags.Static);
var getPaintTarget = toggle?.GetMethod("GetPaintTarget", BindingFlags.Public | BindingFlags.Static);
var setMode = toggle?.GetMethod("Set", BindingFlags.Public | BindingFlags.Static);
// What the row of the table works out about its kind (SlaughterRowHelper) and the order of the rows (SlaughterTable), by
// their names: the build before the extraction has none, and the section of the row is red.
const BindingFlags PublicStatic = BindingFlags.Public | BindingFlags.Static;
var row = mod.GetType("ASM.SlaughterRowHelper");
var table = mod.GetType("ASM.SlaughterTable");
var hasProtectionRules = row?.GetMethod("HasProtectionRules", PublicStatic);
var hasForceCullRules = row?.GetMethod("HasForceCullRules", PublicStatic);
var hasPrioritySettings = row?.GetMethod("HasPrioritySettings", PublicStatic);
var isOverLimit = row?.GetMethod("IsOverLimit", PublicStatic);
var isAbsent = row?.GetMethod("IsAbsent", PublicStatic);
var getIndicatorPrefix = row?.GetMethod("GetIndicatorPrefix", PublicStatic);
var getIndicatorColor = row?.GetMethod("GetIndicatorColor", PublicStatic);
var getIndicatorTipLines = row?.GetMethod("GetIndicatorTipLines", PublicStatic);
var getEggDef = row?.GetMethod("GetEggDef", PublicStatic);
var getEggLayIntervalText = row?.GetMethod("GetEggLayIntervalText", PublicStatic);
var getOrderedConfigs = table?.GetMethod("GetOrderedConfigs", PublicStatic);
var countKind = table?.GetMethod("CountKind", PublicStatic);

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

// Vanilla's stages of a kind: a baby and a juvenile that cannot breed, an adult that can.
ThingDef Kind(string name) => new()
{
    defName = name,
    label = name.ToLowerInvariant(),
    race = new RaceProperties { hasGenders = true, lifeStageAges = [new(), new(), new LifeStageAge { def = new LifeStageDef { reproductive = true } }] }
};

var cow = Kind("Cow");
var hen = Kind("Hen");
var mare = Kind("Mare");
HediffDefOf.Pregnant = new HediffDef { defName = "Pregnant", label = "pregnant" };
PawnRelationDefOf.Bond = new PawnRelationDef { defName = "Bond", label = "bond" };
var nextId = 1;
// Maps are told apart in the log by their id, as the game names them.
var nextMapId = 7;

// A colony cow: an adult female, pregnant or not.
Pawn Cow(string name, bool pregnant = false)
{
    var pawn = new Pawn { def = cow, LabelShort = name, gender = Gender.Female, thingIDNumber = nextId++ };
    pawn.ageTracker.AgeBiologicalTicks = (long)(5f * GenDate.TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = true;

    if (pregnant)
    {
        pawn.health.hediffSet.hediffs.Add(new Hediff { def = HediffDefOf.Pregnant! });
    }

    return pawn;
}

// Three cows: F5 and F3, and the pregnant P6.
List<Pawn> Herd() => [Cow("F5"), Cow("F3"), Cow("P6", pregnant: true)];

// Vanilla's config of a kind: the limits (-1 — none) and the flag of the pregnant.
AutoSlaughterConfig Config(ThingDef animal, int females = -1, bool pregnant = false) => new()
{
    animal = animal,
    maxFemales = females,
    allowSlaughterPregnant = pregnant
};

// A map is read from the save: the manager's configs are the save's, the component is made, and FinalizeInit comes to
// it with the settings as the save left them.
(Map Map, AutoSlaughterManager Manager, ASM_MapComp Comp) ReadMap(Game game, AutoSlaughterConfig[] configs, PregnantSlaughterSettings? save = null)
{
    var map = new Map { uniqueID = nextMapId++ };
    var manager = new AutoSlaughterManager { map = map, configs = [.. configs] };
    map.autoSlaughterManager = manager;
    map.mapPawns.SpawnedColonyAnimals.AddRange(Herd());
    var comp = new ASM_MapComp(map);
    map.components.Add(comp);

    if (save != null)
    {
        comp.settings.pregnantSlaughter = save;
    }

    game.Maps.Add(map);
    MapComponentUtility.FinalizeInit(map);
    return (map, manager, comp);
}

// The engine's list for the map's herd, by name.
string List(AutoSlaughterManager manager, SlaughterSettings settings, Map map) =>
    string.Join(", ", SlaughterListBuilder.Build(map.mapPawns.SpawnedColonyAnimals, settings, manager, new SlaughterSelectionLog(false)).Select(pawn => pawn.LabelShort));

// The records the settings keep, by kind and mode.
string Records(PregnantSlaughterSettings pregnant) => string.Join(" ", pregnant.pregnantModes.Select(pair => $"{pair.Key.defName}={pair.Value}"));

PregnantSlaughterMode? Record(PregnantSlaughterSettings pregnant, ThingDef kind) =>
    pregnant.pregnantModes.TryGetValue(kind, out var mode) ? mode : null;

// What the game logged since the mark.
List<string> NewLines(int logged) => [.. Log.Messages.Skip(logged)];
string Join(IEnumerable<string> lines) => string.Join(" | ", lines);

// The mod's line about a kind whose mode the load changed: the map, the kind and both modes (LogHelper names the map).
string ChangedLine(Map map, string kind, PregnantSlaughterMode was, PregnantSlaughterMode now) =>
    LogHelper.GetLine(map, $"{kind}: pregnant slaughter {was} -> {now} after loading — the vanilla checkbox was toggled under the earlier version, where it changed nothing; the record is dropped, and the checkbox's change stands as the last one.");

// The mod's one line about the records that were the flags' own: nothing changed, and the line says how many.
string EqualLine(Map map, int count) => LogHelper.GetLine(map, count == 1
    ? "1 kind's record equals its vanilla pregnant flag and is dropped after loading — the mode stays as it was, held by the flag."
    : $"{count} kinds' records equal their vanilla pregnant flags and are dropped after loading — the modes stay as they were, held by the flags.");

// What the game runs after the manager's Notify_ConfigChanged (Patch_Notify).
void Answered(AutoSlaughterManager manager) => Patch_AutoSlaughter_Notify.Notify_ConfigChanged.Postfix(manager);

// A gravship lands (GravshipPlacementUtility.PlaceGravshipInMap, decompiled 1.7): the map's manager gets the list of
// configs the ship took off with — the very list, the game keeps a reference — and the game tells the manager the
// configs changed; what runs after that is the patch's answer. A new map is initialized before the ship is placed in
// it, so the landing comes after FinalizeInit, which ReadMap plays.
void Lands(AutoSlaughterManager manager, List<AutoSlaughterConfig> shipConfigs)
{
    manager.configs = shipConfigs;
    manager.Notify_ConfigChanged();
    Answered(manager);
}

// The end of a frame of the vanilla window (Patch_AutoSlaughter_Window.Postfix): the patch asks its helper whether a
// flag is not what the snapshot has and tells the manager when one is; only then does the game run the manager's answer.
void WindowFrameEnds(AutoSlaughterManager manager, object? flags, int told)
{
    if (flags != null && (bool)hasChange!.Invoke(null, [manager, flags])!)
    {
        manager.Notify_ConfigChanged();
    }

    if (manager.Changes != told)
    {
        Answered(manager);
    }
}

// A frame of the vanilla window where nothing is clicked: the snapshot, then the end of the frame.
void WindowFrame(AutoSlaughterManager manager)
{
    var flags = getFlags?.Invoke(null, [manager]);
    var told = manager.Changes;
    WindowFrameEnds(manager, flags, told);
}

// The vanilla checkbox of the pregnant and what the mod does around it, step by step: the window takes its snapshot,
// the checkbox writes the flag, the frame ends.
void VanillaCheckbox(AutoSlaughterManager manager, AutoSlaughterConfig config, bool allow)
{
    var flags = getFlags?.Invoke(null, [manager]);
    var told = manager.Changes;
    config.allowSlaughterPregnant = allow;
    WindowFrameEnds(manager, flags, told);
}

// A limit edited in the vanilla window (DoMaxColumn): the game tells the manager itself.
void LimitEdit(AutoSlaughterManager manager, AutoSlaughterConfig config, int females)
{
    config.maxFemales = females;
    manager.Notify_ConfigChanged();
    Answered(manager);
}

// The table's toggle (SlaughterTableRow.PregnantSlaughterModeButton): the mode, then the flag, then the manager is told.
void TableToggle(AutoSlaughterManager manager, SlaughterSettings settings, ThingDef kind, AutoSlaughterConfig config, PregnantSlaughterMode mode)
{
    settings.pregnantSlaughter.Set(kind, mode);
    config.allowSlaughterPregnant = mode == PregnantSlaughterMode.Always;
    manager.Notify_ConfigChanged();
    Answered(manager);
}

// The females' limit of the cows: two leaves the herd one over as soon as the pregnant cow counts, none leaves it three
// over — the pregnant cow is chosen too, and Defer spares her.
const int KeepTwo = 2;
const int KeepNone = 0;

var game = new Game();
Current.Game = game;

Console.WriteLine("Rule: Отступление к ванили — a map is loaded, no choice was made in the table");
var cowConfig = Config(cow, females: KeepTwo);
var henConfig = Config(hen, pregnant: true);
var (map, mgr, comp) = ReadMap(game, [cowConfig, henConfig]);
var settings = comp.settings;
var pregnant = settings.pregnantSlaughter;

Check("vanilla flag | the load of a map made no record of the flags", pregnant.pregnantModes.Count, 0);
Check("vanilla flag | nothing of the mod's is set: the game's list stands", settings.AnyCustomization, false);
Check("vanilla flag | the mod's list does not stand in for the game's", SlaughterListBuilder.ReplacesGameList(settings, mgr), false);
Check("vanilla flag | a kind without a choice, the flag off: Never", pregnant.Resolve(cow, cowConfig.allowSlaughterPregnant), PregnantSlaughterMode.Never);
Check("vanilla flag | a kind without a choice, the flag on: Always", pregnant.Resolve(hen, henConfig.allowSlaughterPregnant), PregnantSlaughterMode.Always);
Check("list | the flag off: the pregnant cow is no candidate — nobody is over the limit", List(mgr, settings, map), "");

Console.WriteLine("the vanilla window after the first load: the checkbox is toggled on — the lists did not change");
comp.dirty = false;
VanillaCheckbox(mgr, cowConfig, true);
Check("window | the checkbox on: the patch of the window tells the manager the config changed", mgr.Changes, 1);
Check("vanilla flag | the checkbox on: the kind's mode is Always", pregnant.Resolve(cow, cowConfig.allowSlaughterPregnant), PregnantSlaughterMode.Always);
Check("vanilla flag | the checkbox makes no record: the choice is the table's alone", Record(pregnant, cow), null);
Check("list | the checkbox on: the pregnant cow counts — one cow is over the limit", List(mgr, settings, map), "F5");
Check("list | the checkbox on: the mod's list is told stale", comp.dirty, true);
comp.dirty = false;
VanillaCheckbox(mgr, cowConfig, false);
Check("window | the checkbox off: the manager is told again", mgr.Changes, 2);
Check("vanilla flag | the checkbox off again: Never", pregnant.Resolve(cow, cowConfig.allowSlaughterPregnant), PregnantSlaughterMode.Never);
Check("list | the checkbox off again: the pregnant cow is spared", List(mgr, settings, map), "");
Check("list | the checkbox off: the mod's list is told stale", comp.dirty, true);

Console.WriteLine("a frame of the vanilla window where nothing is clicked — a flag that stands is no change");
comp.dirty = false;
var quiet = mgr.Changes;
WindowFrame(mgr);
Check("window | a frame without a click: the patch of the window tells the manager nothing", mgr.Changes, quiet);
Check("list | and the mod's list is not told stale", comp.dirty, false);

Console.WriteLine("Rule: Последнее изменение — the table, then the vanilla checkbox");
TableToggle(mgr, settings, cow, cowConfig, PregnantSlaughterMode.Defer);
Check("last change | Defer chosen in the table", pregnant.Resolve(cow, cowConfig.allowSlaughterPregnant), PregnantSlaughterMode.Defer);
Check("last change | the table's choice is the mod's setting: the mod's list stands in for the game's", SlaughterListBuilder.ReplacesGameList(settings, mgr), true);
Check("last change | the table writes the flag: Defer — off", cowConfig.allowSlaughterPregnant, false);
Check("list | Defer: the pregnant cow counts, and goes last — not the one chosen", List(mgr, settings, map), "F5");

Console.WriteLine("the vanilla window: a limit is edited, the checkbox of the pregnant is not touched");
var told = mgr.Changes;
LimitEdit(mgr, cowConfig, KeepNone);
Check("window | a limit edited: the patch of the window adds nothing — the game told the manager once", mgr.Changes - told, 1);
Check("last change | a limit edited in the vanilla window leaves the mode alone", pregnant.Resolve(cow, cowConfig.allowSlaughterPregnant), PregnantSlaughterMode.Defer);
Check("last change | and the record", Record(pregnant, cow), PregnantSlaughterMode.Defer);
Check("list | Defer, none to keep: the pregnant cow is chosen and deferred — not culled", List(mgr, settings, map), "F5, F3");

VanillaCheckbox(mgr, cowConfig, true);
Check("last change | the checkbox on after the table's Defer: Always", pregnant.Resolve(cow, cowConfig.allowSlaughterPregnant), PregnantSlaughterMode.Always);
Check("last change | Defer is dropped: the record follows the flag", Record(pregnant, cow), PregnantSlaughterMode.Always);
Check("list | the checkbox on after Defer: the pregnant cow is culled", List(mgr, settings, map), "F5, F3, P6");

VanillaCheckbox(mgr, cowConfig, false);
Check("last change | the checkbox off: Never", pregnant.Resolve(cow, cowConfig.allowSlaughterPregnant), PregnantSlaughterMode.Never);
Check("last change | the record follows the flag", Record(pregnant, cow), PregnantSlaughterMode.Never);
Check("list | the checkbox off: the pregnant cow is spared", List(mgr, settings, map), "F5, F3");

TableToggle(mgr, settings, cow, cowConfig, PregnantSlaughterMode.Defer);
Check("last change | the table's Defer after the checkbox: the table wins again", pregnant.Resolve(cow, cowConfig.allowSlaughterPregnant), PregnantSlaughterMode.Defer);
Check("last change | the record is the table's", Record(pregnant, cow), PregnantSlaughterMode.Defer);

Console.WriteLine("the flag changed by another mod, with nobody told: a record that disagrees with it is nothing");
cowConfig.allowSlaughterPregnant = true;
Check("last change | a flag changed behind the mod: the kind follows it at once", pregnant.Resolve(cow, cowConfig.allowSlaughterPregnant), PregnantSlaughterMode.Always);
Check("list | and the engine's list takes it", List(mgr, settings, map), "F5, F3, P6");
Answered(mgr);
Check("last change | the manager told once: the record follows the flag", Record(pregnant, cow), PregnantSlaughterMode.Always);

Console.WriteLine("Rule: Переключатель меняет список — a kind without a record, the mod's list stands in for another kind's sake");
pregnant.pregnantModes.Clear();
TableToggle(mgr, settings, hen, henConfig, PregnantSlaughterMode.Defer);
Check("list | the cow has no record", Record(pregnant, cow), null);
Check("list | the hen's Defer makes the mod's list stand in for the game's", SlaughterListBuilder.ReplacesGameList(settings, mgr), true);
cowConfig.allowSlaughterPregnant = false;
comp.dirty = false;
VanillaCheckbox(mgr, cowConfig, true);
Check("list | the checkbox on: the mod's list is told stale", comp.dirty, true);
Check("list | and takes the new mode: the pregnant cow is culled", List(mgr, settings, map), "F5, F3, P6");

Console.WriteLine("Rule: Старые сейвы — a save of the version that adopted the flags at every load");
// The import gave every tameable kind a record equal to its flag; the player's own Defer is as the table wrote it.
var oldCow = Config(cow);
var oldHen = Config(hen, pregnant: true);
var oldMare = Config(mare);
var logged = Log.Messages.Count;
var (oldMap, oldMgr, oldComp) = ReadMap(game, [oldCow, oldHen, oldMare], new PregnantSlaughterSettings
{
    pregnantModes = new()
    {
        [cow] = PregnantSlaughterMode.Never,
        [hen] = PregnantSlaughterMode.Always,
        [mare] = PregnantSlaughterMode.Defer
    }
});
var oldSettings = oldComp.settings;
var old = oldSettings.pregnantSlaughter;

Check("old save | Always and Never equal to their flags are dropped at the load", Records(old), "Mare=Defer");
Check("old save | the records equal to their flags: one line of the log, and it names the map", Join(NewLines(logged)), EqualLine(oldMap, 2));
Check("old save | Defer was never the import's: it stays a choice", Record(old, mare), PregnantSlaughterMode.Defer);
Check("old save | the dropped kinds follow their flags: the modes are as they were",
    $"{old.Resolve(cow, oldCow.allowSlaughterPregnant)} {old.Resolve(hen, oldHen.allowSlaughterPregnant)} {old.Resolve(mare, oldMare.allowSlaughterPregnant)}",
    "Never Always Defer");
Check("old save | what stayed is the mod's setting: the mod's list stands in for the game's", oldSettings.AnyCustomization, true);
old.pregnantModes.Clear();
logged = Log.Messages.Count;
MapComponentUtility.FinalizeInit(oldMap);
Check("old save | records of the flags alone: none stays", Records(old), "");
Check("old save | a load with nothing to drop writes no line", NewLines(logged).Count, 0);
Check("old save | and none counts: nothing of the mod's is set", oldSettings.AnyCustomization, false);
Check("old save | the game's list stands", SlaughterListBuilder.ReplacesGameList(oldSettings, oldMgr), false);

Console.WriteLine("one record equal to its flag alone: the one line speaks of one kind");
var loneCow = Config(cow);
logged = Log.Messages.Count;
var (loneMap, _, _) = ReadMap(game, [loneCow], new PregnantSlaughterSettings { pregnantModes = new() { [cow] = PregnantSlaughterMode.Never } });
Check("old save | one record equal to its flag: one line, of one kind, naming the map", Join(NewLines(logged)), EqualLine(loneMap, 1));

Console.WriteLine("the bug's own residue: the checkbox was toggled in the old version and did nothing — the record disagrees with the flag");
var staleCow = Config(cow, pregnant: true);
var staleMare = Config(mare, pregnant: true);
logged = Log.Messages.Count;
var (staleMap, _, staleComp) = ReadMap(game, [staleCow, staleMare], new PregnantSlaughterSettings
{
    pregnantModes = new()
    {
        [cow] = PregnantSlaughterMode.Never,
        [mare] = PregnantSlaughterMode.Defer
    }
});
var stale = staleComp.settings.pregnantSlaughter;

Check("old save | a record the flag disagrees with follows the flag — the last change is the checkbox's", Records(stale), "");
Check("old save | a kind whose mode the load changes is named in the log: the map, the kind, both modes",
    Join(NewLines(logged)),
    Join([ChangedLine(staleMap, "Cow", PregnantSlaughterMode.Never, PregnantSlaughterMode.Always), ChangedLine(staleMap, "Mare", PregnantSlaughterMode.Defer, PregnantSlaughterMode.Always)]));
Check("old save | the modes follow the flags",
    $"{stale.Resolve(cow, staleCow.allowSlaughterPregnant)} {stale.Resolve(mare, staleMare.allowSlaughterPregnant)}", "Always Always");
Check("old save | a kind that never had its own choice gets none from the checkbox", staleComp.settings.AnyCustomization, false);

// The toggle of a row (SlaughterTableRow.PregnantSlaughterModeButton) as its mouse events go, played through the helper:
// a press with the left button turns the kind one step of the cycle and writes the row at once; the drag it starts
// writes the rows the cursor passes while the button is held — only those not standing in the painted mode.
PregnantSlaughterMode? pressed = null;   // the mode the pressed row got: what its drag paints with
var toldBefore = mgr.Changes;

// A press of the left button on the toggle of the kind's row.
string Press(AutoSlaughterConfig config, ThingDef kind)
{
    if (getNext is null || setMode is null)
    {
        return "no helper";
    }

    pressed = (PregnantSlaughterMode)getNext.Invoke(null, [pregnant.Resolve(kind, config.allowSlaughterPregnant)])!;
    setMode.Invoke(null, [pregnant, config, kind, pressed]);
    mgr.Notify_ConfigChanged();
    Answered(mgr);
    return pressed.ToString()!;
}

// The cursor passes the toggle of the kind's row while the button is held.
string Pass(AutoSlaughterConfig config, ThingDef kind)
{
    if (getPaintTarget is null || setMode is null || pressed is null)
    {
        return "no helper";
    }

    var target = (PregnantSlaughterMode?)getPaintTarget.Invoke(null, [pregnant.Resolve(kind, config.allowSlaughterPregnant), pressed]);

    if (target is { } mode)
    {
        setMode.Invoke(null, [pregnant, config, kind, mode]);
        mgr.Notify_ConfigChanged();
        Answered(mgr);
    }

    return target?.ToString() ?? "not written";
}

Console.WriteLine("Rule: Беременные — one click on the toggle is one step of the cycle, written as the table writes");
// The cow stands without a choice, its vanilla flag off.
pregnant.pregnantModes.Clear();
cowConfig.allowSlaughterPregnant = false;
comp.dirty = false;
Check("click | Never, pressed: one step — Defer", Press(cowConfig, cow), "Defer");
Check("click | the pressed row is written at once: its record", Record(pregnant, cow), PregnantSlaughterMode.Defer);
Check("click | Defer writes the vanilla flag off", cowConfig.allowSlaughterPregnant, false);
Check("click | the manager is told of the pressed row once", mgr.Changes - toldBefore, 1);
Check("list | the mod's list is told stale by the toggle's write", comp.dirty, true);
toldBefore = mgr.Changes;
Check("click | Defer, pressed: Always", Press(cowConfig, cow), "Always");
Check("click | Always writes the vanilla flag on", cowConfig.allowSlaughterPregnant, true);
Check("click | Always, pressed: Never", Press(cowConfig, cow), "Never");
Check("click | Never writes the vanilla flag off", cowConfig.allowSlaughterPregnant, false);
Check("click | Never, pressed again: Defer — the cycle is closed", Press(cowConfig, cow), "Defer");

Console.WriteLine("Rule: Протягивание беременных — the drag gives every row it passes the pressed row's mode, not a step of each row's own cycle");
// The cow was just pressed from Never and got Defer; the button is still held. The hen follows its vanilla flag, on —
// Always; the mare's own choice is Always.
henConfig.allowSlaughterPregnant = true;
var mareConfig = Config(mare);
mgr.configs.Add(mareConfig);
pregnant.Set(mare, PregnantSlaughterMode.Always);
mareConfig.allowSlaughterPregnant = true;
toldBefore = mgr.Changes;
Check("drag | the hen in Always is passed: the pressed row's Defer — its own step would be Never", Pass(henConfig, hen), "Defer");
Check("drag | the hen's record", Record(pregnant, hen), PregnantSlaughterMode.Defer);
Check("drag | the hen's vanilla flag is written off", henConfig.allowSlaughterPregnant, false);
Check("drag | the mare in Always is passed: the same Defer", Pass(mareConfig, mare), "Defer");
Check("drag | the mare's record", Record(pregnant, mare), PregnantSlaughterMode.Defer);
Check("drag | the manager is told of the two rows written", mgr.Changes - toldBefore, 2);
toldBefore = mgr.Changes;
Check("drag | the pressed row, already in Defer, is passed again: not written", Pass(cowConfig, cow), "not written");
Check("drag | the hen, already in Defer, is passed again: not written", Pass(henConfig, hen), "not written");
Check("drag | the manager is told of no row that stood in the mode", mgr.Changes - toldBefore, 0);

Console.WriteLine("the drag goes back up: the hen's toggle is pressed — Defer turns Always; the rows passed take Always");
// The cow is put back to Never: its own step would be Defer, not the pressed row's Always; the mare — to Always, the painted mode.
pregnant.Set(cow, PregnantSlaughterMode.Never);
cowConfig.allowSlaughterPregnant = false;
pregnant.Set(mare, PregnantSlaughterMode.Always);
mareConfig.allowSlaughterPregnant = true;
toldBefore = mgr.Changes;
Check("click | the hen in Defer, pressed: Always", Press(henConfig, hen), "Always");
Check("drag | the cow in Never is passed: the pressed row's Always — its own step would be Defer", Pass(cowConfig, cow), "Always");
Check("drag | the cow's vanilla flag is written on", cowConfig.allowSlaughterPregnant, true);
Check("drag | the mare, already in Always, is passed: not written", Pass(mareConfig, mare), "not written");
Check("drag | the manager is told of the pressed row and of the one row written", mgr.Changes - toldBefore, 2);

Console.WriteLine("Rule: Посадка гравикорабля — the ship lands on a new map");
// A new map is generated and initialized before the ship is placed in it: its manager's configs are the new map's own
// — every flag off —, and the load made no record (Отступление к ванили). The ship took off from a map where the cows'
// pregnant were allowed — the vanilla checkbox or the table's Always, which writes the flag on — and the hens' not;
// its cows are two to keep.
var newCow = Config(cow);
var newHen = Config(hen);
var (newMap, newMgr, newComp) = ReadMap(game, [newCow, newHen]);
var newSettings = newComp.settings;
var fresh = newSettings.pregnantSlaughter;
Check("landing | the new map before the ship: every flag off, no record", $"{newCow.allowSlaughterPregnant} {newHen.allowSlaughterPregnant} | {Records(fresh)}", "False False | ");

var ship = new List<AutoSlaughterConfig> { Config(cow, females: KeepTwo, pregnant: true), Config(hen) };
told = newMgr.Changes;
newComp.dirty = false;
Lands(newMgr, ship);
Check("landing | the manager's configs are the ship's list — the very list", ReferenceEquals(newMgr.configs, ship), true);
Check("landing | the game told the manager once", newMgr.Changes - told, 1);
Check("landing | no record, the brought flag on: Always — the table shows what the vanilla window does", fresh.Resolve(cow, ship[0].allowSlaughterPregnant), PregnantSlaughterMode.Always);
Check("landing | no record, the brought flag off: Never", fresh.Resolve(hen, ship[1].allowSlaughterPregnant), PregnantSlaughterMode.Never);
Check("landing | the landing makes no record: the brought flags hold the modes", Records(fresh), "");
Check("list | the brought flag on: the pregnant cow counts — one cow is over the limit", List(newMgr, newSettings, newMap), "F5");
Check("list | the landing told the mod's list stale", newComp.dirty, true);
Check("landing | nothing of the mod's is set on the new map: the game's list stands", newSettings.AnyCustomization, false);
Check("landing | the mod's list does not stand in for the game's", SlaughterListBuilder.ReplacesGameList(newSettings, newMgr), false);

Console.WriteLine("the ship's list is the game's: a kind the map has a record of is not in it, and an empty list");
TableToggle(newMgr, newSettings, hen, ship[1], PregnantSlaughterMode.Defer);
Lands(newMgr, [Config(cow, females: KeepTwo, pregnant: true)]);
Check("landing | a kind the ship's list lacks: its record stays — there is no brought flag to disagree with", Records(fresh), "Hen=Defer");
Check("list | and the engine's list is built on the list that came", List(newMgr, newSettings, newMap), "F5");
Lands(newMgr, []);
Check("landing | an empty list: no error, the records stay", Records(fresh), "Hen=Defer");
Check("list | an empty list: no limits — nobody is chosen", List(newMgr, newSettings, newMap), "");

Console.WriteLine("Rule: Посадка гравикорабля — the ship lands on a second colony: a map that was, with the player's choices on it");
// The colony was saved with its kinds' modes as the table left them; the load dropped the Always and Never that only
// repeat its own flags and kept the player's two Defers (Старые сейвы).
var homeCow = Config(cow);
var homeHen = Config(hen);
var homeMare = Config(mare);
var (homeMap, homeMgr, homeComp) = ReadMap(game, [homeCow, homeHen, homeMare], new PregnantSlaughterSettings
{
    pregnantModes = new()
    {
        [cow] = PregnantSlaughterMode.Never,
        [hen] = PregnantSlaughterMode.Defer,
        [mare] = PregnantSlaughterMode.Defer
    }
});
var home = homeComp.settings;
var colony = home.pregnantSlaughter;
Check("landing | the colony before the ship: its own records — the player's two Defers", Records(colony), "Hen=Defer Mare=Defer");

// The ship brings the cows' and the hens' flag on and the horses' off; its cows are two to keep.
var ship2 = new List<AutoSlaughterConfig> { Config(cow, females: KeepTwo, pregnant: true), Config(hen, pregnant: true), Config(mare) };
told = homeMgr.Changes;
homeComp.dirty = false;
Lands(homeMgr, ship2);
Check("landing | the manager's configs are the ship's list", ReferenceEquals(homeMgr.configs, ship2), true);
Check("landing | the game told the manager once", homeMgr.Changes - told, 1);
Check("landing | a Defer the brought flag disagrees with follows it: the hens' — Always", Record(colony, hen), PregnantSlaughterMode.Always);
Check("landing | a Defer the brought flag agrees with stays: the horses'", Record(colony, mare), PregnantSlaughterMode.Defer);
Check("landing | a kind without a record takes the brought flag: the cows — Always", colony.Resolve(cow, ship2[0].allowSlaughterPregnant), PregnantSlaughterMode.Always);
Check("landing | and gets no record", Record(colony, cow), null);
Check("list | the landing told the mod's list stale", homeComp.dirty, true);
Check("list | the brought flag on: the pregnant cow is culled here too — one over the limit", List(homeMgr, home, homeMap), "F5");

Console.WriteLine("the player's own choice in the table against what the ship brings");
TableToggle(homeMgr, home, cow, ship2[0], PregnantSlaughterMode.Never);
Check("landing | the table's choice before the ship: Never, the flag off", $"{Record(colony, cow)} {ship2[0].allowSlaughterPregnant}", "Never False");
// The ship comes again from a map where the cows' pregnant are allowed and the hens' not.
var againCow = Config(cow, females: KeepTwo, pregnant: true);
var againHen = Config(hen);
var againMare = Config(mare);
Lands(homeMgr, [againCow, againHen, againMare]);
Check("landing | a record the brought flag disagrees with follows it: the cows' Never — Always", Record(colony, cow), PregnantSlaughterMode.Always);
Check("landing | the hens' Always of the last landing, the brought flag off now: Never", Record(colony, hen), PregnantSlaughterMode.Never);
Check("landing | the horses' Defer stays — the brought flag is off", Record(colony, mare), PregnantSlaughterMode.Defer);
Check("landing | the table shows the brought state: the cows — Always, the hens — Never, the horses — Defer",
    $"{colony.Resolve(cow, againCow.allowSlaughterPregnant)} {colony.Resolve(hen, againHen.allowSlaughterPregnant)} {colony.Resolve(mare, againMare.allowSlaughterPregnant)}",
    "Always Never Defer");
Check("list | the pregnant cow is culled", List(homeMgr, home, homeMap), "F5");

// A colony animal of a kind: an adult female, as the cows of the herd are.
Pawn Animal(ThingDef kind, string name)
{
    var pawn = new Pawn { def = kind, LabelShort = name, gender = Gender.Female, thingIDNumber = nextId++ };
    pawn.ageTracker.AgeBiologicalTicks = (long)(5f * GenDate.TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = true;

    return pawn;
}

// A helper's answer for a check: "no helper" when the build has no such method, the type of the exception when the call
// throws — a FAIL either way.
object? Ask(MethodInfo? method, params object?[]? call)
{
    if (method is null)
    {
        return "no helper";
    }

    try
    {
        return method.Invoke(null, call);
    }
    catch (Exception e)
    {
        return $"Unhandled exception: {(e.InnerException ?? e).GetType().Name}";
    }
}

// The lines of a tip as one text; any other answer as it is.
string Lines(object? answer) => answer is List<string> lines ? string.Join("\n", lines) : answer?.ToString() ?? "null";

// A key of the mod: the stand-in's translator gives the key back as the text, so the key is the expected line.
string Key(string name) => (string)typeof(ASMKeys).GetField(name)!.GetRawConstantValue()!;

Console.WriteLine("Rule: Строки — a row for every config with an animal; the kinds on the map first, each group by name");
var alpaca = Kind("Alpaca");
var zebra = Kind("Zebra");
var (rowMap, rowMgr, rowComp) = ReadMap(game, [Config(cow, pregnant: true), Config(hen)]);
rowMap.mapPawns.SpawnedColonyAnimals.Add(Animal(zebra, "Z1"));
// The manager's configs as a save brings them: the kinds away from the map first; the last has no animal.
var rows = new List<AutoSlaughterConfig> { Config(alpaca), Config(zebra), Config(cow, pregnant: true), Config(hen), new() };
rowMgr.configs = rows;

// The names of the rows' kinds from the skip-th on, the first `take` of them or all the rest; any other answer as it is.
string RowNames(Map m, List<AutoSlaughterConfig> input, int skip, int? take = null)
{
    var answer = Ask(getOrderedConfigs, m, input);

    if (answer is not List<AutoSlaughterConfig> ordered)
    {
        return answer?.ToString() ?? "null";
    }

    IEnumerable<string> names = ordered.Select(c => c.animal.LabelCap.ToString()).Skip(skip);

    return string.Join(", ", take is int count ? names.Take(count) : names);
}

string Kinds(List<AutoSlaughterConfig> input) => string.Join(", ", input.Select(c => c?.animal?.defName ?? "no animal"));
Check("rows | a row for every config with an animal — four of the five", Ask(getOrderedConfigs, rowMap, rows) is List<AutoSlaughterConfig> { Count: 4 }, true);
Check("rows | the kinds with animals on the map come first, by name", RowNames(rowMap, rows, 0, 2), "Cow, Zebra");
Check("rows | the kinds away from the map follow, by name", RowNames(rowMap, rows, 2), "Alpaca, Hen");
Check("rows | the same order from the reversed list", RowNames(rowMap, [.. Enumerable.Reverse(rows)], 0), "Cow, Zebra, Alpaca, Hen");
Check("rows | the list given is left as it was", Kinds(rows), "Alpaca, Zebra, Cow, Hen, no animal");

Console.WriteLine("Rule: Подсветка — a limit set and the current count over it");
Check("highlight | no limit (-1), nine animals: not over — the infinity is never painted red", Ask(isOverLimit, -1, 9), false);
Check("highlight | four animals at a limit of three: over", Ask(isOverLimit, 3, 4), true);
Check("highlight | three at a limit of three: not over — equal to the limit", Ask(isOverLimit, 3, 3), false);
Check("highlight | no animals at no limit", Ask(isOverLimit, 0, 0), false);
Check("highlight | one animal at a limit of zero: over", Ask(isOverLimit, 0, 1), true);

Console.WriteLine("Rule: Вида нет на карте — zero counts and the name are gray for a kind without animals on the map");
Check("absent | a current count of zero: the kind is away", Ask(isAbsent, 0), true);
Check("absent | a current count of two: the kind is on the map", Ask(isAbsent, 2), false);

// The row's current number of a kind (SlaughterTable.CountKind on the map): the total, and whether the row takes the kind
// as away from the map.
string Away(Map m, ThingDef kind)
{
    object?[] call = [m, kind, rows.First(c => c?.animal == kind), rowComp, null, null, null, null, null, null, null];
    var answer = Ask(countKind, call);

    if (answer is string text)
    {
        return text;
    }

    return $"{(int)call[4]!} → {Ask(isAbsent, (int)call[4]!)}";
}

var tableRows = (Ask(getOrderedConfigs, rowMap, rows) as List<AutoSlaughterConfig>)?.Select(c => c.animal).ToList() ?? [];
Check("absent | the cow, three on the map: on it", Away(rowMap, cow), "3 → False");
Check("absent | the hen, none on the map: away", Away(rowMap, hen), "0 → True");
Check("absent | the order and the gray agree: every kind of the first group is on the map", string.Join(" | ", tableRows.Take(2).Select(kind => Away(rowMap, kind))), "3 → False | 1 → False");
Check("absent | and every kind of the second group is away", string.Join(" | ", tableRows.Skip(2).Select(kind => Away(rowMap, kind))), "0 → True | 0 → True");

Console.WriteLine("Rule: Индикатор — a kind with protection rules: the star and the green name");
var (indMap, indMgr, indComp) = ReadMap(game, [Config(cow, pregnant: true), Config(hen)]);
var ind = indComp.settings;
Check("indicator | protection alone: the star", Ask(getIndicatorPrefix, true, false, false), "★ ");
Check("indicator | protection alone: the name is green", Ask(getIndicatorColor, true, false, false, false), Color.green);
Check("indicator | protection alone: the tip is the protection's line", Lines(Ask(getIndicatorTipLines, true, false, false, false)), Key("IndicatorProtection"));
ind.GetKindSettings(cow).specialRules.protectRules.Add([new ConditionProtectRule { condition = new PregnancyCondition() }]);
var cowProtection = Ask(hasProtectionRules, ind, cow);
Check("indicator | on the map, the cow with a rule of protection: the kind has protection rules", cowProtection, true);
Check("indicator | and the mark of its name is the star", Ask(getIndicatorPrefix, cowProtection, false, false), "★ ");
Check("indicator | a kind without rules: no mark", Ask(getIndicatorPrefix, Ask(hasProtectionRules, ind, hen), false, false), "");
Check("indicator | a kind without rules, on the map: the name is white", Ask(getIndicatorColor, false, false, false, false), Color.white);
Check("indicator | a kind without rules, away from the map: the name is gray", Ask(getIndicatorColor, false, false, false, true), Color.gray);

Console.WriteLine("Rule: Один индикатор на имя — one category is shown, the tip lists every one the kind is set up with");
Check("one indicator | all three: the star — the protection is shown", Ask(getIndicatorPrefix, true, true, true), "★ ");
Check("one indicator | all three: green", Ask(getIndicatorColor, true, true, true, false), Color.green);
Check("one indicator | all three: the tip lists the priorities, the force-cull and the protection", Lines(Ask(getIndicatorTipLines, true, true, true, false)), string.Join("\n", [Key("IndicatorPriority"), Key("IndicatorForceCull"), Key("IndicatorProtection")]));
Check("one indicator | the force-cull with the priorities: the arrow", Ask(getIndicatorPrefix, false, true, true), "▼ ");
Check("one indicator | the force-cull with the priorities: red", Ask(getIndicatorColor, false, true, true, false), Color.red);
Check("one indicator | the force-cull with the priorities: the tip lists the priorities and the force-cull", Lines(Ask(getIndicatorTipLines, false, true, true, false)), string.Join("\n", [Key("IndicatorPriority"), Key("IndicatorForceCull")]));
Check("one indicator | the priorities alone: the rhombus", Ask(getIndicatorPrefix, false, false, true), "◆ ");
Check("one indicator | the priorities alone: cyan", Ask(getIndicatorColor, false, false, true, false), Color.cyan);
Check("one indicator | the priorities alone: the tip lists them", Lines(Ask(getIndicatorTipLines, false, false, true, false)), Key("IndicatorPriority"));
Check("one indicator | a kind without sexes and without categories: no mark", Ask(getIndicatorPrefix, false, false, false), "");
Check("one indicator | a kind without sexes and without categories: the name is white", Ask(getIndicatorColor, false, false, false, false), Color.white);
Check("one indicator | a kind without sexes: the tip says where its animals are counted", Lines(Ask(getIndicatorTipLines, false, false, false, true)), Key("SexlessKindTip"));
Check("one indicator | nothing set: the tip is empty", Lines(Ask(getIndicatorTipLines, false, false, false, false)), "");
ind.GetKindSettings(cow).specialRules.forceCullRules.Add([new ConditionCullRule { condition = new BondCondition() }]);
ind.GetKindSettings(cow).prioritySettings.Add(RuleBucket.AdultFemale, new PregnancyPriorityRule());
var cowCull = Ask(hasForceCullRules, ind, cow);
var cowPriority = Ask(hasPrioritySettings, ind, cow);
Check("one indicator | on the map, the cow set up in all three: the row sees all three", $"{cowProtection} {cowCull} {cowPriority}", "True True True");
Check("one indicator | and the mark of its name: the star alone", Ask(getIndicatorPrefix, cowProtection, cowCull, cowPriority), "★ ");

Console.WriteLine("Rule: Индикатор приоритетов — the kind counts as set up by priorities by its own age settings or by a rule");
Check("priority indicator | a kind without settings of its own: not set up", ind.KindHasCustomPreferenceSettings(hen), false);
ind.GetKindSettings(hen);
Check("priority indicator | the kind's settings equal to the globals: not set up", ind.KindHasCustomPreferenceSettings(hen), false);
ind.GetKindSettings(hen).prioritySettings.Add(RuleBucket.AdultFemale, new PregnancyPriorityRule());
Check("priority indicator | a rule of the priority lists: set up", ind.KindHasCustomPreferenceSettings(hen), true);
Check("priority indicator | the row asks the same of the kind", Ask(hasPrioritySettings, ind, hen), true);
var directions = new KindPreferenceSettings();
directions.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
ind.GetKindSettings(mare).preferenceSettings.Reset(directions);
Check("priority indicator | age settings of the kind's own: set up", ind.KindHasCustomPreferenceSettings(mare), true);

Console.WriteLine("the row's three questions about a kind with nothing of its own — each answers no, without the kind's settings and with them");
var (bareMap, bareMgr, bareComp) = ReadMap(game, [Config(hen), Config(mare)]);
var bare = bareComp.settings;
Check("indicator | a kind without settings of its own: no protection rules", Ask(hasProtectionRules, bare, hen), false);
Check("one indicator | a kind without settings of its own: no force-cull rules", Ask(hasForceCullRules, bare, hen), false);
Check("priority indicator | a kind without settings of its own: the row's question answers no", Ask(hasPrioritySettings, bare, mare), false);
bare.GetKindSettings(hen);
bare.GetKindSettings(mare);
Check("indicator | the kind's settings are there, with no rule of protection: no protection rules", Ask(hasProtectionRules, bare, hen), false);
Check("one indicator | the kind's settings are there, with no rule of force-cull: no force-cull rules", Ask(hasForceCullRules, bare, hen), false);
Check("priority indicator | the kind's settings are there, equal to the globals: the row's question answers no", Ask(hasPrioritySettings, bare, mare), false);
bare.GetKindSettings(hen).specialRules.forceCullRules.Add([new ConditionCullRule { condition = new BondCondition() }]);
Check("one indicator | a rule of force-cull alone: force-cull rules, and no protection", $"{Ask(hasForceCullRules, bare, hen)} {Ask(hasProtectionRules, bare, hen)}", "True False");

Console.WriteLine("Rule: Числа защиты — the counts of the protection columns are what the engine goes by");
var protCow = Config(cow, females: KeepTwo, pregnant: true);
var (protMap, protMgr, protComp) = ReadMap(game, [protCow, Config(hen)]);
var prot = protComp.settings;
var herd = protMap.mapPawns.SpawnedColonyAnimals;
Check("protection counts | nothing set: no animal is kept by rules", SlaughterListBuilder.CountProtectedByRules(herd, prot, cow), 0);
Check("protection counts | nothing set: no animal is protected individually", SlaughterListBuilder.CountIndividuallyProtected(herd, cow), 0);
prot.GetKindSettings(cow).specialRules.protectRules.Add([new ConditionProtectRule { condition = new PregnancyCondition() }]);
Check("protection counts | the cow's rule of protection keeps the pregnant cow", SlaughterListBuilder.CountProtectedByRules(herd, prot, cow), 1);
Check("list | and the engine keeps the same: one cow over the limit — the protected one is not chosen", List(protMgr, prot, protMap), "F5");
protCow.maxFemales = 3;
Check("protection counts | another limit does not change the count", SlaughterListBuilder.CountProtectedByRules(herd, prot, cow), 1);
Check("list | nobody over the limit: the protected one is chosen by nobody either", List(protMgr, prot, protMap), "");
IndividualProtectionHelper.Toggle(herd[0]);
Check("protection counts | the first cow marked in the game: one is protected individually", SlaughterListBuilder.CountIndividuallyProtected(herd, cow), 1);
Check("protection counts | the mark of the game is no rule: the rules keep the pregnant cow alone", SlaughterListBuilder.CountProtectedByRules(herd, prot, cow), 1);
Check("protection counts | another kind's row counts none of the cows", SlaughterListBuilder.CountIndividuallyProtected(herd, hen), 0);
IndividualProtectionHelper.Toggle(herd[0]);
Check("protection counts | the mark taken back: none", SlaughterListBuilder.CountIndividuallyProtected(herd, cow), 0);

Console.WriteLine("Rule: Яйцекладущие — an egg-laying kind's count is shown with its own egg; the tip names the laying interval");
var goose = Kind("Goose");
var fertilized = new ThingDef { defName = "GooseEggFertilized", label = "goose egg (fertilized)" };
var unfertilized = new ThingDef { defName = "GooseEggUnfertilized", label = "goose egg" };
var layer = new CompProperties_EggLayer { eggLayIntervalDays = 1.5f, eggFertilizedDef = fertilized, eggUnfertilizedDef = unfertilized };
// The egg a kind's count is shown with: the egg's name, or why there is none.
string Egg(object? answer) => answer is ThingDef egg ? egg.defName ?? "no name" : answer is null ? "no egg" : answer.ToString()!;
Check("eggs | a kind without the egg layer: no egg", Egg(Ask(getEggDef, cow)), "no egg");
goose.comps.Add(layer);
Check("eggs | both eggs of the kind: the fertilized one", Egg(Ask(getEggDef, goose)), "GooseEggFertilized");
layer.eggFertilizedDef = null!;
Check("eggs | the unfertilized egg alone: it", Egg(Ask(getEggDef, goose)), "GooseEggUnfertilized");
// The interval is printed with the decimal separator of the current culture: here it is the invariant one.
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
Check("eggs | the laying interval of a day and a half", Ask(getEggLayIntervalText, goose), "1.5");
layer.eggLayIntervalDays = 2f;
Check("eggs | of two whole days: no fraction", Ask(getEggLayIntervalText, goose), "2");
layer.eggLayIntervalDays = 0.75f;
Check("eggs | of three quarters of a day", Ask(getEggLayIntervalText, goose), "0.75");

// The code of a method of the mod, as far as the tip of a dash needs it: every string literal it loads ("key") and every
// method it calls ("call"), in the order of the code; how far the read got, and the code's length. The assembly is read as
// a file, as sexless-animals-check reads it — a method body is not given by the loaded assembly. The dash itself is drawn
// in the game alone. An opcode the reader does not know throws, and so does a code that ends after FE or where the count
// of the targets of switch, or the targets themselves, does not lie within the body: there the read never passes silently.
// A code cut on the operand of any other opcode is read to the overhanging end of its last instruction — the rule sees
// that the code is not read to its end.
// The operand of every opcode is taken from the table of System.Reflection.Emit.OpCodes (OperandType) — the reader keeps
// no table of its own: one written by hand went apart from ECMA-335. Eight reserved values of ECMA-335 stand in that table
// as opcodes without an operand — prefix7 … prefix1 (0xF8–0xFE) and prefixref (0xFF); they are not instructions, and the
// reader leaves them out by name, whatever the case of the name in the runtime (0xFE is handled on its own in Read, as the
// prefix of the two-byte opcodes). A byte the reader has no opcode for throws.
var reserved = new HashSet<string>(["prefix1", "prefix2", "prefix3", "prefix4", "prefix5", "prefix6", "prefix7", "prefixref"], StringComparer.OrdinalIgnoreCase);
var operandTypes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (OpCode)f.GetValue(null))
    .Where(o => !reserved.Contains(o.Name)).ToArray();
var oneByte = operandTypes.Where(o => o.Size == 1).ToDictionary(o => (int)(byte)o.Value, o => o.OperandType);
var twoByte = operandTypes.Where(o => o.Size == 2).ToDictionary(o => (int)(byte)o.Value, o => o.OperandType);

// One instruction of a body of code: where it starts and how long it is — the opcode with its operand, — and the four
// bytes after the opcode, for the opcodes that carry a token or a number. The body is any array of bytes: the reader is
// checked on bodies the harness assembles itself.
(int Start, int Length, int Op, int Second, int Token)[] Read(byte[] il)
{
    var read = new List<(int, int, int, int, int)>();
    int i = 0;

    while (i < il.Length)
    {
        int start = i;
        int op = il[i++];

        if (op == 0xFE && i == il.Length)
        {
            throw new InvalidOperationException("the code ends after FE — the prefix of the two-byte opcodes without its second byte");
        }

        int second = op == 0xFE ? il[i++] : -1;
        int at = i;
        int code = second >= 0 ? second : op;

        if (!(second >= 0 ? twoByte : oneByte).TryGetValue(code, out OperandType operand))
        {
            throw new InvalidOperationException($"opcode {(second >= 0 ? "FE " : "")}{code:X2} is not known to the reader");
        }

        int size = operand switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
            OperandType.InlineVar => 2,
            OperandType.InlineI8 or OperandType.InlineR => 8,
            OperandType.InlineSwitch => 4,   // uint N — the count; its N distances of four bytes are added below, where the count is read
            _ => 4,
        };

        if (operand == OperandType.InlineSwitch)
        {
            // The count has no sign, and it is counted in long: taken for a signed number, it sends the reader back or
            // around its own bytes. The count and the targets must lie within the body — a code that ends on them throws.
            if (at + 4 > il.Length)
            {
                throw new InvalidOperationException("the code ends inside the count of the targets of switch — not all of its four bytes are in the body");
            }

            uint count = BitConverter.ToUInt32(il, at);

            if (at + 4L + 4L * count > il.Length)
            {
                throw new InvalidOperationException($"the code ends inside the targets of switch — {count} distances of four bytes do not fit in the body");
            }

            size = (int)(4L + 4L * count);
        }
        int token = at + 4 <= il.Length ? BitConverter.ToInt32(il, at) : 0;
        read.Add((start, i - start + size, op, second, token));
        i = at + size;
    }

    return [.. read];
}

// The steps of a body of code, in its order: "key" with the literal for every string the code loads, "call" with the name
// of the method for every method it calls.
List<(string Kind, string Name)> StepsOf((int Start, int Length, int Op, int Second, int Token)[] instructions, MetadataReader metadata)
{
    // The name of the method a call names, wherever it is defined: in the mod, in the game's stand-in or in a generic one.
    string MethodName(int token)
    {
        int index = token & 0xFFFFFF;

        switch (token >> 24)
        {
            case 0x06:
                return metadata.GetString(metadata.GetMethodDefinition(MetadataTokens.MethodDefinitionHandle(index)).Name);
            case 0x0A:
                return metadata.GetString(metadata.GetMemberReference(MetadataTokens.MemberReferenceHandle(index)).Name);
            case 0x2B:
                EntityHandle method = metadata.GetMethodSpecification(MetadataTokens.MethodSpecificationHandle(index)).Method;

                return method.Kind == HandleKind.MethodDefinition ? metadata.GetString(metadata.GetMethodDefinition((MethodDefinitionHandle)method).Name)
                    : metadata.GetString(metadata.GetMemberReference((MemberReferenceHandle)method).Name);
            default:
                return "?";
        }
    }

    var steps = new List<(string, string)>();

    foreach (var (_, _, op, second, token) in instructions)
    {
        if (second < 0)
        {
            if (op == 0x72)
            {
                steps.Add(("key", metadata.GetUserString(MetadataTokens.UserStringHandle(token & 0xFFFFFF))));
            }
            else if (op is 0x28 or 0x6F or 0x73)
            {
                steps.Add(("call", MethodName(token)));
            }
        }
    }

    return steps;
}

// A method of the mod with its code, read from the assembly file, for as long as the question about it runs.
T WithCode<T>(string type, string name, Func<byte[], MetadataReader, T> ask)
{
    using var assembly = new PEReader(File.OpenRead(mod.Location));
    var metadata = assembly.GetMetadataReader();
    var definition = metadata.MethodDefinitions.Select(metadata.GetMethodDefinition)
        .First(m => metadata.GetString(m.Name) == name && metadata.GetString(metadata.GetTypeDefinition(m.GetDeclaringType()).Name) == type);

    return ask(assembly.GetMethodBody(definition.RelativeVirtualAddress).GetILBytes()!, metadata);
}

(List<(string Kind, string Name)> Steps, int End, int Length) Code(string type, string name) => WithCode(type, name, (il, metadata) =>
{
    var read = Read(il);

    // How far the read got: the end of the last instruction.
    return (StepsOf(read, metadata), read.Length == 0 ? 0 : read[^1].Start + read[^1].Length, il.Length);
});

// The tips of the dashes a method draws, one per call of the dash: the key the translator took right before the call
// (the tip is the translated text), "raw <key>" — the key handed over as it is, "?" — neither; or why the code is not read.
string[] DashTips(MethodInfo? method)
{
    if (method is null)
    {
        return ["no method"];
    }

    try
    {
        var (steps, end, length) = Code("SlaughterTableRow", "Draw");

        if (end != length)
        {
            return [$"the code is not read to its end: {end} of {length}"];
        }

        var tips = new List<string>();

        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i] is not { Kind: "call", Name: "Dash" })
            {
                continue;
            }

            // The translator's answer is a TaggedString, the dash takes a string: one conversion may stand between them — it carries the text on.
            int translator = i - 1;

            if (translator >= 0 && steps[translator].Kind == "call" && steps[translator].Name != "Translate")
            {
                translator--;
            }

            tips.Add(i < 2 ? "?" : translator >= 1 && steps[translator] is { Kind: "call", Name: "Translate" } && steps[translator - 1].Kind == "key" ? steps[translator - 1].Name
                : steps[i - 1].Kind == "key" ? $"raw {steps[i - 1].Name}"
                : "?");
        }

        return [.. tips];
    }
    catch (Exception e)
    {
        return [$"Unhandled exception: {(e.InnerException ?? e).GetType().Name}"];
    }
}

Console.WriteLine("Rule: Подсказка прочерка — the tip over a dash is the translated text, not the key");
// The row's drawing (SlaughterTableRow.Draw) hands its dashes their tips: two over the male groups of a kind without sexes,
// one over the pregnant group of a kind that cannot get pregnant. The stand-in's translator gives the key back as the text,
// so the tips are told by the code: each is a key the translator takes right before the dash.
var draw = mod.GetType("ASM.SlaughterTableRow")?.GetMethod("Draw", PublicStatic);
Check("dash tip | the row's drawing is found by its name", draw is not null, true);
var dashTips = DashTips(draw);
Check("dash tip | the adults' male group's dash of a kind without sexes: the translated ASM.SexlessColumnsTip", dashTips.Length > 0 ? dashTips[0] : "no dash", Key("SexlessColumnsTip"));
Check("dash tip | the young's male group's dash of the kind: the translated ASM.SexlessColumnsTip", dashTips.Length > 1 ? dashTips[1] : "no second dash", Key("SexlessColumnsTip"));
Check("dash tip | the pregnant group's dash of a kind that cannot get pregnant: the translated ASM.PregnancyImpossibleTip", dashTips.Length > 2 ? dashTips[2] : "no third dash", Key("PregnancyImpossibleTip"));
Check("dash tip | the row draws three dashes, and every tip is a translated text — no key itself", string.Join(" | ", dashTips), string.Join(" | ", [Key("SexlessColumnsTip"), Key("SexlessColumnsTip"), Key("PregnancyImpossibleTip")]));

Console.WriteLine("The reader of the code itself — a tool of the rule above, not a rule of a spec: bodies of code assembled by the harness");
// The instruction under test with its operand, then ret (0x2A): where each of the two starts and how long it is.
string Bounds(byte[] body)
{
    try
    {
        return string.Join(" ", Read(body).Select(x => $"{x.Start}+{x.Length}"));
    }
    catch (Exception e)
    {
        return $"throws {(e.InnerException ?? e).GetType().Name}";
    }
}

const string NoneThenRet = "0+1 1+1", TokenThenRet = "0+5 5+1";

Check("reader | ldind.i1 … ldind.r4 (0x46–0x4E) have no operand: the next instruction follows at once", string.Join(" ", Enumerable.Range(0x46, 9).Select(op => Bounds([(byte)op, 0x2A]))), string.Join(" ", Enumerable.Repeat(NoneThenRet, 9)));
Check("reader | conv.u1 (0xD2) has no operand: the next instruction follows at once", Bounds([0xD2, 0x2A]), NoneThenRet);
Check("reader | conv.ovf.i.un (0x8A) has no operand: the next instruction follows at once", Bounds([0x8A, 0x2A]), NoneThenRet);
Check("reader | conv.ovf.u.un (0x8B) has no operand: the next instruction follows at once", Bounds([0x8B, 0x2A]), NoneThenRet);
Check("reader | conv.ovf.u (0xD5) has no operand: the next instruction follows at once", Bounds([0xD5, 0x2A]), NoneThenRet);
Check("reader | add.ovf (0xD6) has no operand: the next instruction follows at once", Bounds([0xD6, 0x2A]), NoneThenRet);
Check("reader | switch (0x45): the count and the targets are its operand, 4 + 4 * N — the next instruction follows the last target", Bounds([0x45, .. BitConverter.GetBytes(2), .. BitConverter.GetBytes(10), .. BitConverter.GetBytes(20), 0x2A]), "0+13 13+1");
Check("reader | switch (0x45) with no target: the four bytes of the count alone", Bounds([0x45, 0, 0, 0, 0, 0x2A]), TokenThenRet);
// A token that would read as code — a string load (0x72) and a copy of a structure (0x70): a reader taking the opcode as
// operand-less reads past the instructions here.
Check("reader | box (0x8C): its four-byte token is not read as code", Bounds([0x8C, 0x72, 0x70, 0, 0, 0x2A]), TokenThenRet);
Check("reader | ldelema (0x8F): its four-byte token is not read as code", Bounds([0x8F, 0x72, 0x70, 0, 0, 0x2A]), TokenThenRet);
// The steps the reader names — a key and a call — do not change when the opcode with its token stands before them: the
// body is the drawing's own first string load and first call, with and without the opcode in front.
(string WithOpcode, string Alone) StepsWith(byte opcode) => WithCode("SlaughterTableRow", "Draw", (il, metadata) =>
{
    var read = Read(il);
    var key = read.First(x => x.Op == 0x72);
    var call = read.First(x => x.Op is 0x28 or 0x6F or 0x73);
    byte[] alone = [.. il[key.Start..(key.Start + key.Length)], .. il[call.Start..(call.Start + call.Length)], 0x2A];

    string Show(byte[] body)
    {
        try
        {
            return string.Join(" | ", StepsOf(Read(body), metadata).Select(step => $"{step.Kind} {step.Name}"));
        }
        catch (Exception e)
        {
            return $"throws {(e.InnerException ?? e).GetType().Name}";
        }
    }

    return (Show([opcode, 0x72, 0x70, 0, 0, .. alone]), Show(alone));
});
var boxSteps = StepsWith(0x8C);
var ldelemaSteps = StepsWith(0x8F);
Check("reader | box (0x8C) before a key and a call: the steps are the two instructions' own", boxSteps.WithOpcode, boxSteps.Alone);
Check("reader | ldelema (0x8F) before a key and a call: the steps are the two instructions' own", ldelemaSteps.WithOpcode, ldelemaSteps.Alone);
Check("reader | a one-byte opcode System.Reflection.Emit.OpCodes does not have (0x24) throws: it is not an instruction without an operand", Bounds([0x24, 0x2A]), "throws InvalidOperationException");
Check("reader | a two-byte opcode System.Reflection.Emit.OpCodes does not have (FE 1B) throws", Bounds([0xFE, 0x1B, 0x2A]), "throws InvalidOperationException");
// The reserved values of ECMA-335 stand in .NET's table as opcodes without an operand (prefix7 … prefixref, 0xF8–0xFF):
// they are not instructions, and each throws at the start of the code and after an instruction (a nop, 0x00). 0xFE is the
// prefix of the two-byte opcodes: a code ending right after it is not read silently either.
const string Throws = "throws InvalidOperationException";

Check("reader | the reserved byte 0xF8 (prefix7) at the start of the code and after an instruction throws: it is not an instruction without an operand", $"{Bounds([0xF8, 0x2A])} ; {Bounds([0x00, 0xF8, 0x2A])}", $"{Throws} ; {Throws}");
Check("reader | the reserved byte 0xFC (prefix3) at the start of the code and after an instruction throws: it is not an instruction without an operand", $"{Bounds([0xFC, 0x2A])} ; {Bounds([0x00, 0xFC, 0x2A])}", $"{Throws} ; {Throws}");
Check("reader | the reserved byte 0xFD (prefix2) at the start of the code and after an instruction throws: it is not an instruction without an operand", $"{Bounds([0xFD, 0x2A])} ; {Bounds([0x00, 0xFD, 0x2A])}", $"{Throws} ; {Throws}");
Check("reader | the reserved byte 0xFF (prefixref) at the start of the code and after an instruction throws: it is not an instruction without an operand", $"{Bounds([0xFF, 0x2A])} ; {Bounds([0x00, 0xFF, 0x2A])}", $"{Throws} ; {Throws}");
Check("reader | the code ending right after 0xFE — the prefix of the two-byte opcodes without its second byte — throws: it is not read silently", Bounds([0x00, 0xFE]), Throws);
// The count of the targets of switch has no sign, and the count and the targets must lie within the body. Taken for a
// signed number, the count sends the reader back — out of the code, or into the bytes of its own count —, and a body cut
// on its targets was read to an end beyond the code. A whole switch is read by ECMA-335: 4 + 4 * N bytes, and the last
// target may end exactly at the end of the body. What the reader says of a body it refuses is the type and the message of
// its exception: the reader's own exceptions are told from an exception of the runtime by both.
string Outcome(byte[] body)
{
    try
    {
        return $"read {string.Join(" ", Read(body).Select(x => $"{x.Start}+{x.Length}"))}";
    }
    catch (Exception e)
    {
        Exception thrown = e.InnerException ?? e;

        return $"throws {thrown.GetType().Name}: {thrown.Message}";
    }
}

const string CountCut = "throws InvalidOperationException: the code ends inside the count of the targets of switch — not all of its four bytes are in the body";
const string TargetsCut = "throws InvalidOperationException: the code ends inside the targets of switch — ";

Check("reader | switch (0x45) with one target, then ret: 4 + 4 bytes — the next instruction follows the target", Bounds([0x45, 1, 0, 0, 0, 0x10, 0, 0, 0, 0x2A]), "0+9 9+1");
Check("reader | switch (0x45) whose last target ends exactly at the end of the code — one target, two targets, no target: read to the end, no exception", $"{Bounds([0x45, 1, 0, 0, 0, 0x10, 0, 0, 0])} ; {Bounds([0x45, 2, 0, 0, 0, 0x10, 0, 0, 0, 0x20, 0, 0, 0])} ; {Bounds([0x45, 0, 0, 0, 0])}", "0+9 ; 0+13 ; 0+5");
Check("reader | switch (0x45) whose targets are cut by the end of the code — the second of two by half, all of three — throws: it is not read to an end beyond the code", $"{Outcome([0x45, 2, 0, 0, 0, 0x10, 0, 0, 0, 0, 0])} ; {Outcome([0x45, 3, 0, 0, 0])}", $"{TargetsCut}2 distances of four bytes do not fit in the body ; {TargetsCut}3 distances of four bytes do not fit in the body");
Check("reader | the code ending on the count of the targets of switch — without its bytes and with three of its four — throws", $"{Outcome([0x45])} ; {Outcome([0x45, 0, 0, 0])}", $"{CountCut} ; {CountCut}");
Check("reader | switch (0x45) with the count 0x80000000, the top bit set: throws the reader's exception, not an overflow of a signed count", Outcome([0x45, 0, 0, 0, 0x80, 0x2A]), $"{TargetsCut}2147483648 distances of four bytes do not fit in the body");
Check("reader | switch (0x45) with the count 0xFFFFFFFE after a nop: throws the reader's exception — the reader does not step back out of the code", Outcome([0x00, 0x45, 0xFE, 0xFF, 0xFF, 0xFF, 0x2A]), $"{TargetsCut}4294967294 distances of four bytes do not fit in the body");
Check("reader | switch (0x45) with the count 0xFFFFFFFF: throws about the targets — not about the bytes the reader would read in their place", Outcome([0x45, 0xFF, 0xFF, 0xFF, 0xFF, 0x2A]), $"{TargetsCut}4294967295 distances of four bytes do not fit in the body");
Check("reader | a code ending on the operand of another opcode — ldc.i4 (0x20), ldstr (0x72) and ldc.r8 (0x23) — is read without an exception: the last instruction overhangs the end, and the rule sees it", $"{Bounds([0x20])} ; {Bounds([0x72])} ; {Bounds([0x23])}", "0+5 ; 0+5 ; 0+9");

Console.WriteLine("Rule: Ранг, Следующие совпавшие правила, Сигналы — настройка мода — the build's own order: the matches it collects for each animal (GetRuleMatches) and the setting it hands to both of its sorts, in a bucket and in the total (ASM-0093)");
// A cow of the herd of an order: of the age named, sick or not (a hediff that makes a sick thought).
Pawn SickCow(string name, float years, bool sick = false)
{
    var pawn = new Pawn { def = cow, LabelShort = name, gender = Gender.Female, thingIDNumber = nextId++ };
    pawn.ageTracker.AgeBiologicalTicks = (long)(years * GenDate.TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = true;

    if (sick)
    {
        pawn.health.hediffSet.hediffs.Add(new Hediff { def = new HediffDef { defName = "Flu", makesSickThought = true } });
    }

    return pawn;
}

// A map with the herd given, read as the harness's maps are.
(Map Map, AutoSlaughterManager Manager, ASM_MapComp Comp) OrderMap(Game game, List<Pawn> herd, AutoSlaughterConfig[] configs)
{
    var map = new Map { uniqueID = nextMapId++ };
    var manager = new AutoSlaughterManager { map = map, configs = [.. configs] };
    map.autoSlaughterManager = manager;
    map.mapPawns.SpawnedColonyAnimals.AddRange(herd);
    var comp = new ASM_MapComp(map);
    map.components.Add(comp);
    game.Maps.Add(map);
    MapComponentUtility.FinalizeInit(map);
    return (map, manager, comp);
}

// The rules of the females bucket of the cow: «not pregnant», then «sick», then «not sick» — a cow of the herd matches the
// first and one more: the sick one the second, the plain one the third; or the first alone (noSignals: one rule).
// The bucket's age direction is the kind's own: the youngest first.
void BucketRules(SlaughterSettings settings, bool oneRule)
{
    var kind = settings.GetKindSettings(cow);
    kind.prioritySettings.Add(RuleBucket.AdultFemale, new PregnancyPriorityRule { has = false });

    if (!oneRule)
    {
        kind.prioritySettings.Add(RuleBucket.AdultFemale, new DiseaseAnyPriorityRule { has = true });
        kind.prioritySettings.Add(RuleBucket.AdultFemale, new DiseaseAnyPriorityRule { has = false });
    }

    kind.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
}

// The next matched rules order the animals of one rank before the age and whatever the setting: the plain cow, matching
// the lower rule, is culled before the sick one matching the higher — in a bucket (both over the limit) and in the total
// (one of the two). The ages are set against that order: in the bucket the youngest goes first, in the total the oldest.
var modSettingsBefore = ASMMod.Settings;

foreach (var on in new[] { true, false })
{
    ASMMod.Settings = new ASMSettings { useSlaughterSignals = on };
    var (ruleMap, ruleMgr, ruleComp) = OrderMap(game, [SickCow("plain", 9f), SickCow("sick", 1f, sick: true)], [Config(cow, females: 0)]);
    BucketRules(ruleComp.settings, oneRule: false);
    Check($"build order | the setting {(on ? "on" : "off")}: in a bucket the next matched rules order the animals of one rank — the one matching the lower rule is culled first, whatever its age",
        List(ruleMgr, ruleComp.settings, ruleMap), "plain, sick");
    var (ruleTotalMap, ruleTotalMgr, ruleTotalComp) = OrderMap(game, [SickCow("plain", 1f), SickCow("sick", 9f, sick: true)], [new AutoSlaughterConfig { animal = cow, maxTotal = 1 }]);
    BucketRules(ruleTotalComp.settings, oneRule: false);
    Check($"build order | the setting {(on ? "on" : "off")}: in the total the next matched rules order the animals of one rank the same way — before the age",
        List(ruleTotalMgr, ruleTotalComp.settings, ruleTotalMap), "plain");
}

// The signals order the animals of one rank and one set of matches only while the setting is on: in a bucket behind the
// rules (the smaller signal first; off — the bucket's own direction, the youngest), in the total (the smaller signal first;
// off — the oldest). The ages are set against the signals.
ServiceRegistry.Add<IPawnSlaughterSignals>(new LabelSignals());

foreach (var on in new[] { true, false })
{
    ASMMod.Settings = new ASMSettings { useSlaughterSignals = on };
    var (signalMap, signalMgr, signalComp) = OrderMap(game, [SickCow("bad", 9f), SickCow("good", 1f)], [Config(cow, females: 0)]);
    BucketRules(signalComp.settings, oneRule: true);
    Check($"build order | the setting {(on ? "on" : "off")}: in a bucket the signals order the animals of one rank and one set of matches — or are skipped for the bucket's own direction",
        List(signalMgr, signalComp.settings, signalMap), on ? "bad, good" : "good, bad");
    var (signalTotalMap, signalTotalMgr, signalTotalComp) = OrderMap(game, [SickCow("bad", 1f), SickCow("good", 9f)], [new AutoSlaughterConfig { animal = cow, maxTotal = 1 }]);
    BucketRules(signalTotalComp.settings, oneRule: true);
    Check($"build order | the setting {(on ? "on" : "off")}: in the total the signals order the animals of one rank and one set of matches — or are skipped for the age",
        List(signalTotalMgr, signalTotalComp.settings, signalTotalMap), on ? "bad" : "good");
}

ASMMod.Settings = modSettingsBefore;

Console.WriteLine("Rule: Переключатель / Заголовки групп / По видам / По ресурсам / По модам — SlaughterGroupingHelper");
var grouping = mod.GetType("ASM.SlaughterGroupingHelper");
var getModeLabel = grouping?.GetMethod("GetModeLabel", PublicStatic);
var isDragon = grouping?.GetMethod("IsDragon", PublicStatic);
var isBird = grouping?.GetMethod("IsBird", PublicStatic);
var hasBodyResourceComp = grouping?.GetMethod("HasBodyResourceComp", PublicStatic);
var hasGatherableResource = grouping?.GetMethod("HasGatherableResource", PublicStatic);
var isTrainable = grouping?.GetMethod("IsTrainable", PublicStatic);
var getGroup = grouping?.GetMethod("GetGroup", PublicStatic);
var getGroups = grouping?.GetMethod("GetGroups", PublicStatic);
var getGroupLabel = grouping?.GetMethod("GetGroupLabel", PublicStatic);
var getContentHeight = grouping?.GetMethod("GetContentHeight", PublicStatic);
var setGroupingMode = grouping?.GetMethod("SetMode", PublicStatic);

object? CallGroup(MethodInfo? method, params object?[] args)
{
    if (method == null)
    {
        return "helper missing";
    }

    try
    {
        return method.Invoke(null, args);
    }
    catch (TargetInvocationException ex)
    {
        return ex.InnerException?.Message ?? ex.Message;
    }
}

string GroupOf(SlaughterGroupingMode mode, ThingDef? def) => CallGroup(getGroup, mode, def)?.ToString() ?? "null";
List<(string Label, List<AutoSlaughterConfig> Rows)>? GroupsOf(SlaughterGroupingMode mode, List<AutoSlaughterConfig> ordered, IReadOnlyList<ModContentPack>? mods) =>
    CallGroup(getGroups, mode, ordered, mods) as List<(string Label, List<AutoSlaughterConfig> Rows)>;
string DescribeGroups(List<(string Label, List<AutoSlaughterConfig> Rows)>? groups) =>
    groups == null ? "null" : string.Join(" | ", groups.Select(g => $"{g.Label}:[{string.Join(",", g.Rows.Select(r => r.animal.defName))}]"));

var birdBody = new BodyDef { defName = "Bird", label = "bird" };
var beetleBody = new BodyDef { defName = "BeetleLike", label = "beetle" };
DefDatabase<BodyDef>.AllDefsListForReading.Add(birdBody);
DefDatabase<BodyDef>.AllDefsListForReading.Add(beetleBody);
var groupingSettingsBefore = ASMMod.Settings;

try
{
    Check("grouping | helper type is present", grouping != null, true);

    // Переключатель: labels of the four modes and safe fallback for an out-of-range value.
    Check("switcher | None label key", CallGroup(getModeLabel, SlaughterGroupingMode.None)?.ToString(), Key("GroupingModeNone"));
    Check("switcher | ByMod label key", CallGroup(getModeLabel, SlaughterGroupingMode.ByMod)?.ToString(), Key("GroupingModeMod"));
    Check("switcher | ByType label key", CallGroup(getModeLabel, SlaughterGroupingMode.ByType)?.ToString(), Key("GroupingModeType"));
    Check("switcher | ByResource label key", CallGroup(getModeLabel, SlaughterGroupingMode.ByResource)?.ToString(), Key("GroupingModeResource"));
    Check("switcher | out-of-range enum falls back to None label", CallGroup(getModeLabel, (SlaughterGroupingMode)99)?.ToString(), Key("GroupingModeNone"));

    var corePack = new ModContentPack { PackageId = "ludeon.rimworld", Name = "Core" };
    var odysseyPack = new ModContentPack { PackageId = "ludeon.rimworld.odyssey", Name = "Odyssey" };
    var ddPack = new ModContentPack { PackageId = "onyxae.dragonsdescent", Name = "Dragons Descent" };
    var voidPack = new ModContentPack { PackageId = "ravvy.DD.Void.Addon", Name = "Void Dwellers" };
    var strangerPack = new ModContentPack { PackageId = "some.other.animals", Name = "Other Animals" };

    ThingDef GroupKind(string name, ModContentPack? pack, BodyDef? body = null, bool insect = false, TrainabilityDef? trainability = null, params CompProperties[] comps) => new()
    {
        defName = name,
        label = name.ToLowerInvariant(),
        modContentPack = pack,
        race = new RaceProperties { body = body, Insect = insect, trainability = trainability },
        comps = [.. comps],
    };

    var milkComp = new CompProperties_Milkable { compClass = typeof(MilkableComp) };
    var woolComp = new CompProperties_Shearable { compClass = typeof(ShearableComp) };
    var eggComp = new CompProperties_EggLayer { compClass = typeof(CompEggLayer) };
    var scaleComp = new CompProperties { compClass = typeof(ScaleComp) };

    var chicken = GroupKind("Chicken", corePack, birdBody, false, TrainabilityDefOf.None, eggComp);
    var dragon = GroupKind("Dragon", ddPack, new BodyDef { defName = "DragonBody", label = "dragon" }, false, TrainabilityDefOf.Advanced, scaleComp);
    var drake = GroupKind("Drake", ddPack, new BodyDef { defName = "DrakeBody", label = "drake" }, false, TrainabilityDefOf.None, eggComp);
    var talbuk = GroupKind("Talbuk", ddPack, new BodyDef { defName = "HoovedBody", label = "hooved" }, false, TrainabilityDefOf.None);
    var upperDragon = GroupKind("UpperDragon", new ModContentPack { PackageId = "ONYXAE.DRAGONSDESCENT", Name = "DD Upper" });
    var voidKind = GroupKind("VoidDrake", voidPack);
    var emptyPkgKind = GroupKind("EmptyPkg", new ModContentPack { PackageId = "", Name = "" });
    var nullPkgIdKind = GroupKind("NullPkgId", new ModContentPack { PackageId = null, Name = "Unknown" });
    var megascarab = GroupKind("Megascarab", corePack, beetleBody, true, TrainabilityDefOf.None);
    var locust = GroupKind("Locust", odysseyPack, beetleBody, false, TrainabilityDefOf.None);
    var milkCow = GroupKind("Cow", corePack, null, false, TrainabilityDefOf.None, milkComp);
    var sheep = GroupKind("Sheep", corePack, null, false, TrainabilityDefOf.None, woolComp);
    var cobra = GroupKind("Cobra", corePack, null, false, TrainabilityDefOf.None, eggComp);
    var muffalo = GroupKind("Muffalo", corePack, null, false, TrainabilityDefOf.Intermediate, milkComp, woolComp);
    var dog = GroupKind("Dog", corePack, null, false, TrainabilityDefOf.Intermediate);
    var rat = GroupKind("Rat", corePack, null, false, TrainabilityDefOf.None);
    var cat = GroupKind("Cat", corePack, null, false, TrainabilityDefOf.None);
    var nullTrain = GroupKind("NullTrain", corePack, null, false, null);
    var scaleKind = GroupKind("ScaleLizard", strangerPack, null, false, TrainabilityDefOf.None, scaleComp);
    var multiAll = GroupKind("AllAtOnce", ddPack, birdBody, true, TrainabilityDefOf.Advanced, milkComp, woolComp, eggComp, scaleComp);
    var insectBird = GroupKind("InsectBird", corePack, birdBody, true, TrainabilityDefOf.Intermediate, milkComp);
    var noRaceDef = new ThingDef { defName = "NoRace", modContentPack = corePack, race = null! };
    var noPackKind = GroupKind("NoPackKind", null);
    var nullCompsKind = new ThingDef { defName = "NullComps", modContentPack = corePack, race = new RaceProperties(), comps = null! };

    // Direct null-safety of helper predicates.
    Check("helper | IsDragon(null) is false and does not throw", CallGroup(isDragon, (object?)null), false);
    Check("helper | IsDragon with empty PackageId is false", CallGroup(isDragon, emptyPkgKind), false);
    Check("helper | IsDragon with null PackageId is false", CallGroup(isDragon, nullPkgIdKind), false);
    Check("helper | IsBird(null) is false and does not throw", CallGroup(isBird, (object?)null), false);
    Check("helper | HasBodyResourceComp(null) is false and does not throw", CallGroup(hasBodyResourceComp, (object?)null), false);
    Check("helper | HasBodyResourceComp(null comps) is false and does not throw", CallGroup(hasBodyResourceComp, nullCompsKind), false);
    Check("helper | HasGatherableResource(null) is false and does not throw", CallGroup(hasGatherableResource, (object?)null), false);
    Check("helper | IsTrainable(null) is false and does not throw", CallGroup(isTrainable, (object?)null), false);

    // По видам: priority chain Dragons -> Insects -> Birds -> Gatherable -> Trainable -> Other.
    Check("by type | chicken (Bird body, egg layer, None) -> Birds", GroupOf(SlaughterGroupingMode.ByType, chicken), Key("GroupBirds"));
    Check("by type | dragon (DD, scales, Advanced) -> Dragons", GroupOf(SlaughterGroupingMode.ByType, dragon), Key("GroupDragons"));
    Check("by type | drake (DD, egg layer) -> Dragons", GroupOf(SlaughterGroupingMode.ByType, drake), Key("GroupDragons"));
    Check("by type | talbuk (DD) -> Dragons", GroupOf(SlaughterGroupingMode.ByType, talbuk), Key("GroupDragons"));
    Check("by type | uppercase DD PackageId -> Dragons (case-insensitive)", GroupOf(SlaughterGroupingMode.ByType, upperDragon), Key("GroupDragons"));
    Check("by type | Void Dwellers addon -> Dragons", GroupOf(SlaughterGroupingMode.ByType, voidKind), Key("GroupDragons"));
    Check("by type | megascarab (Insect = true) -> Insects", GroupOf(SlaughterGroupingMode.ByType, megascarab), Key("GroupInsects"));
    Check("by type | Odyssey locust (beetle body, Insect = false) -> Other", GroupOf(SlaughterGroupingMode.ByType, locust), Key("GroupOther"));
    Check("by type | cow (milkable) -> Gatherable", GroupOf(SlaughterGroupingMode.ByType, milkCow), Key("GroupGatherable"));
    Check("by type | cobra (egg layer, None) -> Gatherable", GroupOf(SlaughterGroupingMode.ByType, cobra), Key("GroupGatherable"));
    Check("by type | muffalo (milk + wool + Intermediate) -> Gatherable", GroupOf(SlaughterGroupingMode.ByType, muffalo), Key("GroupGatherable"));
    Check("by type | dog (Intermediate) -> Trainable", GroupOf(SlaughterGroupingMode.ByType, dog), Key("GroupTrainable"));
    Check("by type | rat (None) -> Other", GroupOf(SlaughterGroupingMode.ByType, rat), Key("GroupOther"));
    Check("by type | cat (None) -> Other", GroupOf(SlaughterGroupingMode.ByType, cat), Key("GroupOther"));
    Check("by type | null trainability -> Other", GroupOf(SlaughterGroupingMode.ByType, nullTrain), Key("GroupOther"));
    Check("by type | ScaleComp inheritor -> Gatherable", GroupOf(SlaughterGroupingMode.ByType, scaleKind), Key("GroupGatherable"));
    Check("by type | null def -> Other", GroupOf(SlaughterGroupingMode.ByType, null), Key("GroupOther"));
    Check("by type | null race -> Other", GroupOf(SlaughterGroupingMode.ByType, noRaceDef), Key("GroupOther"));
    Check("by type | priority: dragon beats insect/bird/resource/trainable", GroupOf(SlaughterGroupingMode.ByType, multiAll), Key("GroupDragons"));
    Check("by type | priority: insect beats bird/resource/trainable", GroupOf(SlaughterGroupingMode.ByType, insectBird), Key("GroupInsects"));

    // По ресурсам: Milk -> Wool -> Eggs -> OtherResources -> Other.
    Check("by resource | cow (milkable) -> Milk", GroupOf(SlaughterGroupingMode.ByResource, milkCow), Key("GroupMilk"));
    Check("by resource | sheep (shearable) -> Wool", GroupOf(SlaughterGroupingMode.ByResource, sheep), Key("GroupWool"));
    Check("by resource | muffalo (milk + wool) -> Milk (first in order)", GroupOf(SlaughterGroupingMode.ByResource, muffalo), Key("GroupMilk"));
    Check("by resource | chicken (egg layer) -> Eggs", GroupOf(SlaughterGroupingMode.ByResource, chicken), Key("GroupEggs"));
    Check("by resource | cobra (egg layer) -> Eggs", GroupOf(SlaughterGroupingMode.ByResource, cobra), Key("GroupEggs"));
    Check("by resource | drake (egg layer) -> Eggs", GroupOf(SlaughterGroupingMode.ByResource, drake), Key("GroupEggs"));
    Check("by resource | ScaleComp inheritor -> Other body resources", GroupOf(SlaughterGroupingMode.ByResource, scaleKind), Key("GroupOtherResources"));
    Check("by resource | megascarab (no body resource) -> Other", GroupOf(SlaughterGroupingMode.ByResource, megascarab), Key("GroupOther"));
    Check("by resource | dog (no body resource) -> Other", GroupOf(SlaughterGroupingMode.ByResource, dog), Key("GroupOther"));
    Check("by resource | rat (no body resource) -> Other", GroupOf(SlaughterGroupingMode.ByResource, rat), Key("GroupOther"));
    Check("by resource | null def -> Other", GroupOf(SlaughterGroupingMode.ByResource, null), Key("GroupOther"));
    Check("by resource | null comps -> Other", GroupOf(SlaughterGroupingMode.ByResource, nullCompsKind), Key("GroupOther"));

    // По модам and None mode lookups.
    Check("by mod | Core kind -> Core", GroupOf(SlaughterGroupingMode.ByMod, milkCow), "Core");
    Check("by mod | Dragons Descent kind -> Dragons Descent", GroupOf(SlaughterGroupingMode.ByMod, dragon), "Dragons Descent");
    Check("by mod | null modContentPack -> Other", GroupOf(SlaughterGroupingMode.ByMod, noPackKind), Key("GroupOther"));
    Check("by mod | empty mod name -> Other", GroupOf(SlaughterGroupingMode.ByMod, emptyPkgKind), Key("GroupOther"));
    Check("by mod | null def -> Other", GroupOf(SlaughterGroupingMode.ByMod, null), Key("GroupOther"));
    Check("no groups | None mode returns empty group string", GroupOf(SlaughterGroupingMode.None, milkCow), "");

    // Group partitioning and row order preservation.
    var (grpMap, _, _) = ReadMap(game, [Config(dragon), Config(milkCow)]);
    grpMap.mapPawns.SpawnedColonyAnimals.Clear();
    grpMap.mapPawns.SpawnedColonyAnimals.Add(Animal(dragon, "D1"));
    grpMap.mapPawns.SpawnedColonyAnimals.Add(Animal(milkCow, "C1"));
    var alpacaMilk = GroupKind("Alpaca", corePack, null, false, TrainabilityDefOf.None, milkComp);
    var yakMilk = GroupKind("Yak", corePack, null, false, TrainabilityDefOf.None, milkComp);
    var ddAbsent = GroupKind("Wyvern", ddPack, null, false, TrainabilityDefOf.None, scaleComp);
    var odAbsent = GroupKind("LocustB", odysseyPack, beetleBody, false);

    // Running mods order: [Core, Odyssey, Dragons Descent]; input lists DD first, then Odyssey, then Core, then strangers/no-pack.
    var runningMods = new List<ModContentPack> { corePack, odysseyPack, ddPack };
    var modOrdered = Ask(getOrderedConfigs, grpMap, new List<AutoSlaughterConfig>
    {
        Config(ddAbsent), Config(dragon),
        Config(locust), Config(odAbsent),
        Config(yakMilk), Config(milkCow), Config(alpacaMilk),
        Config(noPackKind), Config(scaleKind),
        new(),
    }) as List<AutoSlaughterConfig> ?? [];
    var modSnapshot = Kinds(modOrdered);

    Check("groups | ByMod orders groups by runningMods (not first-seen) and puts null/foreign packs in Other last",
        DescribeGroups(GroupsOf(SlaughterGroupingMode.ByMod, modOrdered, runningMods)),
        $"Core:[Cow,Alpaca,Yak] | Odyssey:[Locust,LocustB] | Dragons Descent:[Dragon,Wyvern] | {Key("GroupOther")}:[NoPackKind,ScaleLizard]");
    Check("groups | ByMod with null runningMods puts all in Other",
        DescribeGroups(GroupsOf(SlaughterGroupingMode.ByMod, modOrdered, null)),
        $"{Key("GroupOther")}:[Cow,Dragon,Alpaca,Locust,LocustB,NoPackKind,ScaleLizard,Wyvern,Yak]");

    var typeOrderedNoBirds = Ask(getOrderedConfigs, grpMap, new List<AutoSlaughterConfig>
    {
        Config(rat), Config(dog), Config(cobra), Config(milkCow), Config(locust), Config(megascarab), Config(talbuk), Config(dragon), new(),
    }) as List<AutoSlaughterConfig> ?? [];
    Check("groups | ByType keeps category order and omits empty groups (no Birds)",
        DescribeGroups(GroupsOf(SlaughterGroupingMode.ByType, typeOrderedNoBirds, runningMods)),
        $"{Key("GroupDragons")}:[Dragon,Talbuk] | {Key("GroupInsects")}:[Megascarab] | {Key("GroupGatherable")}:[Cow,Cobra] | {Key("GroupTrainable")}:[Dog] | {Key("GroupOther")}:[Locust,Rat]");

    var typeOrderedWithBird = Ask(getOrderedConfigs, grpMap, new List<AutoSlaughterConfig>
    {
        Config(rat), Config(chicken), Config(dog), Config(milkCow), Config(megascarab), Config(dragon),
    }) as List<AutoSlaughterConfig> ?? [];
    Check("groups | ByType includes Birds between Insects and Gatherable",
        DescribeGroups(GroupsOf(SlaughterGroupingMode.ByType, typeOrderedWithBird, runningMods)),
        $"{Key("GroupDragons")}:[Dragon] | {Key("GroupInsects")}:[Megascarab] | {Key("GroupBirds")}:[Chicken] | {Key("GroupGatherable")}:[Cow] | {Key("GroupTrainable")}:[Dog] | {Key("GroupOther")}:[Rat]");

    var resOrdered = Ask(getOrderedConfigs, grpMap, new List<AutoSlaughterConfig>
    {
        Config(rat), Config(dog), Config(scaleKind), Config(drake), Config(cobra), Config(sheep), Config(muffalo), Config(milkCow),
    }) as List<AutoSlaughterConfig> ?? [];
    Check("groups | ByResource keeps Milk -> Wool -> Eggs -> OtherResources -> Other order",
        DescribeGroups(GroupsOf(SlaughterGroupingMode.ByResource, resOrdered, runningMods)),
        $"{Key("GroupMilk")}:[Cow,Muffalo] | {Key("GroupWool")}:[Sheep] | {Key("GroupEggs")}:[Cobra,Drake] | {Key("GroupOtherResources")}:[ScaleLizard] | {Key("GroupOther")}:[Dog,Rat]");

    var noneGroups = GroupsOf(SlaughterGroupingMode.None, modOrdered, runningMods);
    Check("groups | None produces one group with empty label matching GetOrderedConfigs",
        DescribeGroups(noneGroups),
        ":[Cow,Dragon,Alpaca,Locust,LocustB,NoPackKind,ScaleLizard,Wyvern,Yak]");
    Check("groups | input list is left unchanged", Kinds(modOrdered), modSnapshot);

    // Empty input produces no groups in any mode.
    Check("groups | empty list -> 0 groups (None)", GroupsOf(SlaughterGroupingMode.None, [], runningMods)?.Count, 0);
    Check("groups | empty list -> 0 groups (ByMod)", GroupsOf(SlaughterGroupingMode.ByMod, [], runningMods)?.Count, 0);
    Check("groups | empty list -> 0 groups (ByType)", GroupsOf(SlaughterGroupingMode.ByType, [], runningMods)?.Count, 0);
    Check("groups | empty list -> 0 groups (ByResource)", GroupsOf(SlaughterGroupingMode.ByResource, [], runningMods)?.Count, 0);

    // Заголовки групп and content height.
    Check("group header | formats label and count", CallGroup(getGroupLabel, Key("GroupBirds"), 7), $"{Key("GroupBirds")} (7)");
    Check("group header | russian sample label and count", CallGroup(getGroupLabel, "Птицы", 7), "Птицы (7)");
    Check("content height | None mode matches header + gap + rows", CallGroup(getContentHeight, SlaughterGroupingMode.None, 4, 1), 174f);
    Check("content height | grouped mode adds GroupHeaderH + RowGap per group", CallGroup(getContentHeight, SlaughterGroupingMode.ByType, 4, 3), 255f);
    Check("content height | empty None table is header + gap", CallGroup(getContentHeight, SlaughterGroupingMode.None, 0, 0), 46f);

    // SetMode writes settings immediately.
    ASMMod.Settings = new ASMSettings();
    CallGroup(setGroupingMode, SlaughterGroupingMode.ByType);
    Check("set mode | updates ASMMod.Settings.slaughterGroupingMode to ByType", ASMMod.Settings.slaughterGroupingMode, SlaughterGroupingMode.ByType);
    Check("set mode | writes settings file immediately (Writes = 1)", ASMMod.Settings.Writes, 1);
    Check("set mode | Written holds slaughterGroupingMode = ByType", ASMMod.Settings.Written != null && Equals(ASMMod.Settings.Written["slaughterGroupingMode"], SlaughterGroupingMode.ByType), true);
    CallGroup(setGroupingMode, SlaughterGroupingMode.None);
    Check("set mode | setting back to None writes default (omitted from Written)", ASMMod.Settings.Written != null && !ASMMod.Settings.Written.ContainsKey("slaughterGroupingMode"), true);
}
finally
{
    ASMMod.Settings = groupingSettingsBefore;
    DefDatabase<BodyDef>.AllDefsListForReading.Remove(birdBody);
    DefDatabase<BodyDef>.AllDefsListForReading.Remove(beetleBody);
}

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

// A source of the signals of the harness: the value by the animal's label — «bad» gives -1, «good» +1, the others 0.
sealed class LabelSignals : IPawnSlaughterSignals
{
    public string Name => "label";

    public SlaughterMeasurement? Measurement => null;

    public float GetSignals(Pawn pawn) => pawn.LabelShort switch { "bad" => -1f, "good" => 1f, _ => 0f };
}

sealed class MilkableComp : CompHasGatherableBodyResource { }

sealed class ShearableComp : CompHasGatherableBodyResource { }

sealed class ScaleComp : CompHasGatherableBodyResource { }
