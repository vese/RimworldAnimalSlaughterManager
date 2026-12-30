// The stock of a gravship flight — Specs/gravship-settings.md — on the real mod assembly outside the game, without the
// types of Odyssey: the mode in the mod's settings («Режим по умолчанию»), what the launch takes («Запас при взлёте»,
// «Запас — копия»), the table «mode × stock × a new or an existing map» of the landing («Посадка в режиме A», «…B»,
// «…C», «Нет запаса»), the stock in the save («Запас в сейве») and the mode switched in flight. The stock's copy is made
// by the game's own Scribe through a file of the temporary folder — the stand-in's saver and loader do the same.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Xml;
using ASM;
using Verse;

var failures = 0;
var checks = 0;

void Check(string name, bool actual, bool expected)
{
    checks++;

    if (actual != expected)
    {
        failures++;
    }

    Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: {(actual ? "yes" : "no")}{(actual == expected ? "" : $", expected {(expected ? "yes" : "no")}")}");
}

void Same(string name, string? actual, string? expected)
{
    checks++;

    if (actual != expected)
    {
        failures++;
    }

    var shown = actual == null || actual.Length <= 120 ? actual : actual[..120] + "…";

    Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: {shown}{(actual == expected ? "" : $", expected {(expected == null ? "null" : expected[..Math.Min(expected.Length, 120)])}")}");
}

void Count(string name, int actual, int expected)
{
    checks++;

    if (actual != expected)
    {
        failures++;
    }

    Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: {actual}{(actual == expected ? "" : $", expected {expected}")}");
}

const SlaughterPreference First = SlaughterPreference.OldestFirst;
const SlaughterPreference Last = SlaughterPreference.YoungestFirst;

// A kind with sexes and one without, both known to the def lookup: the dictionary of the kinds' settings is read by the
// def's name.
ThingDef cow = GenDefDatabase.Register(new ThingDef { defName = "Cow", label = "cow", race = new RaceProperties { hasGenders = true } });
ThingDef lumen = GenDefDatabase.Register(new ThingDef { defName = "Lumen", label = "lumen", race = new RaceProperties { hasGenders = false } });

GlobalSettings globals = null!;
Game game = null!;

// The stock of the current game — through the game's component, as the helper finds it.
GravshipSettingsStore Store() => game.GetComponent<ASM_GameComp>()!.gravshipSettings;

static string ModeName(GravshipSettingsMode mode) => mode switch
{
    GravshipSettingsMode.Carry => "A",
    GravshipSettingsMode.CarryToNewMap => "C",
    _ => "B",
};

// A map with the mod's component, initialized as a loaded map is.
Map NewMap()
{
    var map = new Map();
    map.components.Add(new ASM_MapComp(map));
    MapComponentUtility.FinalizeInit(map);
    return map;
}

void Fresh()
{
    globals = new GlobalSettings();
    game = new Game();
    Current.Game = game;
    ASMMod.Settings = new ASMSettings();
}

// The settings of a map set against their defaults in every part the stock is to carry: a direction of the kind's own,
// rules of the priority lists, a rule in each special list, the common direction and a mode of the pregnant.
SlaughterSettings Fill(SlaughterSettings settings)
{
    var kind = new KindSettings(globals);
    kind.preferenceSettings.Set(RuleBucket.AdultMale, Last);
    kind.prioritySettings.Add(RuleBucket.AdultMale, new BondPriorityRule { has = false });
    kind.prioritySettings.Add(RuleBucket.YoungFemale, new PregnancyPriorityRule());
    kind.specialRules.protectRules.Add([new ConditionProtectRule { condition = new BondCondition() }]);
    kind.specialRules.forceCullRules.Add([new ConditionCullRule { condition = new PregnancyCondition() }]);
    settings.kindSettings[cow] = kind;
    settings.pregnantSlaughter.Set(cow, PregnantSlaughterMode.Always);
    settings.globalSettings.preferenceSettings.Set(RuleBucket.AdultMale, Last);

    // …then read back once, as a played map's settings were: what a load mends — a rule's scope brought to the kind's
    // buckets — is mended in the source too, so its tree is what the stock's tree is to equal.
    var tree = ScribeTree.Save(settings.ExposeData);
    var played = new SlaughterSettings();
    ScribeTree.Load(tree, played.ExposeData);
    ScribeTree.PostLoadInit(played.ExposeData);
    return played;
}

