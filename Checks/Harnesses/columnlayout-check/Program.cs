// The column layout of the trait table (ASM.TraitTableColumnLayout on the real integration assembly outside the
// game): the order of the columns, the hidden ones and the sort — what the player changes from the header and what
// «Сброс настроек колонок» takes back to what the table opened with. The rules «Таблица выбора черт — сброс
// настроек колонок» and «Таблица выбора черт — сортировка держится за колонку» of Specs/kind-settings.md; the drags,
// the hides and «Показать все колонки» are pinned as they are, for the reset to be checked against something. The
// window itself — the buttons, the headers, the order the window builds its columns in — is for the game.
// The game's, Unity's and ATS's assemblies are stand-ins.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Runtime.Loader;
using ASM;
using RimWorld;
using Verse;

// The 1.7 assemblies take Unity's types from the game's own UnityStubs.dll; its folder comes as the first argument,
// and the harness is then compiled against that assembly (UnityStubReal).
if (args.Length > 0)
{
    string game = Path.GetFullPath(args[0]);
    AssemblyLoadContext.Default.Resolving += (_, name) => name.Name == "UnityStubs"
        ? AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(game, "UnityStubs.dll"))
        : null;
}

var failures = 0;
var checks = 0;

void Check(string name, bool ok)
{
    checks++;

    if (!ok)
    {
        failures++;
    }

    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}");
}

void Same(string name, string actual, string expected)
{
    Check($"{name}: {actual}{(actual == expected ? "" : $", expected {expected}")}", actual == expected);
}

// The columns of the table as its window builds them: the four fixed ones, then a column per stat and per capacity.
var columns = new List<TraitTableColumn>
{
    TraitTableColumn.Name(),
    TraitTableColumn.Type(),
    TraitTableColumn.Inheritability(),
    TraitTableColumn.Applicability(),
    TraitTableColumn.ForStat(new StatDef { defName = "Speed", label = "speed" }),
    TraitTableColumn.ForStat(new StatDef { defName = "Value", label = "value" }),
    TraitTableColumn.ForCap(new PawnCapacityDef { defName = "Moving", label = "moving" }),
    TraitTableColumn.ForCap(new PawnCapacityDef { defName = "Aware", label = "aware" }),
};

string Name(TraitTableColumn column) => column.Kind switch
{
    TraitTableColumnKind.Name => "name",
    TraitTableColumnKind.Inheritability => "inherit",
    TraitTableColumnKind.Applicability => "applic",
    _ => column.Key,   // type and the defNames of the stat and capacity columns
};

string Names(IEnumerable<TraitTableColumn> which) => string.Join(" ", which.Select(Name));

// What the player sees of the layout: the columns left to right, the hidden ones, the sort and its direction.
string State(TraitTableColumnLayout layout) =>
    $"{Names(layout.Columns)} | hidden: {(layout.VisibleColumns.Count == layout.Columns.Count ? "-" : Names(columns.Except(layout.VisibleColumns)))} | sort: {Name(layout.SortColumn)} {(layout.SortAscending ? "up" : "down")}";

// What the header lets the player drag: the visible columns except Name.
List<TraitTableColumn> Dragged(TraitTableColumnLayout layout) => [.. layout.VisibleColumns.Where(col => col.Kind != TraitTableColumnKind.Name)];

TraitTableColumnLayout Messy()
{
    var layout = new TraitTableColumnLayout(columns);
    layout.Reorder(Dragged(layout), 0, Dragged(layout).Count);   // Type to the end
    layout.Reorder(Dragged(layout), 0, 2);                       // Inheritability before Speed
    layout.SetSort(columns[5]);                                  // Value, ascending...
    layout.SetSort(columns[5]);                                  // ... then descending
    layout.Reorder(Dragged(layout), 3, 0);                       // the sorted column to the front of the dragged ones
    layout.ToggleHidden(columns[3]);                             // Applicability
    layout.ToggleHidden(columns[7]);                             // Aware

    return layout;
}

const string Opened = "name type inherit applic Speed Value Moving Aware | hidden: - | sort: name up";
// Messy(): Type to the end, Inheritability before Speed, Value (the fourth of the dragged ones by then) to the front.
const string MessedUp = "name Value applic inherit Speed Moving Aware type | hidden: applic Aware | sort: Value down";

// --- what the table opens with
var fresh = new TraitTableColumnLayout(columns);
Same("opening | the columns stand as given, nothing is hidden, the sort is by the first one, ascending", State(fresh), Opened);

// --- the rule «Таблица выбора черт — сброс настроек колонок»
var messy = Messy();
Same("reset | before: the order, the hidden ones and the sort are not the opening ones", State(messy), MessedUp);
messy.Reset();
Same("reset | a dragged, hidden and re-sorted layout is what the table opened with", State(messy), Opened);
Check("reset | the columns are the same objects: none lost, none doubled", messy.Columns.SequenceEqual(columns));
Check("reset | the sort column is one of the columns", messy.Columns.Contains(messy.SortColumn));

var sortedDragged = new TraitTableColumnLayout(columns);
sortedDragged.SetSort(columns[6]);                 // Moving
sortedDragged.Reorder(Dragged(sortedDragged), 5, 0);   // Moving to the front of the dragged ones
Same("sort keeps the column | the sorted column dragged to another place still sorts, in the same direction", State(sortedDragged),
    "name Moving type inherit applic Speed Value Aware | hidden: - | sort: Moving up");
