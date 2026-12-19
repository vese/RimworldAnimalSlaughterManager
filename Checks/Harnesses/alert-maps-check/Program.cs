// The list behind the alert on rule problems and its text (Specs/validation-rules.md, «Спека 10: оповещение о проблемах —
// карты игры»), run on the real mod assembly outside the game. «Rule: Оповещение о проблемах на всех картах»: the list has a
// line whenever a kind of any map of the game has problems — the current map first when it has problems, the other maps in
// the game's order, the kinds of a map in the order of its settings, each with its number of problems across its buckets; with
// no current map the list is every map's in the game's order; a map without problems is not in it, nor a map without the mod's
// component. The text names each map with problems and its kinds under it, and names no map when the problems are the current
// map's alone. Read here: MapKindProblemsHelper — the alert itself (Alert_PriorityRuleProblems) is the game's: whether it is
// shown, the text as the player sees it, the switch to another map by a click and the window opened there are seen in the
// game alone. The game's assembly is a stand-in with the members the helper reaches (asm-stub/Slaughter.cs: Map.GetComponent).
// The map's name comes from a function, as the alert passes one: here it is the stand-in's own name of a map ("Map-<id>").
// Round 2 of the review (19.12.2026): «no current map» and «the world view» are different cases — in the world view the current
// map stays behind the planet — so the alert asks the helper's IsMapView (the game's «the world is selected» and the current map)
// before both its report and its click; and a repeated ask of the list allocates nothing (the invariant of the spec), measured by
// the thread's allocation counter on a warm buffer and a warm validation cache.
// The numbers are the validation's (Specs 1, 2 and 8): two same rules — both duplicates; a rule and its opposite — the
// opposite is exhausting; [Sick, Healthy, Sick] — the opposite is exhausting and the last sick one redundant: 2, 1 and 3.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...]
#pragma warning disable CS0612, CS0618
using ASM;
using Verse;

Console.WriteLine("a game of three maps: the problems are on two of them, the player is on the third");
var game = new Game();
var home = MapOf(game, 1, home: true);
var outpost = MapOf(game, 2);
var camp = MapOf(game, 3);

var zebra = Kind("Zebra");
var chicken = Kind("Chicken");
var pig = Kind("Pig");
var cow = Kind("Cow");
var antelope = Kind("Antelope");

Give(outpost, cow, GetSick(), GetSick());
// Zebra comes first in the settings and has no problem: it is not in the list, and the order is the settings'.
Give(camp, zebra, GetSick());
Give(camp, chicken, GetSick(), GetHealthy());
Give(camp, pig, GetSick(), GetHealthy(), GetSick());
Give(home, antelope, GetSick());

var buffer = new List<MapKindProblems>();
Console.WriteLine("the player is on the home map, which has no problems");
var lines = MapKindProblemsHelper.GetProblems(game.Maps, home, buffer);
Checks.That("active | a problem on another map: the list is not empty", lines > 0, true);
Checks.That("list | the maps with problems in the game's order, the kinds of a map in its settings' order, each with its number", Show(buffer), "Map-2: Cow (2) | Map-3: Chicken (1), Pig (3)");
Checks.That("list | the first line is the first map's first problem kind — where a click goes", GetFirstLine(buffer), "Map-2: Cow");
Checks.That("list | the line carries the settings of its own map", buffer.Count == 3 && buffer[0].Settings == outpost.GetComponent<ASM_MapComp>()!.settings && buffer[2].Settings == camp.GetComponent<ASM_MapComp>()!.settings, true);
Checks.That("text | each map with problems is named, its kinds under it", GetLines(MapKindProblemsHelper.GetExplanationLines(buffer, home, GetMapName)), "  Map-2:\n    Cow (2)\n  Map-3:\n    Chicken (1), Pig (3)\n");

Console.WriteLine("the player comes to the map with a problem: it goes first");
MapKindProblemsHelper.GetProblems(game.Maps, camp, buffer);
Checks.That("list | the current map with problems comes first, then the others in the game's order", Show(buffer), "Map-3: Chicken (1), Pig (3) | Map-2: Cow (2)");
Checks.That("list | the same buffer is filled again for another current map", buffer.Count, 3);
MapKindProblemsHelper.GetProblems(game.Maps, outpost, buffer);
Checks.That("list | on the outpost: its problem first, then the camp's", Show(buffer), "Map-2: Cow (2) | Map-3: Chicken (1), Pig (3)");
Checks.That("text | more than one map: the current one is named too", GetLines(MapKindProblemsHelper.GetExplanationLines(buffer, outpost, GetMapName)), "  Map-2:\n    Cow (2)\n  Map-3:\n    Chicken (1), Pig (3)\n");