// A launch map: its settings filled against their defaults and initialized, as a played map's are.
Map LaunchMap()
{
    var map = NewMap();
    map.GetComponent<ASM_MapComp>()!.settings = Fill(new SlaughterSettings());
    MapComponentUtility.FinalizeInit(map);
    return map;
}

// The settings as a save tree writes them — compared whole.
string Xml(SlaughterSettings? settings) => settings == null ? "null" : ScribeTree.Save(settings.ExposeData).OuterXml;

// One landing: a landing map with settings of their own, the stock as asked, the mode as asked.
(string Line, bool Replaced, bool SameObject, bool ContentOfStock, bool StockLeft, bool MapKnown, bool Dirty) Land(GravshipSettingsMode mode, bool withStock, bool existing, SlaughterSettings source)
{
    var landing = NewMap();
    var comp = landing.GetComponent<ASM_MapComp>()!;
    comp.dirty = false;
    var own = comp.settings;

    if (withStock)
    {
        Store().Capture(source);
    }
    else
    {
        Store().Clear();
    }

    var replaced = Store().Apply(landing, mode, existing);

    return ($"{ModeName(mode)}/{(withStock ? "stock" : "no stock")}/{(existing ? "existing" : "new")}", replaced,
        ReferenceEquals(comp.settings, own), Xml(comp.settings) == Xml(source), Store().HasStock, comp.settings.map == landing, comp.dirty);
}

Console.WriteLine("«Режим по умолчанию»: B — the settings stay with their map");
Fresh();
Same("a fresh settings: the mode is B", new ASMSettings().gravshipSettingsMode.ToString(), "StayWithMap");
var noField = new XmlDocument().CreateElement("SettingsBlock");
var settings = new ASMSettings();
ScribeTree.Load(noField, () => settings.ExposeData());
Same("a config without the field gravshipSettingsMode reads as B", settings.gravshipSettingsMode.ToString(), "StayWithMap");
foreach (var mode in Enum.GetValues<GravshipSettingsMode>())
{
    var document = new XmlDocument();
    var root = document.CreateElement("SettingsBlock");
    document.AppendChild(root);
    root.AppendChild(document.CreateElement("gravshipSettingsMode")).InnerText = mode.ToString();
    var read = new ASMSettings { gravshipSettingsMode = GravshipSettingsMode.Carry };
    ScribeTree.Load(root, () => read.ExposeData());
    Same($"a config with the field {mode} reads as the same mode", read.gravshipSettingsMode.ToString(), mode.ToString());
    var written = ScribeTree.Save(new ASMSettings { gravshipSettingsMode = mode }.ExposeData);
    Same($"…the settings {mode} write the field {mode} — B, the default, writes none", written["gravshipSettingsMode"]?.InnerText ?? "(not written)",
        mode == GravshipSettingsMode.StayWithMap ? "(not written)" : mode.ToString());
}

Console.WriteLine("«Запас при взлёте»: the launch map's settings, in every mode");
Fresh();
var launch = LaunchMap();
var source = launch.GetComponent<ASM_MapComp>()!.settings;
var sourceXml = Xml(source);
Check("…the source is set against its defaults", sourceXml != Xml(new SlaughterSettings()), true);
var version = SettingsChangeTracker.Version;
string? stockXml = null;

foreach (var mode in Enum.GetValues<GravshipSettingsMode>())
{
    ASMMod.Settings.gravshipSettingsMode = mode;
    GravshipSettingsHelper.CaptureFrom(launch);
    Check($"…the stock is taken in mode {ModeName(mode)}", Store().HasStock && Xml(Store().stock) == sourceXml, true);

    if (stockXml == null)
    {
        stockXml = Xml(Store().stock);
    }
    else
    {
        Same($"…and in mode {ModeName(mode)} it is what it was in the mode before", Xml(Store().stock), stockXml);
    }
}

