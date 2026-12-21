// The rules «Чтение папок пресетов» and «Подтверждение загрузки пресета» of Specs/presets.md — on the real mod assembly
// outside the game; the game's and Unity's assemblies are stand-ins. A browser of the harness reads its scopes through a
// counter in place of the preset folders: they are read at opening and after a save, an overwrite, a delete or an apply; a
// frame (Gather) reads nothing and only sorts and filters what was read. The browser's private steps are taken by name, like
// the window classes of mapwindow-check. The row's Load is a step of the browser too (AskLoad): the question it opens is the
// game's message box on the stand-in's window stack, driven as the player would — «No», Esc, the cross, then «Load» —
// and it leaves with the browser that asked it: the browser closed, the question is gone and its confirming applies
// nothing. What the row buttons and the name field call is drawn by EntryRow and SaveRow — the game.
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
var askLoad = browserType.GetMethod("AskLoad", Private);
var filterBuffer = browserType.GetField("filterBuffer", Private);
var scopesState = browserType.GetField("scopesState", Private);
var missing = new[] { "ReloadEntries", "Gather", "SaveAndReload", "OverwriteEntry", "DeleteEntry", "ApplyAndReload", "AskLoad", "filterBuffer", "scopesState" }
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

// ---- «Подтверждение загрузки пресета»: the row's Load is a step of the browser too — it asks first.
const string LoadRule = "Подтверждение загрузки пресета";
var noSlice = CountingBrowser.Entry("NoSlice", 21, PresetScope.All);
var appliedBefore = browser.Applied.Count;
var readsBefore = browser.Reads.Count;
Messages.Shown.Clear();

// The browser is open; its question goes on top of it. The press of the row's Load — the step EntryRow calls.
Find.WindowStack.Windows.Add(browser);

// The question on the stack — what the refusals act on.
Dialog_MessageBox? box = null;

void Press(PresetEntry entry) => askLoad!.Invoke(browser, [entry]);

// The question as the player gets it after the step: the game's one message box, on top of the open browser.
Dialog_MessageBox GetQuestion(string step)
{
    var windows = Find.WindowStack.Windows.ToList();
    var questions = windows.OfType<Dialog_MessageBox>().ToList();
    var top = questions.LastOrDefault();

    Check($"{LoadRule}: {step} — вопрос открыт: одно окно вопроса игры поверх окна пресетов",
        (questions.Count, windows.Count, windows.Count > 0 && windows[0] == browser, top != null && windows[^1] == top), (1, 2, true, true));

    return top ?? throw new InvalidOperationException($"{LoadRule}: {step} — the press opened no question");
}

// Nothing is done but the asking: the presets applied, the reads and the messages are as before the press.
void Untouched(string name)
{
    Check($"{LoadRule}: {name}: пресет не применён, папки не перечитаны, сообщений нет",
        (browser.Applied.Count == appliedBefore, browser.Reads.Count == readsBefore, Messages.Shown.Count), (true, true, 0));
}

// A refusal as the player gives it — the button, Esc, the cross: the game runs the action of the refusal's own, if
// any, and closes the box.
void Refuse(string how, Action<Dialog_MessageBox> refusal)
{
    refusal(box!);

    Check($"{LoadRule}: отказ — {how}: вопрос закрыт, пресет не применён, папки не перечитаны, сообщений нет",
        (Find.WindowStack.Windows.Contains(box!), browser.Applied.Count == appliedBefore, browser.Reads.Count == readsBefore, Messages.Shown.Count),
        (false, true, true, 0));
}

Press(allNewest);
box = GetQuestion("нажатие «Загрузить» строки");

Untouched("нажатие «Загрузить»");
Check($"{LoadRule}: кнопки вопроса — «Загрузить» и «Нет»; «Нет» без действия своего; крестик закрывает; Esc — отказ с пустым действием; Enter без действия",
    $"{box!.buttonAText}|{box.buttonBText}|{box.buttonBAction == null}|{box.doCloseX}|{box.cancelAction != null}|{box.acceptAction == null}",
    "ASM.LoadPreset|ASM.No|True|True|True|True");
