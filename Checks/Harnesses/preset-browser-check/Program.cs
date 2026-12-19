// The rule «Чтение папок пресетов» of Specs/presets.md — on the real mod assembly outside the game; the game's and
// Unity's assemblies are stand-ins. A browser of the harness reads its scopes through a counter in place of the preset
// folders: they are read at opening and after a save, an overwrite, a delete or an apply; a frame (Gather) reads
// nothing and only sorts and filters what was read. The browser's private steps are taken by name, like the window
// classes of mapwindow-check. What the row buttons and the name field call is drawn by EntryRow and SaveRow — the game.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...] [-p:UnityStub=...]
using System.Reflection;
using ASM;
using Verse;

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

    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {actual}{(same ? "" : $", expected [{expected}]")}");
}

const string Rule = "Чтение папок пресетов";
const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

// The browser's steps and fields, by name.
var browserType = typeof(Dialog_PresetBrowser);
var reloadEntries = browserType.GetMethod("ReloadEntries", Private);
var gather = browserType.GetMethod("Gather", Private);
var saveAndReload = browserType.GetMethod("SaveAndReload", Private);
var overwriteEntry = browserType.GetMethod("OverwriteEntry", Private);
var deleteEntry = browserType.GetMethod("DeleteEntry", Private);
var applyAndReload = browserType.GetMethod("ApplyAndReload", Private);
var filterBuffer = browserType.GetField("filterBuffer", Private);
var scopesState = browserType.GetField("scopesState", Private);
var missing = new[] { "ReloadEntries", "Gather", "SaveAndReload", "OverwriteEntry", "DeleteEntry", "ApplyAndReload", "filterBuffer", "scopesState" }
    .Where(name => browserType.GetMember(name, Private).Length == 0).ToList();

if (missing.Count > 0)
{
    // Nothing else can run: in this build the window reads the folders on every frame and has no steps to take.
    Check($"{Rule}: в этой сборке у окна нет шага чтения папок — нет {string.Join(", ", missing)}", true, false);
    Console.WriteLine($"{checks} checks, {failures} failures");
    return failures;
}

Find.CurrentMap = new Map();

var browser = new CountingBrowser();

// The frame's list of the offered scopes, as DoWindowContents builds it.
var scopes = CountingBrowser.Scopes.ToList();

// A frame of the browser: the rows it would draw.
string Rows() => string.Join(", ", ((List<PresetEntry>)gather!.Invoke(browser, [scopes])!).Select(entry => entry.name));

var listOld = CountingBrowser.Entry("List old", 1, PresetScope.PriorityList, "AdultMale");
var listNew = CountingBrowser.Entry("List new", 9, PresetScope.PriorityList, "AdultMale");
var kindMid = CountingBrowser.Entry("Kind mid", 5, PresetScope.Kind);
var allNewest = CountingBrowser.Entry("All newest", 20, PresetScope.All);

browser.Folders[PresetScope.PriorityList].AddRange([listOld, listNew]);
browser.Folders[PresetScope.Kind].Add(kindMid);
browser.Folders[PresetScope.All].AddRange([allNewest, CountingBrowser.Entry("NoSlice", 21, PresetScope.All)]);

Check($"{Rule}: пока шаг чтения не вызван, папки не читаются", browser.Reads.Count, 0);

// The opening read. PreOpen calls this step (WindowStack.Add calls PreOpen); the stand-in's window stack has no
// Windows list of vanilla's type for PreOpen to walk, so the harness takes the step itself.
reloadEntries!.Invoke(browser, []);

Check($"{Rule}: открытие читает папки — шаг, который зовёт PreOpen, читает каждый скоуп окна по одному разу", string.Join(", ", browser.Reads), "PriorityList, Kind, All");

var rows = Rows();

Check($"{Rule}: отрисовка не читает папки — только сортирует и фильтрует прочитанное", browser.Reads.Count, 3);
Check($"{Rule}: строки кадра — показанные скоупы, применимые к цели, от новых к старым", rows, "All newest, List new, Kind mid, List old");

filterBuffer!.SetValue(browser, " LIST ");

Check($"{Rule}: имя фильтрует строки кадра — без учёта регистра и краевых пробелов", Rows(), "List new, List old");

filterBuffer.SetValue(browser, string.Empty);
((Dictionary<PresetScope, bool>)scopesState!.GetValue(browser)!)[PresetScope.Kind] = false;