Check("…the launch map's settings are the same object as before", ReferenceEquals(launch.GetComponent<ASM_MapComp>()!.settings, source), true);
Count("…the taking reports nothing to the change tracker", SettingsChangeTracker.Version - version, 0);
Check("…Scribe is left inactive after the taking", Scribe.mode == LoadSaveMode.Inactive, true);
GravshipSettingsHelper.CaptureFrom(new Map());
Check("…a launch map without the mod's component: no stock, no fault", Store().HasStock, false);
GravshipSettingsHelper.CaptureFrom(null);
Check("…no launch map at all: no stock, no fault", Store().HasStock, false);
GravshipSettingsHelper.CaptureFrom(launch);
Store().Capture(Fill(new SlaughterSettings()));
GravshipSettingsHelper.CaptureFrom(launch);
Same("…a new launch replaces the stock of the one before", Xml(Store().stock), sourceXml);
var before = Store().stock;
var noGame = Current.Game;
Current.Game = null;
Check("…outside a game there is no stock, and taking and giving are no fault", GravshipSettingsHelper.Stock == null && TakeAndGive(), true);
Current.Game = noGame;

bool TakeAndGive()
{
    GravshipSettingsHelper.CaptureFrom(launch);
    GravshipSettingsHelper.ApplyTo(new Map(), false);
    return ReferenceEquals(game.GetComponent<ASM_GameComp>()!.gravshipSettings.stock, before);
}

Console.WriteLine("«Запас — копия»: another object, knowing no map");
Fresh();
launch = LaunchMap();
source = launch.GetComponent<ASM_MapComp>()!.settings;
GravshipSettingsHelper.CaptureFrom(launch);
var stock = Store().stock!;
Check("…the stock is another object than the launch map's settings", !ReferenceEquals(stock, source), true);
Check("…and another in every part: the kinds, the pregnant modes, the globals",
    !ReferenceEquals(stock.kindSettings[cow], source.kindSettings[cow]) && !ReferenceEquals(stock.pregnantSlaughter, source.pregnantSlaughter) && !ReferenceEquals(stock.globalSettings, source.globalSettings), true);
Check("…the stock knows no map", stock.map == null, true);
var takenXml = Xml(stock);
source.globalSettings.preferenceSettings.Set(RuleBucket.AdultMale, First);
Check("…a change of the launch map's settings after the launch does not reach the stock", Xml(stock) == takenXml, true);
source.HandDownMap();
Check("…nor does the launch map's settings handing their map down", stock.map == null && stock.globalSettings.preferenceSettings.map == null, true);
Check("…the launch map's settings keep their map", source.map == launch, true);

Console.WriteLine("the copy is read as a load reads: the post-load pass comes to its root too, as to a loaded map's settings");
Fresh();
launch = LaunchMap();
GravshipSettingsHelper.CaptureFrom(launch);
Check("…the stock's root went through the post-load pass", Scribe.loader.initer.Run.Contains(Store().stock), true);

Console.WriteLine("the launch in the game's order: the engine is off its map before the game's method returns (GravshipUtility.GenerateGravship despawns it)");
Fresh();
launch = LaunchMap();
source = launch.GetComponent<ASM_MapComp>()!.settings;
var launchTree = Xml(source);
var engine = new EngineOn(launch);
GravshipSettingsHelper.TakeStock(engine.Map);
Check("…the stock is taken before the game's method, while the engine stands on its map", Store().HasStock && Xml(Store().stock!) == launchTree, true);
engine.DeSpawn();
Check("…the game's method takes the engine off its map", engine.Map == null, true);
GravshipSettingsHelper.CaptureFrom(engine.Map);
Check("…the map of an engine off its map gives nothing — why the stock is taken before the method", !Store().HasStock, true);
GravshipSettingsHelper.TakeStock(launch);
GravshipSettingsHelper.KeepOrDropStock(true);
Check("…the method returned a ship: the stock stays for the landing", Store().HasStock, true);
var landed = NewMap();
var landedComp = landed.GetComponent<ASM_MapComp>()!;
var landedOwn = landedComp.settings;
ASMMod.Settings.gravshipSettingsMode = GravshipSettingsMode.Carry;
GravshipSettingsHelper.ApplyTo(landed, false);
Check("…and the landing in A replaces the landing map's settings with it", !ReferenceEquals(landedComp.settings, landedOwn) && Xml(landedComp.settings) == launchTree, true);
GravshipSettingsHelper.TakeStock(launch);
GravshipSettingsHelper.KeepOrDropStock(false);
Check("the method returned no ship: the stock taken before it is dropped", !Store().HasStock, true);
GravshipSettingsHelper.TakeStock(launch);
GravshipSettingsHelper.DropStock();
Check("the making of the ship broke: the stock taken before it is dropped", !Store().HasStock, true);

