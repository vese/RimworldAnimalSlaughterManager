// The vanilla flag of the pregnant against the mod's table, run on the real mod assembly outside the game. Four rules of
// Specs/pregnant-slaughter.md. «Отступление к ванили»: a kind without a choice made in the table takes its mode from
// the vanilla flag — at any time, after any number of loads; the load of a map makes no choice of the flag. «Последнее
// изменение»: a choice in the table and the vanilla checkbox write the flag together, and the one changed last is the
// mode — the vanilla checkbox after the table's Defer gives Always or Never. «Старые сейвы»: the records a save of the
// version that adopted the flags at every load brought are dropped when the map is loaded — a kind whose mode this
// changes is named in a line of the log with its map, the records equal to their flags in one line —; a Defer stays a
// choice, and only what stayed counts for whether the mod's list stands in for the game's. «Переключатель меняет
// список»: the vanilla checkbox makes the mod's list stale.
// The game's assembly is a stand-in (asm-stub). The Harmony patches themselves run in the game alone; their steps are
// played by hand, as the decompiled source of the window goes (1.7; the members are the same in the ref assembly of
// 1.6): the checkbox of a row (Dialog_AutoSlaughter.DoAnimalRow) writes the kind's flag and recounts the window's
// columns — it does not tell the manager; the mod's patch of the window asks its helper (PregnantFlagHelper) whether a
// flag changed and tells the manager when one did; what the game runs after the manager's Notify_ConfigChanged is called
// as it is (Patch_AutoSlaughter_Notify.Notify_ConfigChanged.Postfix); the list is built by the engine as the component
// builds it (the component's own rebuild wants the mod's entry, which the stand-in has no base of). The helper is taken
// by its name: the build before the fix has none, and its run shows the engine as it was — red.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using ASM;
using RimWorld;
using Verse;

var mod = typeof(PregnantSlaughterSettings).Assembly;
var helper = mod.GetType("ASM.PregnantFlagHelper");
var getFlags = helper?.GetMethod("GetFlags", BindingFlags.Public | BindingFlags.Static);
var hasChange = helper?.GetMethod("HasChange", BindingFlags.Public | BindingFlags.Static);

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

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;