Check($"{Rule}: скрытый переключателем скоуп не входит в строки кадра", Rows(), "All newest, List new, List old");

// The toggle is back on.
((Dictionary<PresetScope, bool>)scopesState!.GetValue(browser)!).Remove(PresetScope.Kind);

browser.Folders[PresetScope.Kind].Add(CountingBrowser.Entry("Kind added", 22, PresetScope.Kind));

Check($"{Rule}: файл, появившийся в папке при открытом окне, в строках кадра не появляется — кадр читает только прочитанное",
    (Rows(), browser.Reads.Count), ("All newest, List new, Kind mid, List old", 3));

// A file is gone from the folder: its row stays in the frame's rows until the next read.
browser.Folders[PresetScope.Kind].Remove(kindMid);

Check($"{Rule}: файл, удалённый из папки при открытом окне, в строках кадра остаётся — кадр читает только прочитанное",
    (Rows(), browser.Reads.Count), ("All newest, List new, Kind mid, List old", 3));

saveAndReload!.Invoke(browser, ["Saved one"]);

Check($"{Rule}: после записи папки читаются снова — записанный пресет и появившийся в папке файл входят в список, удалённый уходит",
    (Rows(), browser.Reads.Count), ("Saved one, Kind added, All newest, List new, List old", 6));

overwriteEntry!.Invoke(browser, [listNew]);

Check($"{Rule}: после перезаписи папки читаются снова", (string.Join(", ", browser.Saved), browser.Reads.Count), ("Saved one, List new", 9));

browser.Folders[PresetScope.PriorityList].Remove(listOld);
deleteEntry!.Invoke(browser, [listOld]);

Check($"{Rule}: после удаления папки читаются снова — строка удалённого уходит", (Rows().Contains("List old"), browser.Reads.Count), (false, 12));

var applied = (bool)applyAndReload!.Invoke(browser, [allNewest])!;

Check($"{Rule}: после применения папки читаются снова — применён пресет, ответ применения сохранён",
    (string.Join(", ", browser.Applied), applied, browser.Reads.Count), ("All newest", true, 15));

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

/// <summary>A browser of a presets window (its own scope plus the broader ones) whose reads of the preset folders are
/// a table of the harness: ListPresets counts the reads and returns what the table holds; saving puts the preset into
/// the table, as writing the file does. The preset named NoSlice never applies to the target.</summary>
sealed class CountingBrowser : Dialog_PresetBrowser
{
    public static readonly PresetScope[] Scopes = [PresetScope.PriorityList, PresetScope.Kind, PresetScope.All];

    // Every read of a scope by the window, in order.
    public readonly List<PresetScope> Reads = [];

    public readonly List<string> Saved = [];

    public readonly List<string> Applied = [];

    // What the folders hold now, by scope.
    public readonly Dictionary<PresetScope, List<PresetEntry>> Folders = Scopes.ToDictionary(scope => scope, _ => new List<PresetEntry>());

    protected override IEnumerable<PresetScope> OfferedScopes => Scopes;

    protected override bool HasData => true;

    // Saving writes the file: the preset of that name is replaced, as a file is.
    protected override void Save(string name)
    {
        Saved.Add(name);
        Folders[PresetScope.PriorityList].RemoveAll(entry => entry.name == name);
        Folders[PresetScope.PriorityList].Add(Entry(name));
    }

    protected override bool Apply(PresetEntry entry)
    {
        Applied.Add(entry.name);

        return true;
    }

    protected override bool CanApply(PresetEntry entry) => entry.name != "NoSlice";

    protected override List<PresetEntry> ListPresets(PresetScope scope)
    {
        Reads.Add(scope);

        return [.. Folders[scope]];
    }

    // A preset as ListPresets would give it: a day of January 2000, or now when the day is not given — a saved preset
    // is the newest. The path is a file that does not exist: the browser's delete finds nothing to remove.
    public static PresetEntry Entry(string name, int day = 0, PresetScope scope = PresetScope.PriorityList, string? bucket = null) => new()
    {
        name = name,
        path = Path.Combine(Path.GetTempPath(), "asm-preset-browser-check", name + ".xml"),
        date = day > 0 ? new DateTime(2000, 1, day, 12, 0, 0) : DateTime.Now,
        scope = scope,
        bucket = bucket
    };
}