Console.WriteLine("the stock stays only behind the postfix that saw the ship: whatever became of the game's method after the prefix, the finalizer drops the stock the prefix took unless the postfix kept it");
GravshipSettingsHelper.TakeStock(launch);
GravshipSettingsHelper.DropStock();
Check("…another patch's prefix skipped the game's method after ours (its postfix saw no ship): the stock is dropped", !Store().HasStock, true);
GravshipSettingsHelper.TakeStock(launch);
GravshipSettingsHelper.DropStock();
Check("…the body threw (no postfix ran): the stock is dropped", !Store().HasStock, true);
GravshipSettingsHelper.TakeStock(launch);
GravshipSettingsHelper.KeepOrDropStock(false);
GravshipSettingsHelper.DropStock();
Check("…no ship, the postfix ran and dropped it, then the finalizer: no stock", !Store().HasStock, true);
GravshipSettingsHelper.TakeStock(launch);
GravshipSettingsHelper.KeepOrDropStock(true);
GravshipSettingsHelper.DropStock();
Check("…the ship is there, the postfix kept it, then the finalizer: the stock stays for the landing", Store().HasStock && Xml(Store().stock!) == launchTree, true);

Console.WriteLine("the landing: mode × stock × a new or an existing map");
Fresh();
source = Fill(new SlaughterSettings());

foreach (var mode in Enum.GetValues<GravshipSettingsMode>())
{
    foreach (var withStock in new[] { true, false })
    {
        foreach (var existing in new[] { false, true })
        {
            var landing = Land(mode, withStock, existing, source);
            var replace = withStock && (mode == GravshipSettingsMode.Carry || (mode == GravshipSettingsMode.CarryToNewMap && !existing));
            Same($"{landing.Line}: replaced", landing.Replaced.ToString(), replace.ToString());
            Same("…the landing map's settings are the same object as before", landing.SameObject.ToString(), (!replace).ToString());
            Same("…they hold what the stock held", landing.ContentOfStock.ToString(), replace.ToString());
            Same("…the stock is spent", landing.StockLeft.ToString(), "False");
            Same("…the settings know their map", landing.MapKnown.ToString(), "True");
            Same("…the list is marked stale exactly when replaced", landing.Dirty.ToString(), replace.ToString());
        }
    }
}

Console.WriteLine("«Посадка в режиме A»: replaced on a new map and on an existing one");
Fresh();
launch = LaunchMap();
source = launch.GetComponent<ASM_MapComp>()!.settings;
var launchXml = Xml(source);
GravshipSettingsHelper.CaptureFrom(launch);
Check("…a new map: replaced", Land(GravshipSettingsMode.Carry, true, false, source).Replaced, true);
Check("…an existing map: replaced", Land(GravshipSettingsMode.Carry, true, true, source).Replaced, true);
Same("…the launch map's settings are as they were", Xml(launch.GetComponent<ASM_MapComp>()!.settings), launchXml);
GravshipSettingsHelper.CaptureFrom(launch);
var taken = Store().stock;
var landingMap = NewMap();
var landingComp = landingMap.GetComponent<ASM_MapComp>()!;
Check("…the landing map gets the very object of the stock", Store().Apply(landingMap, GravshipSettingsMode.Carry, true) && ReferenceEquals(landingComp.settings, taken), true);
Same("…holding what the launch map had", Xml(landingComp.settings), launchXml);
Check("…the map's own lists are marked stale", landingComp.dirty, true);
GravshipSettingsHelper.CaptureFrom(launch);
landingMap = NewMap();
landingMap.autoSlaughterManager.configs.Add(new AutoSlaughterConfig { animal = cow, allowSlaughterPregnant = true });
landingComp = landingMap.GetComponent<ASM_MapComp>()!;
var tracker = SettingsChangeTracker.Version;
Store().Apply(landingMap, GravshipSettingsMode.Carry, false);
Check("…initialized as a loaded map: the record that only repeats the brought flag is dropped, the map known to the rest", landingComp.settings.pregnantSlaughter.pregnantModes.Count == 0 && landingComp.settings.map == landingMap, true);
Count("…the change tracker is not told: one map changed", SettingsChangeTracker.Version - tracker, 0);