Check("sort keeps the column | the place it left does not sort: another column stands there now", sortedDragged.Columns[6] != sortedDragged.SortColumn);
sortedDragged.Reorder(Dragged(sortedDragged), 1, 4);   // Type before Speed: not the sorted column
Check("sort keeps the column | dragging another column does not change the sort", sortedDragged.SortColumn == columns[6] && sortedDragged.SortAscending);
sortedDragged.Reset();
Same("reset | the sorted column back in its place, the sort back to Name", State(sortedDragged), Opened);

var onName = new TraitTableColumnLayout(columns);
onName.SetSort(onName.SortColumn);
Check("reset | before: the sort by Name is reversed", !onName.SortAscending && onName.SortColumn == columns[0]);
onName.Reset();
Same("reset | a reversed sort by Name is ascending again", State(onName), Opened);

var hiddenOnly = new TraitTableColumnLayout(columns);
hiddenOnly.ToggleHidden(columns[1]);
hiddenOnly.ToggleHidden(columns[2]);
hiddenOnly.ToggleHidden(columns[4]);
hiddenOnly.Reset();
Same("reset | only hidden columns: all are shown, in their places", State(hiddenOnly), Opened);

var untouched = new TraitTableColumnLayout(columns);
untouched.Reset();
Same("reset | nothing to undo: the layout stays as it opened", State(untouched), Opened);

var twice = Messy();
twice.Reset();
var afterFirst = State(twice);
twice.Reset();
Same("reset | a second Reset adds nothing", State(twice), afterFirst);

var again = Messy();
again.Reset();
again.ToggleHidden(columns[1]);
again.Reorder(Dragged(again), 0, 3);   // Inheritability before Value: type is hidden and not a place
again.SetSort(columns[4]);
Same("reset | after it the header works as before: a hide, a drag and a sort", State(again),
    "name type applic Speed inherit Value Moving Aware | hidden: type | sort: Speed up");
again.Reset();
Same("reset | and the Reset takes that back too", State(again), Opened);

var other = Messy();
var one = Messy();
one.Reset();
Same("reset | another window's layout is not touched: the windows share nothing but the kinds of their columns", State(other), MessedUp);
Same("reset | the list the layout was given is not reordered", Names(columns), Opened.Split('|')[0].Trim());

// --- «Показать все колонки» and the header: what the reset is measured against
var shown = Messy();
var before = State(shown);
shown.ShowAll();
Same("show all | the hidden columns are back in their places; the order and the sort stay", State(shown), before.Replace("hidden: applic Aware", "hidden: -"));
shown.ShowAll();
var shownState = State(shown);
shown.ShowAll();
Same("show all | with nothing hidden it changes nothing", State(shown), shownState);

var sorts = new TraitTableColumnLayout(columns);
sorts.SetSort(columns[4]);
Same("sort | another column sorts ascending first", $"{Name(sorts.SortColumn)} {(sorts.SortAscending ? "up" : "down")}", "Speed up");
sorts.SetSort(columns[4]);
Same("sort | the same column again reverses the order", $"{Name(sorts.SortColumn)} {(sorts.SortAscending ? "up" : "down")}", "Speed down");
sorts.SetSort(columns[5]);
Same("sort | then another column: ascending again", $"{Name(sorts.SortColumn)} {(sorts.SortAscending ? "up" : "down")}", "Value up");
sorts.ToggleHidden(columns[5]);
Check("sort | a hidden sorted column keeps the sort", sorts.SortColumn == columns[5] && State(sorts).EndsWith("sort: Value up"));

var hidden = new TraitTableColumnLayout(columns);
hidden.ToggleHidden(columns[2]);
Same("hide | a column hides by its key and keeps its place in the order", State(hidden), "name type inherit applic Speed Value Moving Aware | hidden: inherit | sort: name up");
hidden.ToggleHidden(columns[2]);
Same("hide | the second click shows it again", State(hidden), Opened);

// --- the drags: from/to count the dragged columns, the visible ones except Name
var left = new TraitTableColumnLayout(columns);
left.Reorder(Dragged(left), 3, 1);
Same("drag | moving left: the column lands before the one it is dropped on", Names(left.Columns), "name type Speed inherit applic Value Moving Aware");

var right = new TraitTableColumnLayout(columns);
right.Reorder(Dragged(right), 1, 3);
Same("drag | moving right: the column lands before the one it is dropped on too, after the one it passed", Names(right.Columns), "name type applic inherit Speed Value Moving Aware");

var last = new TraitTableColumnLayout(columns);
last.Reorder(Dragged(last), 0, Dragged(last).Count);
Same("drag | dropped past the end: the column is the last", Names(last.Columns), "name inherit applic Speed Value Moving Aware type");

var withHidden = new TraitTableColumnLayout(columns);
withHidden.ToggleHidden(columns[3]);
withHidden.Reorder(Dragged(withHidden), 3, 0);
Same("drag | a hidden column is not a place: the places count the visible ones only", State(withHidden),
    "name Value type inherit applic Speed Moving Aware | hidden: applic | sort: name up");

var still = new TraitTableColumnLayout(columns);
still.Reorder(Dragged(still), -1, 2);
still.Reorder(Dragged(still), 0, Dragged(still).Count + 1);
still.Reorder(Dragged(still), 2, 2);
Same("drag | no place or the same place: nothing moves", State(still), Opened);

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;
