// The map component across games, run on the real mod assembly outside the game. Two rules of Specs/slaughter-list.md.
// «Пересчёт по событиям», its part about a setting of the mod's: any change of the settings marks the list of every map
// of the current game stale. «Пометка — картам текущей игры»: the mark goes to the maps of the current game alone — not
// to the maps of a game that was left (another save, a new game, the main menu), not to a map the game removed — and
// the mod keeps the components of the current game's maps alone: the garbage collector takes every other with its map.
// The game's assembly is a stand-in with the members the component reaches (asm-stub/Game.cs). Its steps around a map
// are played by hand the way its decompiled source goes (1.6): the components are made by Map.ConstructComponents (a
// map being generated: MapGenerator.GenerateMap; a map being read: Map.ExposeData, where the components of the save are
// then read in their place); FinalizeInit comes to them when the map is read (Map.FinalizeLoading) or generated
// (MapGenerator.GenerateMap); a map the game removes gets MapRemoved (Game.DeinitAndRemoveMap); a game that is left
// gets nothing — Current.Game is only replaced. What is seen of the mod: the flag the patch of the list reads (dirty)
// and the tracker's subscribers (reflection). A game is played in a method of its own and hands the next one weak
// references alone: nothing of a game that was left may stay in the frames of this program, or the collector could not
// take it.
// Not here: the Harmony patches — the mark on spawn, on a faction change and on the vanilla config (Patch_Notify) and
// the list's rebuild on the mark (Patch_AutoSlaughter).
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using ASM;
using Verse;

Console.WriteLine("the first game: two maps are read from the save, one of them is then removed");
var first = Games.FirstGame();

Console.WriteLine("another save is loaded over it: the former game's maps get no MapRemoved");
var second = Games.AnotherSave(first);

Console.WriteLine("a new game is started over it");
var third = Games.NewGame(second);

Console.WriteLine("the main menu");
Games.MainMenu(third);

Console.WriteLine($"{Checks.Count} checks, {Checks.Failures} failures");
return Checks.Failures == 0 ? 0 : 1;

static class Checks
{
    public static int Count;
    public static int Failures;

    public static void That(string name, object? actual, object? expected)
    {
        Count++;
        var same = Equals(actual, expected);

        if (!same)
        {
            Failures++;
        }

        Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {Show(actual)}{(same ? "" : $", expected [{Show(expected)}]")}");
    }

    private static string Show(object? value) => value is null ? "null" : value.ToString()!.Replace("\r", "").Replace("\n", "\\n");
}

// What a game hands to the next one: weak references to what must be gone.
sealed class Behind
{
    public WeakReference<Map> Map = null!;
    public WeakReference<ASM_MapComp> Component = null!;
    public WeakReference<Map> RemovedMap = null!;
    public WeakReference<ASM_MapComp> Removed = null!;
    public WeakReference<ASM_MapComp> Dropped = null!;
}

static class Games
{
    // A map is read from the save (Game.LoadGame → Map.ExposeData): ConstructComponents makes its components, then the
    // components of the save are read in their place (Scribe_Collections.Look gives a new list) — the first ones are
    // dropped. Map.FinalizeLoading → FinalizeInit ends it. Returns the map and the component that was dropped.
    static (Map Map, WeakReference<ASM_MapComp> Dropped) ReadMap(Game game)
    {
        var map = new Map();
        var dropped = new WeakReference<ASM_MapComp>(new ASM_MapComp(map));
        map.components.Add(new ASM_MapComp(map));
        game.Maps.Add(map);
        MapComponentUtility.FinalizeInit(map);
        return (map, dropped);
    }

    // MapGenerator.GenerateMap: a new map, its components made (ConstructComponents), the map added to the game
    // (Game.AddMap), then Map.FinalizeInit.
    static Map GenerateMap(Game game)
    {
        var map = new Map();
        map.components.Add(new ASM_MapComp(map));
        game.Maps.Add(map);
        MapComponentUtility.FinalizeInit(map);
        return map;
    }

    // Game.DeinitAndRemoveMap: the map leaves the game's maps, then its components are told (MapComponentUtility.MapRemoved).
    static void RemoveMap(Game game, Map map)
    {
        game.Maps.Remove(map);
        MapComponentUtility.MapRemoved(map);
    }

    // Patch_AutoSlaughter built the lists: the marks are dropped.
    static void DropMarks()
    {
        foreach (var map in Current.Game!.Maps)
        {
            map.GetComponent<ASM_MapComp>()!.dirty = false;
        }
    }

    // The marks of the current game's maps, in the game's order.
    static string Marks() => string.Join(", ", Current.Game!.Maps.Select(map => map.GetComponent<ASM_MapComp>()!.dirty ? "marked" : "clean"));

    // A component that is held weakly: not marked — gone already counts, nothing that is gone can be marked.
    static bool Unmarked(WeakReference<ASM_MapComp> weak) => !weak.TryGetTarget(out var component) || !component.dirty;