Console.WriteLine("the home map gets a problem of its own: two same rules");
Give(home, antelope, GetSick());
MapKindProblemsHelper.GetProblems(game.Maps, home, buffer);
Checks.That("list | the home map goes first, the click stays on it", Show(buffer), "Map-1-PlayerHome: Antelope (2) | Map-2: Cow (2) | Map-3: Chicken (1), Pig (3)");

Console.WriteLine("the same kind with two same rules of another bucket");
var settings = home.GetComponent<ASM_MapComp>()!.settings.kindSettings[antelope].prioritySettings;
settings.Add(male: true, adult: false, GetSick());
settings.Add(male: true, adult: false, GetSick());
MapKindProblemsHelper.GetProblems(game.Maps, home, buffer);
Checks.That("list | the number counts every bucket of the kind", buffer[0].Count, 4);

Console.WriteLine("one more rule of the kind: the opposite of the two above it");
Give(home, antelope, GetHealthy());
MapKindProblemsHelper.GetProblems(game.Maps, home, buffer);
Checks.That("list | a change of the settings: the next ask reads it (the validation cache by the tracker's version)", Show(buffer), "Map-1-PlayerHome: Antelope (5) | Map-2: Cow (2) | Map-3: Chicken (1), Pig (3)");

Console.WriteLine("asked again, the buffer and the validation cache warm: the list allocates nothing");
MapKindProblemsHelper.GetProblems(game.Maps, home, buffer);
Checks.That("list | a repeated ask allocates nothing — five kinds with settings over three maps (CountProblems is a loop, not Sum)", GetAllocatedBytes(() => MapKindProblemsHelper.GetProblems(game.Maps, home, buffer)), 0L);

Console.WriteLine("no current map — no maps are left in the game; the world view is another case, its current map stays (IsMapView below)");
MapKindProblemsHelper.GetProblems(game.Maps, null, buffer);
Checks.That("list | no current map: every map with problems in the game's order", Show(buffer), "Map-1-PlayerHome: Antelope (5) | Map-2: Cow (2) | Map-3: Chicken (1), Pig (3)");
Checks.That("text | no current map: the maps are named", GetLines(MapKindProblemsHelper.GetExplanationLines(buffer, null, GetMapName)), "  Map-1-PlayerHome:\n    Antelope (5)\n  Map-2:\n    Cow (2)\n  Map-3:\n    Chicken (1), Pig (3)\n");

Console.WriteLine("the world view and no map at all are different cases: the alert is asked on a map alone");
Checks.That("ask | a current map and the world not selected: the alert is asked", MapKindProblemsHelper.IsMapView(worldSelected: false, currentMap: home), true);
Checks.That("ask | the world view — the current map stays behind the planet, the player is not on a map: not asked", MapKindProblemsHelper.IsMapView(worldSelected: true, currentMap: home), false);
Checks.That("ask | no current map — no maps are left in the game: not asked", MapKindProblemsHelper.IsMapView(worldSelected: false, currentMap: null), false);
Checks.That("ask | the world view and no current map: not asked", MapKindProblemsHelper.IsMapView(worldSelected: true, currentMap: null), false);

Console.WriteLine("a map the game removed, a map without the mod's component, a component without kinds");
game.Maps.Remove(outpost);
MapKindProblemsHelper.GetProblems(game.Maps, home, buffer);
Checks.That("list | the map the game removed is not asked", Show(buffer), "Map-1-PlayerHome: Antelope (5) | Map-3: Chicken (1), Pig (3)");
game.Maps.Add(new Map { uniqueID = 4 });
MapOf(game, 5);
MapKindProblemsHelper.GetProblems(game.Maps, home, buffer);
Checks.That("list | a map without the component and a component without kinds pass without a line", Show(buffer), "Map-1-PlayerHome: Antelope (5) | Map-3: Chicken (1), Pig (3)");
MapKindProblemsHelper.GetProblems(game.Maps, null, buffer);
Checks.That("list | no current map: the same, in the game's order", Show(buffer), "Map-1-PlayerHome: Antelope (5) | Map-3: Chicken (1), Pig (3)");

Console.WriteLine("another game: the problems are the current map's alone");
var alone = new Game();
var only = MapOf(alone, 9, home: true);
Give(only, cow, GetSick(), GetSick());
Give(only, pig, GetSick(), GetSick());
MapKindProblemsHelper.GetProblems(alone.Maps, only, buffer);
Checks.That("list | the problems of the current map alone", Show(buffer), "Map-9-PlayerHome: Cow (2), Pig (2)");
Checks.That("text | the current map alone: the kinds only, two spaces in, on one line through a comma — not a line a kind, as before the maps", GetLines(MapKindProblemsHelper.GetExplanationLines(buffer, only, GetMapName)), "  Cow (2), Pig (2)\n");
MapKindProblemsHelper.GetProblems(alone.Maps, null, buffer);
Checks.That("text | the same map and no current map: the map is named", GetLines(MapKindProblemsHelper.GetExplanationLines(buffer, null, GetMapName)), "  Map-9-PlayerHome:\n    Cow (2), Pig (2)\n");