Console.WriteLine("«Посадка в режиме B»: not replaced on any map");
Fresh();
source = Fill(new SlaughterSettings());
ASMMod.Settings.gravshipSettingsMode = GravshipSettingsMode.StayWithMap;

foreach (var existing in new[] { false, true })
{
    var landing = Land(GravshipSettingsMode.StayWithMap, true, existing, source);
    Check($"…{(existing ? "an existing" : "a new")} map: the settings are not replaced", !landing.Replaced, true);
    Check("…and are the same object", landing.SameObject, true);
    Check("…the list is not marked", !landing.Dirty, true);
}

Console.WriteLine("«Посадка в режиме C»: a new map replaced, an existing one left");
Fresh();
source = Fill(new SlaughterSettings());
ASMMod.Settings.gravshipSettingsMode = GravshipSettingsMode.CarryToNewMap;
Check("…a new map: replaced", Land(GravshipSettingsMode.CarryToNewMap, true, false, source).Replaced, true);
var left = Land(GravshipSettingsMode.CarryToNewMap, true, true, source);
Check("…an existing map: not replaced, the same object", !left.Replaced && left.SameObject && !left.Dirty, true);

Console.WriteLine("«Нет запаса»: nothing changes in any mode; the next landing finds no stock either");
Fresh();
source = Fill(new SlaughterSettings());

foreach (var mode in Enum.GetValues<GravshipSettingsMode>())
{
    foreach (var existing in new[] { false, true })
    {
        var landing = Land(mode, false, existing, source);
        Check($"{landing.Line}: not replaced, the same object, not marked", !landing.Replaced && landing.SameObject && !landing.Dirty, true);
    }
}

Store().Capture(source);
var first = NewMap();
Check("a landing in A spends the stock", Store().Apply(first, GravshipSettingsMode.Carry, false) && !Store().HasStock, true);
var second = NewMap();
var secondOwn = second.GetComponent<ASM_MapComp>()!.settings;
Check("…the next landing finds no stock: not replaced, the same object", !Store().Apply(second, GravshipSettingsMode.Carry, false) && ReferenceEquals(second.GetComponent<ASM_MapComp>()!.settings, secondOwn), true);
Store().Capture(source);
Check("…a landing map without the mod's component: nothing replaced, the stock spent, no fault", !Store().Apply(new Map(), GravshipSettingsMode.Carry, false) && !Store().HasStock, true);