Check($"{LoadRule}: текст вопроса называет пресет и цель окна — настройки вида", box.text.ToString(),
    "ASM.ConfirmLoadPreset[All newest, ASM.LoadTargetKind[Target]]");

// Every press asks — after each refusal too.
Refuse("кнопка «Нет»", b => { b.buttonBAction?.Invoke(); b.Close(); });
Press(allNewest);
box = GetQuestion("снова нажата «Загрузить» — после отказа «Нет»");
Refuse("Esc", b => { b.cancelAction?.Invoke(); b.Close(); });
Press(allNewest);
box = GetQuestion("снова нажата «Загрузить» — после отказа Esc");
Refuse("крестик", b => b.Close());

// Nothing to replace is no reason not to ask: the question comes at every press, as the row's other questions.
browser.Data = false;
Press(allNewest);
box = GetQuestion("нажата «Загрузить», когда заменять нечего");
Refuse("кнопка «Нет» и тогда", b => { b.buttonBAction?.Invoke(); b.Close(); });
browser.Data = true;

// The confirming: «Load» in the question loads as the row's Load did before the asking.
Press(allNewest);
var confirmed = GetQuestion("перед подтверждением");
confirmed.buttonAAction?.Invoke();
confirmed.Close();

Check($"{LoadRule}: «Загрузить» в вопросе закрывает его, применяет пресет один раз, читает папки снова и сообщает «Пресет загружен»",
    (Find.WindowStack.Windows.Contains(confirmed), string.Join(", ", browser.Applied), browser.Reads.Count - readsBefore, string.Join("|", Messages.Shown)),
    (false, "All newest, All newest", 3, "ASM.PresetLoaded"));

// A preset without a usable slice for the target is asked like any other; the confirming reports that — the rule
// «Нет среза» — and reads the folders again, as the load without the question did.
Messages.Shown.Clear();
Press(noSlice);
var sliceless = GetQuestion("пресет без среза для цели");
sliceless.buttonAAction?.Invoke();
sliceless.Close();

Check($"{LoadRule}: подтверждённый пресет без среза — вопрос закрыт, папки прочитаны снова, сообщение «нет среза»",
    (Find.WindowStack.Windows.Contains(sliceless), browser.Reads.Count - readsBefore, string.Join("|", Messages.Shown)),
    (false, 6, "ASM.PresetNoSlice[Target]"));

// The question leaves with the window: with the window gone — the player left the map (MapWindow), the kind's window
// closed, another preset window opened — its confirming would change a target the player no longer sees. The window is
// closed as those do it (Close without the sound); the action of the confirming is taken before that, as a box the
// game's stack kept would hold it, and run after — with another window on the stack, as a map switch leaves them.
Messages.Shown.Clear();
Press(allNewest);
var outlived = GetQuestion("перед закрытием окна пресетов");
var confirmingLater = outlived.buttonAAction;
var appliedAtClose = browser.Applied.Count;
var readsAtClose = browser.Reads.Count;
browser.Close(doCloseSound: false);

Check($"{LoadRule}: закрытие окна пресетов закрывает и его вопрос — без звука закрытия",
    (Find.WindowStack.Windows.Contains(outlived), Find.WindowStack.Windows.Contains(browser),
        Find.WindowStack.Removals.Count(removal => removal.Window == outlived && !removal.Sound)),
    (false, false, 1));
Find.WindowStack.Windows.Add(new Dialog_MessageBox("Another window"));
confirmingLater?.Invoke();

Check($"{LoadRule}: подтверждение вопроса, пережившего закрытие окна, ничего не применяет — пресет не применён, папки не перечитаны, сообщений нет",
    (browser.Applied.Count == appliedAtClose, browser.Reads.Count == readsAtClose, Messages.Shown.Count), (true, true, 0));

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

    // Whether the target has data worth replacing — the harness sets it: the Load is asked all the same.
    public bool Data { get; set; } = true;

    public CountingBrowser()
    {
        targetLabel = "Target";
    }

    protected override IEnumerable<PresetScope> OfferedScopes => Scopes;

    protected override bool HasData => Data;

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

        return entry.name != "NoSlice";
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