    // The garbage collector is made to run; the weak reference then tells whether the object is still there.
    static bool Gone<T>(WeakReference<T> weak) where T : class
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        return !weak.TryGetTarget(out _);
    }

    // The tracker's subscribers: how many there are and how many of them are a component of a map.
    static string Subscribers()
    {
        var handlers = (typeof(SettingsChangeTracker).GetField("Changed", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(null) as Delegate)
            ?.GetInvocationList() ?? [];
        return $"{handlers.Length}, {handlers.Count(handler => handler.Target is ASM_MapComp)} of them a component";
    }

    static WeakReference<T> Weak<T>(T target) where T : class => new(target);

    // Everything up to the end of the first game; what must be gone afterwards is handed out weakly.
    static Behind PlayFirstGame()
    {
        var game = new Game();
        Current.Game = game;

        var (home, dropped) = ReadMap(game);
        var outpost = GenerateMap(game);
        var third = GenerateMap(game);

        // Rule: Пересчёт по событиям
        Console.WriteLine("a setting of the mod's changed (SettingsChangeTracker.Raise)");
        DropMarks();
        Checks.That("events | the lists are built: the marks are dropped", Marks(), "clean, clean, clean");
        SettingsChangeTracker.Raise();
        Checks.That("events | a setting of the mod's changed: the mark is back on every map of the game", Marks(), "marked, marked, marked");
        DropMarks();
        Checks.That("events | no event: the marks stay dropped", Marks(), "clean, clean, clean");

        // Rule: Пометка — картам текущей игры
        Console.WriteLine("the tracker's subscribers and a map the game removes");
        Checks.That("current game | three maps in the game: no subscriber of the tracker is a component of a map", Subscribers(), "1, 0 of them a component");
        RemoveMap(game, outpost);
        SettingsChangeTracker.Raise();
        Checks.That("current game | the game removed a map (MapRemoved): its component is not marked", Unmarked(Weak(outpost.GetComponent<ASM_MapComp>()!)), true);
        Checks.That("current game | the game removed a map: the maps that stayed are marked", Marks(), "marked, marked");
        DropMarks();

        return new Behind
        {
            Map = Weak(home),
            Component = Weak(home.GetComponent<ASM_MapComp>()!),
            RemovedMap = Weak(outpost),
            Removed = Weak(outpost.GetComponent<ASM_MapComp>()!),
            Dropped = dropped,
        };
    }

    internal static Behind FirstGame()
    {
        var behind = PlayFirstGame();

        Checks.That("current game | the component a read map dropped (the save's took its place) is gone while its game is on", Gone(behind.Dropped), true);
        Checks.That("current game | the map the game removed is gone with its component", Gone(behind.RemovedMap) && Gone(behind.Removed), true);
        Checks.That("current game | the maps that stayed are all there", !Gone(behind.Map) && !Gone(behind.Component), true);
        return behind;
    }

    // SavedGameLoaderNow.LoadGameFromSaveFileNow: Current.Game = new Game() — the maps of the former game get no
    // MapRemoved — then the new game's map is read.
    internal static Behind AnotherSave(Behind former)
    {
        var game = new Game();
        Current.Game = game;
        var map = ReadMap(game).Map;
        DropMarks();
        SettingsChangeTracker.Raise();

        Checks.That("current game | another save is loaded: the map of the former game is not marked", Unmarked(former.Component), true);
        Checks.That("current game | another save is loaded: the map of the new game is marked", Marks(), "marked");
        Checks.That("current game | after two games: still one subscriber, and it is not a component", Subscribers(), "1, 0 of them a component");
        var behind = new Behind { Map = Weak(map), Component = Weak(map.GetComponent<ASM_MapComp>()!) };

        // The game is left with its marks dropped: a mark on its map afterwards is the next game's doing.
        DropMarks();
        Checks.That("current game | the map of the former game is gone with its component", Gone(former.Map) && Gone(former.Component), true);
        Checks.That("current game | the map of the new game is there", !Gone(behind.Map) && !Gone(behind.Component), true);
        return behind;
    }

    // Page_SelectScenario makes the new Game, Game.StartGame → MapGenerator.GenerateMap makes the first map; the game
    // of the save that was on gets no MapRemoved.
    internal static Behind NewGame(Behind former)
    {
        var game = new Game();
        Current.Game = game;
        var map = GenerateMap(game);
        DropMarks();
        SettingsChangeTracker.Raise();

        Checks.That("current game | a new game is started: the map of the save that was on is not marked", Unmarked(former.Component), true);
        Checks.That("current game | a new game is started: the map of the new game is marked", Marks(), "marked");
        Checks.That("current game | after three games: still one subscriber, and it is not a component", Subscribers(), "1, 0 of them a component");
        var behind = new Behind { Map = Weak(map), Component = Weak(map.GetComponent<ASM_MapComp>()!) };

        // The game is left with its marks dropped: a mark on its map afterwards is the next game's doing.
        DropMarks();
        Checks.That("current game | the map of the save that was on is gone with its component", Gone(former.Map) && Gone(former.Component), true);
        Checks.That("current game | the map of the new game is there", !Gone(behind.Map) && !Gone(behind.Component), true);
        return behind;
    }

    // GenScene.GoToMainMenu: Current.Game = null. A change of the settings with no game on: nothing to mark, nothing
    // to trip over.
    internal static void MainMenu(Behind former)
    {
        Current.Game = null;
        var raised = true;

        try
        {
            SettingsChangeTracker.Raise();
        }
        catch (Exception exception)
        {
            raised = false;
            Console.WriteLine($"   {exception.GetType().Name}: {exception.Message}");
        }

        Checks.That("current game | the main menu: a change of the settings with no game on does not fail", raised, true);
        Checks.That("current game | the map of the last game is gone with its component", Gone(former.Map) && Gone(former.Component), true);
        Checks.That("current game | after the main menu: still one subscriber, and it is not a component", Subscribers(), "1, 0 of them a component");
    }
}