Console.WriteLine("«Запас в сейве»: the node of the game's component");
Fresh();
Store().Capture(Fill(new SlaughterSettings()));
var saved = ScribeTree.Save(() => game.GetComponent<ASM_GameComp>()!.ExposeData());
Check("…a component with a stock writes the node gravshipSettings", saved["gravshipSettings"] != null, true);
var held = Xml(Store().stock);
var readComp = new ASM_GameComp(new Game());
ScribeTree.Load(saved, () => readComp.ExposeData());
ScribeTree.PostLoadInit(() => readComp.ExposeData());
Check("…a fresh component reads it: a stock, knowing no map", readComp.gravshipSettings.HasStock && readComp.gravshipSettings.stock!.map == null, true);
Same("…holding what was taken", Xml(readComp.gravshipSettings.stock), held);
Fresh();
var savedEmpty = ScribeTree.Save(() => game.GetComponent<ASM_GameComp>()!.ExposeData());
Same("…a component without a stock writes the node as null", savedEmpty["gravshipSettings"]?.GetAttribute("IsNull") ?? "(no node)", "True");
readComp = new ASM_GameComp(new Game());
ScribeTree.Load(savedEmpty, () => readComp.ExposeData());
Check("…a save without a stock reads without a stock", readComp.gravshipSettings.HasStock, false);
var noNode = new XmlDocument();
readComp = new ASM_GameComp(new Game());
ScribeTree.Load(noNode.CreateElement("game"), () => readComp.ExposeData());
Check("…a save without the node reads without a stock and without a fault", readComp.gravshipSettings.HasStock, false);

Console.WriteLine("the mode switched in flight: taken in B, given in A");
Fresh();
launch = LaunchMap();
source = launch.GetComponent<ASM_MapComp>()!.settings;
ASMMod.Settings.gravshipSettingsMode = GravshipSettingsMode.StayWithMap;
GravshipSettingsHelper.CaptureFrom(launch);
ASMMod.Settings.gravshipSettingsMode = GravshipSettingsMode.Carry;
landingMap = NewMap();
landingComp = landingMap.GetComponent<ASM_MapComp>()!;
var landingOwn = landingComp.settings;
GravshipSettingsHelper.ApplyTo(landingMap, false);
Check("…the landing in A replaces the settings with what was taken in B", !ReferenceEquals(landingComp.settings, landingOwn) && Xml(landingComp.settings) == Xml(source), true);


// Rule: Запас — копия (gravship-settings.md) — the general priority list of a kind with its order set rides with the
// kind's settings into the stock and onto the landing map.
Console.WriteLine("the general priority list of a kind rides with the stock");
Fresh();
var orderedKind = new KindSettings(globals);
orderedKind.prioritySettings.Add(RuleBucket.AdultMale, new BondPriorityRule { has = false });
orderedKind.prioritySettings.Add(RuleBucket.YoungFemale, new PregnancyPriorityRule());
orderedKind.prioritySettings.general.Move(1, 0, orderedKind.prioritySettings, cow);
var orderedSettings = new SlaughterSettings();
orderedSettings.kindSettings[cow] = orderedKind;
var orderedTree = ScribeTree.Save(orderedSettings.ExposeData);
var orderedPlayed = new SlaughterSettings();
ScribeTree.Load(orderedTree, orderedPlayed.ExposeData);
ScribeTree.PostLoadInit(orderedPlayed.ExposeData);
var orderedLaunch = NewMap();
orderedLaunch.GetComponent<ASM_MapComp>()!.settings = orderedPlayed;
MapComponentUtility.FinalizeInit(orderedLaunch);
Check("Запас — копия | the source map: the order is set after its own load", orderedPlayed.GetKindSettings(cow).prioritySettings.HasGeneralOrder, true);
ASMMod.Settings.gravshipSettingsMode = GravshipSettingsMode.Carry;
GravshipSettingsHelper.CaptureFrom(orderedLaunch);
var orderedLanding = NewMap();
GravshipSettingsHelper.ApplyTo(orderedLanding, false);
var landedKind = orderedLanding.GetComponent<ASM_MapComp>()!.settings.GetKindSettings(cow);
Check("Запас — копия | the landing map: the same order and the flag, the rows on the kind's own rules",
    landedKind.prioritySettings.HasGeneralOrder && string.Join(",", landedKind.prioritySettings.general.GetDisplayOrder(landedKind.prioritySettings, cow).Select(e => e.rule.GetType().Name)) == "PregnancyPriorityRule,BondPriorityRule", true);
Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;
// The engine of the ship as far as the launch reaches it: it stands on a map until the game takes it off (Thing.Map
// is null after DeSpawn) — the harness's own stand-in, the game's Building_GravEngine being of no stand-in.
sealed class EngineOn(Map map)
{
    public Map? Map { get; private set; } = map;

    public void DeSpawn() => Map = null;
}