Console.WriteLine("the player is on another map of that game: the problem map is not the current one");
var second = MapOf(alone, 10);
MapKindProblemsHelper.GetProblems(alone.Maps, second, buffer);
Checks.That("list | one map with problems and it is not the current one", Show(buffer), "Map-9-PlayerHome: Cow (2), Pig (2)");
Checks.That("text | one map with problems and it is not the current one: the map is named", GetLines(MapKindProblemsHelper.GetExplanationLines(buffer, second, GetMapName)), "  Map-9-PlayerHome:\n    Cow (2), Pig (2)\n");

Console.WriteLine("every problem is gone");
var gone = only.GetComponent<ASM_MapComp>()!.settings;
gone.kindSettings.Remove(cow);
gone.kindSettings.Remove(pig);
SettingsChangeTracker.Raise();
var none = MapKindProblemsHelper.GetProblems(alone.Maps, second, buffer);
Checks.That("inactive | no kind with problems on any map: the list is empty", none, 0);
Checks.That("text | an empty list has no lines", MapKindProblemsHelper.GetExplanationLines(buffer, second, GetMapName), "");
Checks.That("text | an empty list with no current map has no lines", MapKindProblemsHelper.GetExplanationLines(buffer, null, GetMapName), "");
Checks.That("text | a list never filled has no lines", MapKindProblemsHelper.GetExplanationLines([], second, GetMapName), "");

Console.WriteLine($"{Checks.Count} checks, {Checks.Failures} failures");
return Checks.Failures == 0 ? 0 : 1;

// A kind with sexes; its label is its name in lower case.
static ThingDef Kind(string name) => new() { defName = name, label = name.ToLowerInvariant(), race = new RaceProperties { hasGenders = true } };

static DiseaseAnyPriorityRule GetSick() => new() { has = true };
static DiseaseAnyPriorityRule GetHealthy() => new() { has = false };

// A map of the game with the mod's component, as a read or generated map has it (Game.AddMap).
static Map MapOf(Game game, int id, bool home = false)
{
    var map = new Map { uniqueID = id, IsPlayerHome = home };
    map.components.Add(new ASM_MapComp(map));
    game.Maps.Add(map);
    return map;
}

// The kind's settings on the map: the rules go to its adult females' list, in the order given (KindPrioritySettings.Add).
static void Give(Map map, ThingDef kind, params BasePriorityRule[] rules)
{
    var kindSettings = map.GetComponent<ASM_MapComp>()!.settings.GetKindSettings(kind);

    foreach (var rule in rules)
    {
        kindSettings.prioritySettings.Add(male: false, adult: true, rule);
    }
}

// The bytes the call allocates on this thread (the runtime's counter: exact, no collection forced). The delegate of the call is
// made by the caller before the counting starts.
static long GetAllocatedBytes(Action call)
{
    var before = GC.GetAllocatedBytesForCurrentThread();
    call();
    return GC.GetAllocatedBytesForCurrentThread() - before;
}

// The map's name as the function the alert passes gives it; here the stand-in's ("Map-<id>").
static string GetMapName(Map map) => map.ToString()!;

// The list map by map, as the expected values of this table are written: a map, then its kinds.
static string Show(List<MapKindProblems> buffer) => string.Join(" | ", Maps(buffer));

static IEnumerable<string> Maps(List<MapKindProblems> buffer)
{
    for (var i = 0; i < buffer.Count; )
    {
        var map = buffer[i].Map;
        var end = i;

        while (end < buffer.Count && buffer[end].Map == map)
        {
            end++;
        }

        yield return $"{GetMapName(map)}: {string.Join(", ", buffer.Skip(i).Take(end - i).Select(line => $"{line.Kind.LabelCap} ({line.Count})"))}";
        i = end;
    }
}

static string GetFirstLine(List<MapKindProblems> buffer) => buffer.Count == 0 ? "none" : $"{GetMapName(buffer[0].Map)}: {buffer[0].Kind.LabelCap}";

// The text as it is, its line endings the same on every machine.
static string GetLines(string text) => text.Replace("\r", "");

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

    // A value for the log: each newline shown, so that a line of the log keeps its place in the summary.
    private static string Show(object? value) => value?.ToString()?.Replace("\r", "").Replace("\n", "\\n") ?? "null";
}
