// The rules «Чтение папок пресетов» and «Подтверждение загрузки пресета» of Specs/presets.md — on the real mod assembly
// outside the game; the game's and Unity's assemblies are stand-ins. A browser of the harness reads its scopes through a
// counter in place of the preset folders: they are read at opening and after a save, an overwrite, a delete or an apply; a
// frame (Gather) reads nothing and only sorts and filters what was read. The browser's private steps are taken by name, like
// the window classes of mapwindow-check. The row's Load is a step of the browser too (AskLoad): the question it opens is the
// game's message box on the stand-in's window stack, driven as the player would — «No», Esc, the cross, then «Load» —
// and it leaves with the browser that asked it: the browser closed, the question is gone and its confirming applies
// nothing. What the row buttons and the name field call is drawn by EntryRow and SaveRow — the game.
// The second part (ASM-0044) is the rest of the window rules of the spec on the real windows, built by their constructors:
// the scopes, the marks, overwrite, delete, the name, the folders, the kinds without a sex and the no-slice.
// The third part (ASM-0010) is the rule «Выбор источника загрузки»: the question of a Load of a broader-scope preset with the
// rows of the choice of the source.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...] [-p:UnityStub=...]
using System.Reflection;
using System.Xml.Serialization;
using UnityEngine;
using System.Runtime.CompilerServices;
using ASM;
using RimWorld;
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
var missing = new[] { "ReloadEntries", "Gather", "SaveAndReload", "OverwriteEntry", "DeleteEntry", "ApplyAndReload", "AskLoad", "GetLoadChoice", "ApplyFrom", "filterBuffer", "scopesState" }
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
// The same preset as one of the window's own scope (a list of the bucket): the asking is checked on it — a preset of a
// broader scope with no choice to make is not asked about (ASM-0010, round 3).
var asked = CountingBrowser.Entry("All newest", 20, PresetScope.PriorityList, "AdultMale");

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

var applied = (bool)applyAndReload!.Invoke(browser, [allNewest, null])!;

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

Press(asked);
box = GetQuestion("нажатие «Загрузить» строки");

Untouched("нажатие «Загрузить»");
Check($"{LoadRule}: кнопки вопроса — «Загрузить» и «Нет»; «Нет» без действия своего; крестик закрывает; Esc — отказ с пустым действием; Enter без действия",
    $"{box!.buttonAText}|{box.buttonBText}|{box.buttonBAction == null}|{box.doCloseX}|{box.cancelAction != null}|{box.acceptAction == null}",
    "ASM.LoadPreset|ASM.No|True|True|True|True");
Check($"{LoadRule}: текст вопроса называет пресет и цель окна — настройки вида", box.text.ToString(),
    "ASM.ConfirmLoadPreset[All newest, ASM.LoadTargetKind[Target]]");

// Every press asks — after each refusal too.
Refuse("кнопка «Нет»", b => { b.buttonBAction?.Invoke(); b.Close(); });
Press(asked);
box = GetQuestion("снова нажата «Загрузить» — после отказа «Нет»");
Refuse("Esc", b => { b.cancelAction?.Invoke(); b.Close(); });
Press(asked);
box = GetQuestion("снова нажата «Загрузить» — после отказа Esc");
Refuse("крестик", b => b.Close());

// Nothing to replace is no reason not to ask: the question comes at every press, as the row's other questions.
browser.Data = false;
Press(asked);
box = GetQuestion("нажата «Загрузить», когда заменять нечего");
Refuse("кнопка «Нет» и тогда", b => { b.buttonBAction?.Invoke(); b.Close(); });
browser.Data = true;

// The confirming: «Load» in the question loads as the row's Load did before the asking.
Press(asked);
var confirmed = GetQuestion("перед подтверждением");
confirmed.buttonAAction?.Invoke();
confirmed.Close();

Check($"{LoadRule}: «Загрузить» в вопросе закрывает его, применяет пресет один раз, читает папки снова и сообщает «Пресет загружен»",
    (Find.WindowStack.Windows.Contains(confirmed), string.Join(", ", browser.Applied), browser.Reads.Count - readsBefore, string.Join("|", Messages.Shown)),
    (false, "All newest, All newest", 3, "ASM.PresetLoaded"));

// A preset of a broader scope with no choice to make (the browser offers none) is not asked about at all: there is
// nothing to choose and nothing to load — the load itself reports the no-slice and reads the folders again, as the
// confirming did (the rule «Выбор источника загрузки», ASM-0010, round 3).
Messages.Shown.Clear();
Press(noSlice);
Check($"{LoadRule}: пресет более широкого скоупа без выбора — вопроса нет (ни одного окна вопроса), папки прочитаны снова, сразу сообщение «нет среза»",
    (Find.WindowStack.Windows.OfType<Dialog_MessageBox>().ToList().Count, browser.Reads.Count - readsBefore, string.Join("|", Messages.Shown)), (0, 6, "ASM.PresetNoSlice[Target]"));

// A preset of the window's own scope without a usable slice is asked like any other; the confirming reports that —
// the rule «Нет среза» — and reads the folders again.
var noSliceOwn = CountingBrowser.Entry("NoSlice", 21, PresetScope.PriorityList, "AdultMale");
Messages.Shown.Clear();
Press(noSliceOwn);
var sliceless = GetQuestion("пресет своего скоупа без среза для цели");
sliceless.buttonAAction?.Invoke();
sliceless.Close();

Check($"{LoadRule}: подтверждённый пресет своего скоупа без среза — вопрос закрыт, папки прочитаны снова, сообщение «нет среза»",
    (Find.WindowStack.Windows.Contains(sliceless), browser.Reads.Count - readsBefore, string.Join("|", Messages.Shown)),
    (false, 9, "ASM.PresetNoSlice[Target]"));

// The question leaves with the window: with the window gone — the player left the map (MapWindow), the kind's window
// closed, another preset window opened — its confirming would change a target the player no longer sees. The window is
// closed as those do it (Close without the sound); the action of the confirming is taken before that, as a box the
// game's stack kept would hold it, and run after — with another window on the stack, as a map switch leaves them.
Messages.Shown.Clear();
Press(asked);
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

// ---- ASM-0044: the rest of the window rules of Specs/presets.md on the real windows, built by their constructors as
// mapwindow-check builds them, over the stand-ins' Window/WindowStack; the protected members are taken by name. The block
// starts with an empty stack — nothing open, nothing closed, nothing reported; the current map stays. Not here: the step
// of opening (PreOpen — the stand-in's Window has none), the drawing of the rows, the name field and the column of the
// marks, the questions of the row buttons (EntryRow) — the game.
const string ScopesRule = "Скоупы окна", OneWindowRule = "Одно окно пресетов", MarksRule = "Метки чужих скоупов", OverwriteRule = "Перезапись",
    DeleteRule = "Удаление", NameRule = "Имя файла", FolderRule = "Раскладка на диске", SexlessRule = "Вид без пола", SliceRule = "Нет среза",
    ListRule = "SpecialList";
const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;
const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
var specialBrowserType = typeof(Dialog_SpecialSettingsListPresetBrowser);
var saveRowType = browserType.Assembly.GetType("ASM.SaveRow", true)!;
var needed = new (Type Type, string Name, BindingFlags Flags)[]
{
    (browserType, "OfferedScopes", Private), (browserType, "HasData", Private), (browserType, "PresetsFolder", Private),
    (browserType, "GetRowMark", Private), (browserType, "GetRowTip", Private), (browserType, "CanOverwrite", Private), (browserType, "CanDelete", Private),
    (browserType, "Apply", Private), (browserType, "GetLoadChoice", Private), (browserType, "ApplyFrom", Private), (browserType, "entries", Private),
    (specialBrowserType, "CanApply", Private),
    (typeof(PresetEntry), "DeletableFrom", Any), (saveRowType, "FilterFileName", Static), (saveRowType, "MaxNameLength", Static),
    (typeof(Window), "optionalTitle", Any)
};
var missingWindows = needed.Where(member => member.Type.GetMember(member.Name, member.Flags).Length == 0).Select(member => $"{member.Type.Name}.{member.Name}").ToList();

if (missingWindows.Count > 0)
{
    // Nothing else can run: in this build the windows do not tell their scopes, marks and gates.
    Check($"{ScopesRule}: в этой сборке у окон пресетов нет членов, которые несут правила окна — нет {string.Join(", ", missingWindows)}", true, false);
    Console.WriteLine($"{checks} checks, {failures} failures");
    return failures;
}

Find.WindowStack.Windows.Clear();
Find.WindowStack.Removals.Clear();
Messages.Shown.Clear();
Console.WriteLine($"skip: {OneWindowRule} — шаг открытия окна (PreOpen) на заменах набора не идёт (у замены Window нет PreOpen): правило проверяет игра");

// The registrations the game runs at startup — for the kind's settings and the preset converters of the real windows.
foreach (var registration in new[] { typeof(KindPrioritySettingsRegistration), typeof(SpecialSettingsRegistration), typeof(PresetsRegistration), typeof(SpecialSettingsTabRegistration) })
{
    RuntimeHelpers.RunClassConstructor(registration.TypeHandle);
}

// The rule converters by hand, as special-conditions-check registers them: a real window's save writes its kind's rules.
RuleConverters.Add<IV2SpecialRuleConverter>(new V2ConditionCullRuleConverter());
RuleConverters.Add<IV2SpecialRuleConverter>(new V2ConditionProtectRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2BondRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2DiseaseRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2DiseaseAnyRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2HediffRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2HediffAnyRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2PregnancyRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2TrainingRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2TrainingGeneralRuleConverter());
ServiceRegistry.Add<ILegacySpecialRulesReader>(new LegacySpecialRules());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityTraitRuleConverter());
RuleConverters.Add<IV2PriorityRuleConverter>(new V2PriorityTraitGeneralRuleConverter());
RuleConverters.Add<IV2SpecialRuleConverter>(new V2TraitProtectRuleConverter());
RuleConverters.Add<IV2SpecialRuleConverter>(new V2TraitCullRuleConverter());
RuleConverters.Add<IV2ConditionConverter>(new V2TraitConditionConverter());
RuleConverters.Add<IV2ConditionConverter>(new V2TraitGeneralConditionConverter());
// The rule of a foreign integration of the checks below: a protection rule of the harness's own, of a type the mod's
// windows do not know.
RuleConverters.Add<IV2SpecialRuleConverter>(new V2ForeignRuleConverter());

ThingDef Kind(string name, bool hasGenders = true) => GenDefDatabase.Register(new ThingDef
{
    defName = name,
    label = name.ToLowerInvariant(),
    race = new RaceProperties { hasGenders = hasGenders, lifeStageAges = [new LifeStageAge(), new LifeStageAge(), new LifeStageAge { def = new LifeStageDef { reproductive = true } }] }
});

var cow = Kind("Cow");
var lumen = Kind("Lumen", hasGenders: false);
var comp = new ASM_MapComp(new Map());
var cowSettings = comp.settings.GetKindSettings(cow);
var lumenSettings = comp.settings.GetKindSettings(lumen);
var specialHasData = false;
var allBrowser = new Dialog_SettingsPresetBrowser(comp);
var kindBrowser = new Dialog_KindSettingsPresetBrowser(cow, cowSettings);
var listBrowser = new Dialog_KindPrioritiesListPresetBrowser(cow, RuleBucket.AdultMale, cowSettings.prioritySettings);
var specialBrowser = new Dialog_SpecialSettingsListPresetBrowser(cow, "ASM.CondPresetTitle", SpecialListKind.Protect, _ => { }, (_, _, _) => true, () => specialHasData);
var entriesField = browserType.GetField("entries", Private)!;
var frameScopes = new List<PresetScope> { PresetScope.PriorityList, PresetScope.Kind, PresetScope.All };

// The protected members of a browser, by name.
string Offered(Dialog_PresetBrowser window) => string.Join(", ", ((IEnumerable<PresetScope>)browserType.GetProperty("OfferedScopes", Private)!.GetValue(window)!).OrderBy(scope => (int)scope));
bool Flag(Dialog_PresetBrowser window, string name, PresetEntry entry) => (bool)browserType.GetMethod(name, Private)!.Invoke(window, [entry])!;
string? Text(Dialog_PresetBrowser window, string name, PresetEntry entry) => (string?)browserType.GetMethod(name, Private)!.Invoke(window, [entry]);
bool HasData(Dialog_PresetBrowser window) => (bool)browserType.GetProperty("HasData", Private)!.GetValue(window)!;
string Folder(Dialog_PresetBrowser window) => (string)browserType.GetProperty("PresetsFolder", Private)!.GetValue(window)!;
void Put(Dialog_PresetBrowser window, PresetScope scope, params PresetEntry[] rows) => ((Dictionary<PresetScope, List<PresetEntry>>)entriesField.GetValue(window)!)[scope] = [.. rows];
void Toggle(Dialog_PresetBrowser window, PresetScope scope, bool shown) => ((Dictionary<PresetScope, bool>)scopesState!.GetValue(window)!)[scope] = shown;
string Frame(Dialog_PresetBrowser window) => string.Join(", ", ((List<PresetEntry>)gather!.Invoke(window, [frameScopes])!).Select(entry => entry.name));
string Lists(KindSettings settings) => string.Join(" ", KindPrioritySettings.GetBuckets(null).Select(bucket => $"{bucket}={settings.prioritySettings.Get(bucket).Count}"));

var allRow = CountingBrowser.Entry("All one", 2, PresetScope.All);
var kindRow = CountingBrowser.Entry("Kind one", 3, PresetScope.Kind);
var ownBucket = CountingBrowser.Entry("List adult", 6, PresetScope.PriorityList, "AdultMale");
var otherBucket = CountingBrowser.Entry("List young", 4, PresetScope.PriorityList, "YoungFemale");
var ownList = CountingBrowser.Entry("Keep one", 7, PresetScope.SpecialList, "Keep");
var foreignList = CountingBrowser.Entry("Cull one", 9, PresetScope.SpecialList, "ForceCull");

Console.WriteLine("скоупы окна: что предлагает каждое из четырёх окон");
Check($"{ScopesRule}: окно всех настроек показывает только пресеты All", Offered(allBrowser), "All");
Check($"{ScopesRule}: окно вида — пресеты Kind и All", Offered(kindBrowser), "All, Kind");
Check($"{ScopesRule}: окно списка приоритетов — своего списка, Kind и All", Offered(listBrowser), "All, Kind, PriorityList");
Check($"{ScopesRule}: окно особого списка — своего списка, Kind и All", Offered(specialBrowser), "All, Kind, SpecialList");
// The frame of a real window over entries given to it as a read would have: the frame itself reads nothing.
Put(listBrowser, PresetScope.PriorityList, CountingBrowser.Entry("List old", 1, PresetScope.PriorityList, "AdultMale"), CountingBrowser.Entry("List new", 9, PresetScope.PriorityList, "AdultMale"));
Put(listBrowser, PresetScope.Kind, CountingBrowser.Entry("Kind mid", 5, PresetScope.Kind));
Put(listBrowser, PresetScope.All, CountingBrowser.Entry("All newest", 20, PresetScope.All));
Check($"{ScopesRule}: строки кадра трёх скоупов идут от новых к старым", Frame(listBrowser), "All newest, List new, Kind mid, List old");
Toggle(listBrowser, PresetScope.Kind, false);
Check($"{ScopesRule}: переключатель скрывает более широкий скоуп — Kind скрыт, его строк в кадре нет", Frame(listBrowser), "All newest, List new, List old");
Toggle(listBrowser, PresetScope.Kind, true);

Console.WriteLine("метки чужих скоупов");
Check($"{MarksRule}: окно вида — строка All помечена «[Все виды]» и с подсказкой", $"{Text(kindBrowser, "GetRowMark", allRow)}|{Text(kindBrowser, "GetRowTip", allRow)}",
    $"{"ASM.PresetAllMark".Translate()}|{"ASM.TipAllToKind".Translate(cow.LabelCap)}");
Check($"{MarksRule}: окно вида — строка своего скоупа без пометки и без подсказки", $"{Text(kindBrowser, "GetRowMark", kindRow) ?? ""}|{Text(kindBrowser, "GetRowTip", kindRow) ?? ""}", "|");
Check($"{MarksRule}: окно списка — All и Kind помечены своим скоупом, список чужой корзины и своей — названием корзины",
    string.Join("|", new[] { allRow, kindRow, otherBucket, ownBucket }.Select(entry => Text(listBrowser, "GetRowMark", entry) ?? "")),
    "ASM.PresetAllMark|ASM.PresetKindMark|ASM.YoungFemales|ASM.AdultMales");

// The stand-in's translator gives a key with its arguments in brackets: the tips of the cross-scope rows of the list window name
// the bucket of the target and the kind (ASM-0010: the load of a Kind or All preset takes one bucket, chosen in the question).
var bucketTitle = KindPrioritySettings.GetTitle(cow, RuleBucket.AdultMale);
Check($"{MarksRule}: окно списка — подсказка у строк Kind и All говорит о выборе корзины в вопросе загрузки, у списка своей корзины её нет",
    $"{Text(listBrowser, "GetRowTip", allRow)}|{Text(listBrowser, "GetRowTip", kindRow)}|{Text(listBrowser, "GetRowTip", ownBucket) ?? ""}",
    $"{"ASM.TipAllToPriorities".Translate(bucketTitle, cow.LabelCap)}|{"ASM.TipKindToPriorities".Translate(bucketTitle)}|");
Check($"{MarksRule}: окно особого списка — All и Kind помечены своим скоупом и с подсказкой, список своего скоупа — без пометки",
    $"{Text(specialBrowser, "GetRowMark", allRow)}|{Text(specialBrowser, "GetRowMark", kindRow)}|{Text(specialBrowser, "GetRowMark", ownList) ?? ""}|" +
    $"{Text(specialBrowser, "GetRowTip", allRow) is { } allTip && allTip.StartsWith("ASM.TipAllToList", StringComparison.Ordinal)}|" +
    $"{Text(specialBrowser, "GetRowTip", kindRow) is { } kindTip && kindTip.StartsWith("ASM.TipKindToList", StringComparison.Ordinal)}",
    "ASM.PresetAllMark|ASM.PresetKindMark||True|True");
Check($"{ListRule}: окно особого списка не показывает пресет другого списка — CanApply: свой список и Kind — да, чужой список — нет",
    $"{Flag(specialBrowser, "CanApply", ownList)} {Flag(specialBrowser, "CanApply", foreignList)} {Flag(specialBrowser, "CanApply", kindRow)}", "True False True");

Console.WriteLine("имя файла: фильтр символов, лимит 40, данные для сохранения");
string? Filter(string name) => (string?)saveRowType.GetMethod("FilterFileName", Static)!.Invoke(null, [name]);
// Every printable character of the game's list and one control character, the tab: the platform's own (: * ? " < > | / \ and the
// tab, one of its 32 control characters) and the game's constant tail (/\{}<>:*|!@#$%^&*?; eight characters are in both parts,
// / \ < > : * | ?). The other 31 control characters of the platform's list are not in the sample.
var filtered = Filter("a:b*c?d\"e<f>g|h{i}j!k@l#m$n%o^p&q/r\\y\tsz");
Check($"{NameRule}: FilterFileName убирает каждый печатный символ списка недопустимых игры и один управляющий — таб, держит прочие",
    $"{filtered}|{filtered!.All(c => !GenText.GetInvalidFilenameCharacters().Contains(c))}", "abcdefghijklmnopqrysz|True");
var clean = Filter("clean name");
Check($"{NameRule}: чистое имя возвращается тем же объектом", ReferenceEquals(clean, "clean name"), true);
Check($"{NameRule}: лимит имени — 40 (лимит ванили)", saveRowType.GetField("MaxNameLength", Static)!.GetRawConstantValue(), 40);
Check($"{NameRule}: HasData окон, которым нечего сохранять, — ложь: вида, списка, особого списка, всех настроек",
    $"{HasData(kindBrowser)} {HasData(listBrowser)} {HasData(specialBrowser)} {HasData(allBrowser)}", "False False False False");
Check($"{OverwriteRule}: перезапись без данных — ложь и для пресета своего скоупа", Flag(kindBrowser, "CanOverwrite", kindRow), false);
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
cowSettings.prioritySettings.Add(RuleBucket.AdultMale, new BondPriorityRule());
specialHasData = true;
Check($"{NameRule}: HasData окон с данными — истина: у всех четырёх",
    $"{HasData(kindBrowser)} {HasData(listBrowser)} {HasData(specialBrowser)} {HasData(allBrowser)}", "True True True True");

Console.WriteLine("перезапись: только своего скоупа окна (и своей корзины / списка), при наличии данных");
Check($"{OverwriteRule}: окно вида — перезаписать можно пресет своего скоупа (Kind), пресет All — нет",
    $"{Flag(kindBrowser, "CanOverwrite", kindRow)} {Flag(kindBrowser, "CanOverwrite", allRow)}", "True False");
Check($"{OverwriteRule}: окно списка — только пресет своей корзины: чужая корзина, Kind и All — нет",
    $"{Flag(listBrowser, "CanOverwrite", ownBucket)} {Flag(listBrowser, "CanOverwrite", otherBucket)} {Flag(listBrowser, "CanOverwrite", kindRow)} {Flag(listBrowser, "CanOverwrite", allRow)}",
    "True False False False");
Check($"{OverwriteRule}: окно особого списка — пресет своего скоупа (SpecialList), пресет Kind — нет",
    $"{Flag(specialBrowser, "CanOverwrite", ownList)} {Flag(specialBrowser, "CanOverwrite", kindRow)}", "True False");
Check($"{OverwriteRule}: окно всех настроек — базовое правило окна: перезапись есть при данных", Flag(allBrowser, "CanOverwrite", allRow), true);

Console.WriteLine("удаление: только своего скоупа и уже");
Check($"{DeleteRule}: окно вида — удалить можно пресет своего скоупа, пресет All — нет", $"{Flag(kindBrowser, "CanDelete", kindRow)} {Flag(kindBrowser, "CanDelete", allRow)}", "True False");
Check($"{DeleteRule}: окно списка — своего скоупа; Kind и All — нет",
    $"{Flag(listBrowser, "CanDelete", ownBucket)} {Flag(listBrowser, "CanDelete", kindRow)} {Flag(listBrowser, "CanDelete", allRow)}", "True False False");
Check($"{DeleteRule}: окно особого списка — своего скоупа; Kind — нет", $"{Flag(specialBrowser, "CanDelete", ownList)} {Flag(specialBrowser, "CanDelete", kindRow)}", "True False");
Check($"{DeleteRule}: окно всех настроек — пресет All удалить можно (базовое правило окна)", Flag(allBrowser, "CanDelete", allRow), true);
Check($"{DeleteRule}: удалить можно пресет не шире окна — из окна вида пресет Kind да, пресет All нет; из окна всех настроек — All да", $"{kindRow.DeletableFrom(PresetScope.Kind)} {allRow.DeletableFrom(PresetScope.Kind)} {allRow.DeletableFrom(PresetScope.All)}", "True False True");

Console.WriteLine("вид без пола: окно списка его корзин");
var titleField = typeof(Window).GetField("optionalTitle", Any)!;
var sexlessList = new Dialog_KindPrioritiesListPresetBrowser(lumen, RuleBucket.AdultSexless, lumenSettings.prioritySettings);
Check($"{SexlessRule}: заголовок окна списка вида без пола называет его корзину — «Взрослые»", (string?)titleField.GetValue(sexlessList), "ASM.CondPresetTitle[ASM.Adults]");
Check($"{SexlessRule}: метки его корзин — «Взрослые» и «Молодые»",
    $"{Text(sexlessList, "GetRowMark", CountingBrowser.Entry("Adults", 1, PresetScope.PriorityList, "AdultSexless"))}|{Text(sexlessList, "GetRowMark", CountingBrowser.Entry("Young", 2, PresetScope.PriorityList, "YoungSexless"))}",
    "ASM.Adults|ASM.Young");
Check($"{SexlessRule}: та же корзина в окне списка вида с полом именуется «Взрослые самцы»", Text(listBrowser, "GetRowMark", ownBucket), "ASM.AdultMales");

Console.WriteLine("нет среза: окно вида");
var noSliceText = PresetSerializer.Serialize(new V2AllKindsPresetConverter().ToFile(new AllKindsPreset { Kinds = [new KindPreset { AnimalDefName = "Lumen" }] }, PresetScope.All));
var sliceText = PresetSerializer.Serialize(new V2AllKindsPresetConverter().ToFile(new AllKindsPreset { Kinds = [new KindPreset { AnimalDefName = "Cow", Preferences = new PreferenceSettingsPreset { FemalePref = SlaughterPreference.YoungestFirst } }] }, PresetScope.All));
var sliceFiles = Path.Combine(Path.GetTempPath(), "asm-preset-browser-check", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(sliceFiles);
PresetEntry SliceEntry(string name, string text)
{
    var path = Path.Combine(sliceFiles, name + ".xml");
    File.WriteAllText(path, text);
    return new PresetEntry { name = name, path = path, scope = PresetScope.All };
}
var listsBefore = $"{Lists(cowSettings)}|{cowSettings.preferenceSettings.femalePref}";
Check($"{SliceRule}: Apply окна вида для пресета без среза этого вида — ложь", (bool)browserType.GetMethod("Apply", Private)!.Invoke(kindBrowser, [SliceEntry("No slice", noSliceText)])!, false);
Check($"{SliceRule}: настройки при этом прежние", $"{Lists(cowSettings)}|{cowSettings.preferenceSettings.femalePref}", listsBefore);
Check($"{SliceRule}: а пресет со срезом — истина, и настройки вида из него",
    ((bool)browserType.GetMethod("Apply", Private)!.Invoke(kindBrowser, [SliceEntry("With slice", sliceText)])!, cowSettings.preferenceSettings.femalePref), (true, SlaughterPreference.YoungestFirst));

// ---- ASM-0010: the rule «Выбор источника загрузки» on the real windows: the question of a Load of a preset of a broader
// scope carries the rows of the choice of the source. The windows stand on the stand-in's window stack before the asking, as the
// browser above; the choice is made by the row's own step (Select) — the one a menu item calls; the files are written to the
// temp folder, as the no-slice ones. Not here: the drawing of the rows and the button, the float menu and the clicks — the game.
Console.WriteLine("выбор источника загрузки: вопрос загрузки пресета более широкого скоупа");
const string SourceRule = "Выбор источника загрузки";
var askLoadStep = browserType.GetMethod("AskLoad", Private)!;
var boar = Kind("Boar");
var hen = Kind("Hen");

string AllText(params KindPreset[] slices) => PresetSerializer.Serialize(new V2AllKindsPresetConverter().ToFile(new AllKindsPreset { Kinds = [.. slices] }, PresetScope.All));
string KindText(KindPreset slice) => PresetSerializer.Serialize(new V2KindPresetConverter().ToFile(slice, PresetScope.Kind));
PresetEntry SourceFile(string name, PresetScope scope, string text)
{
    var path = Path.Combine(sliceFiles, name + ".xml");
    File.WriteAllText(path, text);
    return new PresetEntry { name = name, path = path, scope = scope };
}

// A slice with the age direction of its females as given (it tells the slices apart after a load), as many bond rules in the
// buckets given, a protection rule keeping as many pawns as given and — or — a force-cull rule.
PrioritySettingsPreset Rules(params (RuleBucket Bucket, int Rules)[] lists)
{
    var priorities = new PrioritySettingsPreset();

    foreach (var (bucket, rules) in lists)
    {
        priorities.SetBucket(bucket, Enumerable.Repeat(new BondRulePreset(), rules).Cast<BasePriorityRulePreset>().ToList());
    }

    return priorities;
}
KindPreset Slice(string defName, PrioritySettingsPreset? priorities = null, int protectKeep = 0, bool cull = false, SlaughterPreference females = SlaughterPreference.OldestFirst) => new()
{
    AnimalDefName = defName,
    Preferences = new PreferenceSettingsPreset { FemalePref = females },
    Priorities = priorities ?? new PrioritySettingsPreset(),
    ProtectRules = protectKeep > 0 ? [new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = true }, KeepCount = protectKeep }] : [],
    ForceCullRules = cull ? [new ConditionCullRulePreset { Condition = new PregnancyConditionPreset { Has = true } }] : []
};

// The real windows: the kind's (built above), the list of the adult males and of the adult females, and the special list with
// the delegates of its section.
var maleTitle = KindPrioritySettings.GetTitle(cow, RuleBucket.AdultMale);
var femaleTitle = KindPrioritySettings.GetTitle(cow, RuleBucket.AdultFemale);
var sexlessTitle = KindPrioritySettings.GetTitle(cow, RuleBucket.AdultSexless);
var youngMaleTitle = KindPrioritySettings.GetTitle(cow, RuleBucket.YoungMale);
var youngFemaleTitle = KindPrioritySettings.GetTitle(cow, RuleBucket.YoungFemale);
var youngSexlessTitle = KindPrioritySettings.GetTitle(cow, RuleBucket.YoungSexless);
// A rule's label and the mark of an empty list as the stand-in's translation gives them.
const string Bond = "ASM.CondBondMissing";
const string Preg = "ASM.CondPregnantHas";
string Empty(object title) => $"ASM.LoadSourceEmptyList[{title}]";
// The buckets of a kind's row as the list shows them: each by its title — or the mark of an empty list —, the
// rules of the bucket as so many rule rows after it, the mark before the title of the chosen one.
string BucketRows(params (string Mark, object Title, object[] Rules)[] buckets) => string.Join("|",
    buckets.Select(b => $"{b.Mark}{b.Title}" + string.Concat(b.Rules.Select(r => $"|{r}"))));
(string Mark, object Title, object[] Rules) B(string mark, object title, params object[] rules) => (mark, title, rules);
string CowBuckets(string mark) => BucketRows(B(mark, maleTitle, Bond), B("", Empty(youngMaleTitle)), B("", femaleTitle, Bond, Bond), B("", Empty(youngFemaleTitle)));
string HenBuckets(string mark) => BucketRows(B(mark, Empty(maleTitle)), B("", Empty(youngMaleTitle)), B("", Empty(femaleTitle)), B("", Empty(youngFemaleTitle)));
string LumenBuckets(string mark, string sexlessMark) => BucketRows(B(sexlessMark, sexlessTitle, Bond, Bond, Bond), B("", Empty(youngSexlessTitle)));
string ManyCowBuckets(string mark) => BucketRows(B(mark, maleTitle, Bond), B("", Empty(youngMaleTitle)), B("", Empty(femaleTitle)), B("", Empty(youngFemaleTitle)));
string HenOpen(string mark) => BucketRows(B(mark, Empty(maleTitle)), B("", Empty(youngMaleTitle)), B("", femaleTitle, Bond), B("", Empty(youngFemaleTitle)));
var maleBrowser = new Dialog_KindPrioritiesListPresetBrowser(cow, RuleBucket.AdultMale, cowSettings.prioritySettings);
var femaleBrowser = new Dialog_KindPrioritiesListPresetBrowser(cow, RuleBucket.AdultFemale, cowSettings.prioritySettings);
var protect = cowSettings.specialRules.protectRules;
var protectBrowser = new Dialog_SpecialSettingsListPresetBrowser(cow, "ASM.PresetTitleKeep", SpecialListKind.Protect, _ => { },
    (e, kindName, allowEmpty) => PresetRepository.ReadSpecialList(e, cow, SpecialListKind.Protect, kindName, allowEmpty) is { } dto && protect.FromPreset(dto, cow),
    () => protect.HasRules);

// The window alone on the stack, its folders read once — as its opening reads them; the lists it read stay at hand, to tell a re-read.
Dialog_PresetBrowser Open(Dialog_PresetBrowser window)
{
    Find.WindowStack.Windows.Clear();
    reloadEntries!.Invoke(window, []);
    Find.WindowStack.Windows.Add(window);
    return window;
}
List<PresetEntry>? ListsRead(Dialog_PresetBrowser window, PresetScope scope)
{
    ((Dictionary<PresetScope, List<PresetEntry>>)entriesField.GetValue(window)!).TryGetValue(scope, out var lists);
    return lists;
}
// The press of the row's Load: the question it opened, on top of the window.
Dialog_MessageBox PressLoad(Dialog_PresetBrowser window, PresetEntry entry)
{
    askLoadStep.Invoke(window, [entry]);
    return Find.WindowStack.Windows.OfType<Dialog_MessageBox>().Last();
}
PresetLoadChoice? ChoiceOf(Dialog_MessageBox? question) => question as Dialog_ConfirmPresetLoad is { Choice: { } choice } ? choice : null;
// The pressing of the row's Load: the question it opened, on top of the window — or none, when the load asked nothing.
Dialog_MessageBox? AskLoad(Dialog_PresetBrowser window, PresetEntry entry)
{
    askLoadStep.Invoke(window, [entry]);
    return Find.WindowStack.Windows.OfType<Dialog_MessageBox>().LastOrDefault();
}
// A kind's name with the count of its non-empty buckets as the stand-in's translation gives it.
string Count(string label, int count) => $"ASM.LoadSourceKindBuckets[{label}, {count}]";
string Labels(IEnumerable<PresetLoadRow>? rows) => rows is null ? "" : string.Join("|", rows.Select(row => row.Label.ToString()));
// The list of a question as text: the rows shown in their order — «*» the chosen one, «-» an open kind's row, «+» a folded one.
string List(PresetLoadChoice? choice) => choice is null ? "" : string.Join("|", choice.Rows.Select(row => (row.IsChosen ? "*" : "") + (row.IsFoldable ? (row.IsExpanded ? "-" : "+") : "") + row.Label));
string Source(PresetLoadChoice choice) => $"{choice.Source.KindDefName ?? "null"}|{choice.Source.Bucket?.ToString() ?? "null"}";
// The settings of the target as the loads below change them: the females' age direction, the rule lists of the buckets, the protection list.
string CowState() => $"{cowSettings.preferenceSettings.femalePref}|{Lists(cowSettings)}|{protect.Count}|{string.Join(",", protect.ToPreset().Rules.OfType<ConditionProtectRulePreset>().Select(rule => rule.KeepCount))}";
// The size of the question and its list in the inner rect of the game's box (Dialog_MessageBox: 640 × 460, the inner rect 18 less at every side; the buttons — the last 35 of the rect, its text's rect 5 above them); the text's height measured as the window measures it.
void CheckLayout(string name, Dialog_MessageBox question, int rows)
{
    var size = question.InitialSize;
    var box = new Dialog_MessageBox("A plain warning").InitialSize;
    var inRect = new Rect(0f, 0f, 640f - 2f * 18f, 460f - 2f * 18f);
    var window = (Dialog_ConfirmPresetLoad)question;
    var list = window.GetListRect(inRect);
    var rects = window.GetRowRects(inRect);
    var font = Verse.Text.Font;
    Verse.Text.Font = GameFont.Small;
    var textHeight = Verse.Text.CalcHeight(question.text.ToString(), 640f - 2f * 18f - UIConstants.ScrollbarWidth);
    Verse.Text.Font = font;
    var apart = true;
    var indented = true;

    for (var i = 1; i < rects.Count; i++)
    {
        apart &= rects[i].yMin >= rects[i - 1].yMax;
    }

    for (var i = 0; i < rects.Count; i++)
    {
        // Round 6 of ASM-0010: the step of a row by its place in the list — a kind's row 0, the row under a kind 1, the rule under a bucket 2 —
        // not by the row's own Depth: a wrong Depth of the rows must fail here too.
        var row = window.Choice.Rows[i];
        var step = window.Choice.Kinds.Contains(row) ? 0 : window.Choice.Kinds.Any(kind => kind.Rows.Contains(row)) ? 1 : 2;

        indented &= Math.Abs(rects[i].xMin - list.xMin - Dialog_ConfirmPresetLoad.RowIndent * step) < 0.01f && Math.Abs(rects[i].height - Dialog_ConfirmPresetLoad.RowHeight) < 0.01f;
    }

    Check($"{SourceRule}: размер и раскладка {name} — размер как у простого предупреждения игры; список под текстом на промежутке и выше кнопок; прямоугольники по числу показанных строк, строки не пересекаются, каждая строки высотой, корзины — в уступ, строки вида — у края, правила — ещё ступенем (отступ по месту строки: 0, 1, 2)",
        (size.x == box.x && size.y == box.y, rects.Count, list.yMin - textHeight, list.yMax <= inRect.yMax - 35f, list.height > 0f, apart, indented), (true, rows, 10f, true, true, true, true));
}

// The window of a kind, an All preset with five kinds — one of them (Zebra) a defName the game does not know, listed in the file out of order.
var five = SourceFile("Five", PresetScope.All, AllText(Slice("Zebra"), Slice("Hen", females: SlaughterPreference.YoungestFirst, protectKeep: 5), Slice("Cow"), Slice("Lumen", cull: true), Slice("Boar")));
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.OldestFirst);
Messages.Shown.Clear();
Open(kindBrowser);
var fiveQuestion = PressLoad(kindBrowser, five);
var fiveChoice = ChoiceOf(fiveQuestion);
Check($"{SourceRule}: окно вида, All с пятью видами — вопрос со списком открыт: одно окно вопроса поверх окна пресетов; список — всё, что есть в пресете: каждый вид по имени с радиокнопкой, под выбранным видом — его списки чекбоксами, все включены, правил у списков нет; вид без полов — с пометкой «списки остаются прежними», его списки без чекбоксов и приглушены (раунд 9); выбран текущий вид, включена одна строка; источник — Cow",
    (Find.WindowStack.Windows.Count, Find.WindowStack.Windows[0] == kindBrowser, Find.WindowStack.Windows[^1] == fiveQuestion, fiveQuestion is Dialog_ConfirmPresetLoad, fiveChoice?.Kinds.Count ?? -1, Labels(fiveChoice?.Kinds), fiveChoice?.Rows.Count ?? -1,
        fiveChoice?.Kinds.All(kind => kind.IsChoosable && !kind.IsFoldable && kind.Depth == 0 && kind.Rows.Count > 0 && kind.Rows.All(list => list.Depth == 1 && list.Count == 0 && list.IsCheckable == kind.Rows[0].IsCheckable && (list.IsCheckable ? list.IsChecked : list.IsMuted))) ?? false, fiveChoice?.Chosen?.Label.ToString(), fiveChoice?.Kinds.Count(kind => kind.IsChosen) ?? -1,
        fiveChoice is null ? "" : Source(fiveChoice)),
    (2, true, true, true, 5, $"{boar.LabelCap}|{cow.LabelCap}|{hen.LabelCap}|{GetKeptMark(lumen.LabelCap)}|Zebra", 9, true, cow.LabelCap.ToString(), 1, "Cow|null"));
Check($"{SourceRule}: кнопки и поля вопроса со списком — как у вопроса без выбора: «Загрузить» и «Нет»; «Нет» без действия своего; крестик закрывает; Esc — отказ с пустым действием; Enter без действия; текст называет пресет и цель",
    $"{fiveQuestion.buttonAText}|{fiveQuestion.buttonBText}|{fiveQuestion.buttonBAction == null}|{fiveQuestion.doCloseX}|{fiveQuestion.cancelAction != null}|{fiveQuestion.acceptAction == null}|{fiveQuestion.text.ToString()}",
    $"ASM.LoadPreset|ASM.No|True|True|True|True|{"ASM.ConfirmLoadPreset".Translate(five.name, "ASM.LoadTargetKind".Translate(cow.LabelCap))}");
CheckLayout("окна вида", fiveQuestion, 9);
fiveChoice!.Select(fiveChoice.Kinds[2]);
Check($"{SourceRule}: кнопка строки «Hen» выбирает её — включена одна строка (Hen), прежняя выключена; источник: Hen",
    (fiveChoice.Kinds.Count(kind => kind.IsChosen), fiveChoice.Kinds[1].IsChosen, fiveChoice.Kinds[2].IsChosen, Source(fiveChoice)), (1, false, true, "Hen|null"));
fiveChoice.Select(fiveChoice.Kinds[2]);
Check($"{SourceRule}: кнопка уже выбранной строки ничего не меняет", (fiveChoice.Kinds.Count(kind => kind.IsChosen), Source(fiveChoice)), (1, "Hen|null"));
var fiveLists = ListsRead(kindBrowser, PresetScope.All);
fiveQuestion.buttonAAction?.Invoke();
fiveQuestion.Close();
Check($"{SourceRule}: «Загрузить» в вопросе со списком закрывает его, применяет настройки из среза выбранного вида, читает папки снова и сообщает «Пресет загружен»",
    (Find.WindowStack.Windows.Contains(fiveQuestion), cowSettings.preferenceSettings.femalePref, ReferenceEquals(ListsRead(kindBrowser, PresetScope.All), fiveLists), string.Join("|", Messages.Shown)),
    (false, SlaughterPreference.YoungestFirst, false, "ASM.PresetLoaded"));

// All without the current kind: the first by name is chosen, and the load goes — the slice of that kind.
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
Messages.Shown.Clear();
var two = SourceFile("Two", PresetScope.All, AllText(Slice("Hen", females: SlaughterPreference.YoungestFirst), Slice("Boar")));
Open(kindBrowser);
var twoChoice = ChoiceOf(PressLoad(kindBrowser, two));
Check($"{SourceRule}: All без текущего вида — выбран первый по имени (Boar)", (Labels(twoChoice?.Kinds), twoChoice?.Chosen?.Label.ToString(), twoChoice is null ? "" : Source(twoChoice)), ($"{boar.LabelCap}|{hen.LabelCap}", boar.LabelCap.ToString(), "Boar|null"));
var twoQuestion = PressLoad(kindBrowser, two);
twoQuestion.buttonAAction?.Invoke();
twoQuestion.Close();
Check($"{SourceRule}: подтверждение загружает срез первого вида — настройки из пресета Boar, сообщение «Пресет загружен»", (cowSettings.preferenceSettings.femalePref, string.Join("|", Messages.Shown)), (SlaughterPreference.OldestFirst, "ASM.PresetLoaded"));

// All with one kind: one row with its radio on, and the kind's lists under it — checkboxes, all on (round 8).
var one = SourceFile("One", PresetScope.All, AllText(Slice("Cow")));
Open(kindBrowser);
var oneChoice = ChoiceOf(PressLoad(kindBrowser, one));
Check($"{SourceRule}: All с одним видом — одна строка с кнопкой, включена; под ней списки вида чекбоксами, все включены", (oneChoice?.Rows.Count ?? -1, oneChoice?.Kinds[0].IsChoosable ?? false, oneChoice?.Kinds[0].IsChosen ?? false, oneChoice?.Kinds[0].Label.ToString(), oneChoice?.Kinds[0].Rows.All(list => list.IsCheckable && list.IsChecked) ?? false), (5, true, true, cow.LabelCap.ToString(), true));
Find.WindowStack.Windows.Clear();

// All without a single readable kind: no question at all — the load reports the no-slice at once (nothing to choose, nothing to load).
var nobody = SourceFile("Nobody", PresetScope.All, AllText());
var stateBeforeNobody = CowState();
var listsBeforeNobody = ListsRead(kindBrowser, PresetScope.All);
Messages.Shown.Clear();
Open(kindBrowser);
var nobodyQuestion = AskLoad(kindBrowser, nobody);
Check($"{SourceRule}: All без единого читаемого вида — вопроса нет: ни окна со списком, ни окна игры; папки прочитаны снова и сразу сообщено «нет среза»",
    (nobodyQuestion is null, Find.WindowStack.Windows.Count, Find.WindowStack.Windows[^1] == kindBrowser, !ReferenceEquals(ListsRead(kindBrowser, PresetScope.All), listsBeforeNobody), string.Join("|", Messages.Shown), CowState() == stateBeforeNobody),
    (true, 1, true, true, $"ASM.PresetNoSlice[{cow.LabelCap}]", true));

// The window of the list of the adult males, a Kind preset with rules in two buckets: the kind's row, open, with its buckets under it.
var listKind = SourceFile("ListKind", PresetScope.Kind, KindText(Slice("Cow",  Rules((RuleBucket.AdultMale, 1), (RuleBucket.AdultFemale, 2)))));
Messages.Shown.Clear();
Open(maleBrowser);
var listKindQuestion = PressLoad(maleBrowser, listKind);
var listKindChoice = ChoiceOf(listKindQuestion);
Check($"{SourceRule}: окно списка, пресет Kind с правилами в двух корзинах — список: строка вида с числом непустых корзин, открыта; под ней все корзины окна по заголовку, пустые с пометкой пустого списка, правила каждой корзины под её строкой, у каждой корзины кнопка; включена текущая корзина",
    (listKindQuestion is Dialog_ConfirmPresetLoad, listKindChoice?.Kinds.Count ?? -1, listKindChoice?.Kinds[0].Label.ToString(), listKindChoice?.Kinds[0].Count ?? -1, List(listKindChoice), listKindChoice?.Kinds[0].IsChoosable ?? false,
        listKindChoice?.Kinds[0].Rows.All(bucket => bucket.IsChoosable && bucket.Depth == 1) ?? false, listKindChoice?.Kinds.Count(kind => kind.IsChosen) ?? -1, listKindChoice is null ? "" : Source(listKindChoice)),
    (true, 1, $"{Count(cow.LabelCap, 2)}", 4, $"-{Count(cow.LabelCap, 2)}|{CowBuckets("*")}", false, true, 0, "Cow|AdultMale"));
CheckLayout("окна списка с пресетом Kind", listKindQuestion, 8);
listKindChoice!.Select(listKindChoice.Kinds[0].Rows[2]);
Check($"{SourceRule}: кнопка корзины «AdultFemale» выбирает её — включена одна строка; источник: AdultFemale пресета Kind",
    (List(listKindChoice), listKindChoice.Rows.Count(row => row.IsChosen), Source(listKindChoice)), ($"-{Count(cow.LabelCap, 2)}|{CowBuckets("*").Replace("*" + maleTitle, maleTitle).Replace("|" + femaleTitle, "|*" + femaleTitle)}", 1, "Cow|AdultFemale"));
listKindQuestion.buttonAAction?.Invoke();
listKindQuestion.Close();
Check($"{SourceRule}: подтверждение — в AdultMale вида приходит список AdultFemale пресета (2 правила), сообщение «Пресет загружен»", (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, string.Join("|", Messages.Shown)), (2, "ASM.PresetLoaded"));

// The same preset in the window of another bucket: the current bucket's row is on though it is not the first.
Find.WindowStack.Windows.Clear();
Open(femaleBrowser);
var femaleChoice = ChoiceOf(PressLoad(femaleBrowser, listKind));
Check($"{SourceRule}: окно списка другой корзины — включена текущая корзина, хотя она не первая", (femaleChoice?.Chosen?.Label.ToString(), femaleChoice is null ? "" : Source(femaleChoice)), (femaleTitle.ToString(), "Cow|AdultFemale"));
Find.WindowStack.Windows.Clear();

// The window of the list of the adult males, an All preset: a kind's row with the count of its non-empty buckets per kind, the buckets under it.
var listAll = SourceFile("ListAll", PresetScope.All, AllText(Slice("Hen"), Slice("Lumen",  Rules((RuleBucket.AdultSexless, 3))), Slice("Cow",  Rules((RuleBucket.AdultMale, 1), (RuleBucket.AdultFemale, 2)))));
Messages.Shown.Clear();
Open(maleBrowser);
var listAllQuestion = PressLoad(maleBrowser, listAll);
var listAllChoice = ChoiceOf(listAllQuestion);
Check($"{SourceRule}: окно списка, All с правилами у двух видов — список: строка каждого вида пресета с числом непустых корзин, вид со всеми списками пустыми тоже, с нулём; видов немного — все три открыты, у каждой — все корзины окна, пустые с пометкой, правила под своими корзинами; включены текущие вид и корзина",
    (listAllChoice?.Kinds.Count ?? -1, Labels(listAllChoice?.Kinds), string.Join(",", listAllChoice?.Kinds.Select(kind => kind.Count) ?? []), List(listAllChoice), listAllChoice?.Rows.Count(row => row.IsChosen) ?? -1, listAllChoice is null ? "" : Source(listAllChoice)),
    (3, $"{Count(cow.LabelCap, 2)}|{Count(hen.LabelCap, 0)}|{Count(lumen.LabelCap, 1)}", "4,4,2", $"-{Count(cow.LabelCap, 2)}|{CowBuckets("*")}|-{Count(hen.LabelCap, 0)}|{HenBuckets("")}|-{Count(lumen.LabelCap, 1)}|{LumenBuckets("", "")}", 1, "Cow|AdultMale"));
CheckLayout("окна списка с пресетом All", listAllQuestion, 19);
listAllChoice!.Toggle(listAllChoice.Kinds[0]);
Check($"{SourceRule}: клик по строке вида сворачивает её — корзины вида с их правилами ушли из списка, строка помечена свёрнутой, число корзин при имени; выбор прежний",
    (List(listAllChoice), listAllChoice.Kinds[0].IsExpanded, Source(listAllChoice), listAllChoice.Chosen?.IsChosen ?? false),
    ($"+{Count(cow.LabelCap, 2)}|-{Count(hen.LabelCap, 0)}|{HenBuckets("")}|-{Count(lumen.LabelCap, 1)}|{LumenBuckets("", "")}", false, "Cow|AdultMale", true));
listAllChoice.Toggle(listAllChoice.Kinds[0]);
Check($"{SourceRule}: второй клик разворачивает строку — корзины вида с их правилами на прежних местах",
    (List(listAllChoice), listAllChoice.Kinds[0].IsExpanded), ($"-{Count(cow.LabelCap, 2)}|{CowBuckets("*")}|-{Count(hen.LabelCap, 0)}|{HenBuckets("")}|-{Count(lumen.LabelCap, 1)}|{LumenBuckets("", "")}", true));
listAllChoice.Select(listAllChoice.Kinds[2].Rows[0]);
Check($"{SourceRule}: кнопка корзины «AdultSexless» вида Lumen выбирает её — включена одна строка, прежняя выключена; источник — Lumen и AdultSexless",
    (Source(listAllChoice), listAllChoice.Rows.Count(row => row.IsChosen), listAllChoice.Kinds[0].Rows[0].IsChosen, List(listAllChoice)),
    ("Lumen|AdultSexless", 1, false, $"-{Count(cow.LabelCap, 2)}|{CowBuckets("")}|-{Count(hen.LabelCap, 0)}|{HenBuckets("")}|-{Count(lumen.LabelCap, 1)}|{LumenBuckets("", "*")}"));
listAllChoice.Select(listAllChoice.Kinds[0]);
Check($"{SourceRule}: строка вида кнопки не имеет — её выбор ничего не меняет", (Source(listAllChoice), listAllChoice.Kinds[0].IsChosen, listAllChoice.Rows.Count(row => row.IsChosen)), ("Lumen|AdultSexless", false, 1));
listAllQuestion.buttonAAction?.Invoke();
listAllQuestion.Close();
Check($"{SourceRule}: подтверждение — в AdultMale Коровой приходят правила AdultSexless лума (3), сообщение «Пресет загружен»", (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, string.Join("|", Messages.Shown)), (3, "ASM.PresetLoaded"));

// Many kinds (more than four): only the chosen kind's row stands open, the others folded, each with the count of its non-empty buckets; a click opens one.
var zebra = "Zebra";
var many = SourceFile("Many", PresetScope.All, AllText(Slice("Zebra", Rules((RuleBucket.AdultMale, 1))), Slice("Hen", Rules((RuleBucket.AdultFemale, 1))), Slice("Cow", Rules((RuleBucket.AdultMale, 1))), Slice("Lumen", Rules((RuleBucket.AdultSexless, 1))),
    Slice("Boar", Rules((RuleBucket.AdultMale, 1), (RuleBucket.AdultFemale, 1), (RuleBucket.AdultSexless, 0)))));
Open(maleBrowser);
var manyChoice = ChoiceOf(PressLoad(maleBrowser, many));
var manyList = $"+{Count(boar.LabelCap, 2)}|-{Count(cow.LabelCap, 1)}|{ManyCowBuckets("*")}|+{Count(hen.LabelCap, 1)}|+{Count(lumen.LabelCap, 1)}|+{Count(zebra, 1)}";
Check($"{SourceRule}: видов много (пять) — открыта только строка выбранного вида, остальные свёрнуты; в имени вида — число непустых корзин, у вида со всеми списками пустыми — ноль",
    (manyChoice?.Kinds.Count ?? -1, List(manyChoice), manyChoice?.Kinds.Count(kind => kind.IsExpanded) ?? -1, string.Join(",", manyChoice?.Kinds.Select(kind => kind.Count) ?? [])), (5, manyList, 1, "4,4,4,2,6"));
CheckLayout("окна списка с пятью видами", PressLoad(maleBrowser, many), 10);
manyChoice!.Toggle(manyChoice.Kinds[2]);
Check($"{SourceRule}: клик по свёрнутой строке вида разворачивает её — её корзины с их правилами в списке под ней, открытых строк две",
    (List(manyChoice), manyChoice.Kinds.Count(kind => kind.IsExpanded)),
    ($"+{Count(boar.LabelCap, 2)}|-{Count(cow.LabelCap, 1)}|{ManyCowBuckets("*")}|-{Count(hen.LabelCap, 1)}|{HenOpen("")}|+{Count(lumen.LabelCap, 1)}|+{Count(zebra, 1)}", 2));
manyChoice.Toggle(manyChoice.Kinds[1]);
Check($"{SourceRule}: клик по строке выбранного вида сворачивает и её — выбранная корзина остаётся источником, хоть её строки в списке нет",
    (List(manyChoice), Source(manyChoice)),
    ($"+{Count(boar.LabelCap, 2)}|+{Count(cow.LabelCap, 1)}|-{Count(hen.LabelCap, 1)}|{HenOpen("")}|+{Count(lumen.LabelCap, 1)}|+{Count(zebra, 1)}", "Cow|AdultMale"));
Find.WindowStack.Windows.Clear();

// A Kind preset with empty lists — no rules in any list: the question is asked all the same (round 8, the owner's
// point 2) — every list of the kind stands with the mark of an empty list, the window's own one on, since nothing in the
// preset has rules; the confirming loads the empty list and clears the target's list.
var emptyKind = SourceFile("EmptyKind", PresetScope.Kind, KindText(Slice("Cow")));
cowSettings.prioritySettings.FromPreset([.. Enumerable.Repeat(new BondRulePreset(), 2).Cast<BasePriorityRulePreset>()], RuleBucket.AdultMale, cow);
Messages.Shown.Clear();
Open(maleBrowser);
var emptyQuestion = PressLoad(maleBrowser, emptyKind);
var emptyChoice = ChoiceOf(emptyQuestion);
Check($"{SourceRule}: окно списка, пресет Kind без единого непустого списка — вопрос открывается окном выбора: строка вида с нулём, под ней все корзины с пометкой пустого списка, включена текущая корзина (пустая — непустых в пресете нет)",
    (emptyQuestion is Dialog_ConfirmPresetLoad, List(emptyChoice), emptyChoice is null ? "" : Source(emptyChoice), cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count),
    (true, $"-{Count(cow.LabelCap, 0)}|{BucketRows(B("*", Empty(maleTitle)), B("", Empty(youngMaleTitle)), B("", Empty(femaleTitle)), B("", Empty(youngFemaleTitle)))}", "Cow|AdultMale", 2));
emptyQuestion.buttonAAction?.Invoke();
emptyQuestion.Close();
Check($"{SourceRule}: подтверждение вопроса о пресете без непустых списков — пустой список загружен: список корзины обнулен, сообщение «Пресет загружен»",
    (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, string.Join("|", Messages.Shown)), (0, "ASM.PresetLoaded"));
cowSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 3), (RuleBucket.YoungMale, 3), (RuleBucket.AdultFemale, 3), (RuleBucket.YoungFemale, 3)), cow);

// The window of the special list of the protection with the delegates of its section, an All preset: the kinds with a list of this type, each a row with a button.
var protectAll = SourceFile("ProtectAll", PresetScope.All, AllText(Slice("Lumen", cull: true), Slice("Hen", protectKeep: 5), Slice("Cow", protectKeep: 2)));
Messages.Shown.Clear();
Open(protectBrowser);
var protectQuestion = PressLoad(protectBrowser, protectAll);
var protectChoice = ChoiceOf(protectQuestion);
Check($"{SourceRule}: окно особого списка, All — все виды пресета по имени, правила списка этого типа под именем вида, пустой список вида — строкой с пометкой пустого списка без правил; у всех строк кнопка, включена Cow",
    (protectQuestion is Dialog_ConfirmPresetLoad, protectChoice?.Kinds.Count ?? -1, protectChoice?.Kinds is null ? "" : Labels(protectChoice.Kinds),
        protectChoice?.Kinds.All(kind => kind.IsChoosable) ?? false, protectChoice?.Kinds.Count(kind => kind.IsFoldable) ?? -1,
        protectChoice?.Kinds.SelectMany(kind => kind.Rows).All(rule => !rule.IsMuted && rule.Depth == 1 && rule.Label.ToString() == Preg) ?? false,
        protectChoice?.Chosen?.Label.ToString()),
    (true, 3, $"{cow.LabelCap}|{hen.LabelCap}|{Empty(lumen.LabelCap)}", true, 2, true, cow.LabelCap.ToString()));
CheckLayout("окна особого списка", protectQuestion, 5);
protectChoice!.Toggle(protectChoice.Kinds[0]);
Check($"{SourceRule}: клик по имени строки вида сворачивает её правила — кнопка не в имени, выбор прежний",
    (List(protectChoice), protectChoice.Kinds[0].IsExpanded, Source(protectChoice)), ($"*+{cow.LabelCap}|-{hen.LabelCap}|{Preg}|{Empty(lumen.LabelCap)}", false, "Cow|null"));
protectChoice.Toggle(protectChoice.Kinds[0]);
protectChoice!.Select(protectChoice.Kinds[1]);
protectQuestion.buttonAAction?.Invoke();
protectQuestion.Close();
Check($"{SourceRule}: подтверждение — список защиты вида получает правила выбранного вида (Hen), сообщение «Пресет загружен»", (protect.Count, string.Join(",", protect.ToPreset().Rules.OfType<ConditionProtectRulePreset>().Select(rule => rule.KeepCount)), string.Join("|", Messages.Shown)), (1, "5", "ASM.PresetLoaded"));

// Round 8 of ASM-0010: a Kind preset in the window of the kind, the own-scope list preset in a list's window and an All
// preset in the window of all settings are asked by the window of the choice with the list (the owner's points 1, 3 and 5)
// — not by the game's plain box any more; the kind's lists under its name, the preset's rules under the list's title, the
// kinds with their lists under their names (the checks of these windows are further below).
var protectKind = SourceFile("ProtectKind", PresetScope.Kind, KindText(Slice("Cow", protectKeep: 7)));
Find.WindowStack.Windows.Clear();
Open(kindBrowser);
Check($"{SourceRule}: окно вида, пресет своего скоупа (Kind) — вопрос окном выбора со списком (списки вида под именем), не простое окно игры", PressLoad(kindBrowser, protectKind).GetType() == typeof(Dialog_ConfirmPresetLoad), true);
Open(maleBrowser);
Check($"{SourceRule}: окно списка, пресет своей корзины (PriorityList), чей файл не читается — простое окно игры, как прежде: список показать не из чего, подтверждение сообщит «нет среза»", PressLoad(maleBrowser, ownBucket).GetType() == typeof(Dialog_MessageBox), true);
Open(allBrowser);
Check($"{SourceRule}: окно всех настроек, строка All — вопрос окном выбора со списком (виды с их списками), не простое окно игры", PressLoad(allBrowser, five).GetType() == typeof(Dialog_ConfirmPresetLoad), true);
Find.WindowStack.Windows.Clear();
Open(protectBrowser);
// Round 9 (R1): the window of a special list asks a Kind preset by the window of the choice, as a list's window asks a preset of its own scope — the checks are further below, «окно особого списка, пресет Kind — …».
Check($"{SourceRule}: окно особого списка, пресет Kind — вопрос окном выбора со списком (заголовок списка и правила пресета под ним), не простое окно игры", AskLoad(protectBrowser, protectKind)?.GetType() == typeof(Dialog_ConfirmPresetLoad), true);

// The refusals of the question with the list — «No», Esc, the cross: nothing is applied, the folders are not read again, nothing is reported.
Messages.Shown.Clear();
var stateBeforeRefusals = CowState();
Open(kindBrowser);
void RefuseChoice(string how, Action<Dialog_MessageBox> refusal)
{
    var question = PressLoad(kindBrowser, five);
    var lists = ListsRead(kindBrowser, PresetScope.All);
    refusal(question);
    Check($"{SourceRule}: отказ — {how}: вопрос со списком закрыт, ничего не применено, папки не перечитаны, сообщений нет",
        (Find.WindowStack.Windows.Contains(question), CowState() == stateBeforeRefusals, ReferenceEquals(ListsRead(kindBrowser, PresetScope.All), lists), Messages.Shown.Count), (false, true, true, 0));
}
RefuseChoice("кнопка «Нет»", b => { b.buttonBAction?.Invoke(); b.Close(); });
RefuseChoice("Esc", b => { b.cancelAction?.Invoke(); b.Close(); });
RefuseChoice("крестик", b => b.Close());

// The question with the list leaves with the window that asked it, without the close sound; its confirming, taken before and run
// after, applies nothing.
var outlivedChoice = PressLoad(kindBrowser, five);
var confirmingChoiceLater = outlivedChoice.buttonAAction;
var stateAtClose = CowState();
kindBrowser.Close(doCloseSound: false);
Check($"{SourceRule}: закрытие окна пресетов закрывает и его вопрос со списком — без звука закрытия",
    (Find.WindowStack.Windows.Contains(outlivedChoice), Find.WindowStack.Windows.Contains(kindBrowser), Find.WindowStack.Removals.Count(removal => removal.Window == outlivedChoice && !removal.Sound)), (false, false, 1));
Find.WindowStack.Windows.Add(new Dialog_MessageBox("Another window"));
confirmingChoiceLater?.Invoke();
Check($"{SourceRule}: подтверждение вопроса со списком, пережившего закрытие окна, ничего не применяет — ничего не применено, сообщений нет", (CowState() == stateAtClose, Messages.Shown.Count), (true, 0));
Find.WindowStack.Windows.Clear();

// An All preset with a slice that names no kind — the element is missing, empty or blank (the file is hand-made or damaged):
// the slice is skipped, as the applying of an All preset as a whole skips a kind the game does not know: no empty row
// in the list; the other kinds are offered and load. A kind the game does not know is not skipped: it is shown under its
// defName («Zebra» above) and its slice loads.
KindPreset Nameless(string? defName) => new()
{
    AnimalDefName = defName!,
    Preferences = new PreferenceSettingsPreset { FemalePref = SlaughterPreference.OldestFirst },
    Priorities = new PrioritySettingsPreset(),
    ProtectRules = [new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = true }, KeepCount = 9 }]
};
int NamelessOf(PresetEntry entry) => PresetRepository.ReadAllKindsSettings(entry)?.Kinds.Count(slice => string.IsNullOrWhiteSpace(slice.AnimalDefName)) ?? -1;

// Round 8 of ASM-0010: the asking of a question about a preset with a nameless slice must not throw — a build where it
// does fails the check below with a line, not the harness with a fall.
Dialog_MessageBox? AskLoadSafely(Dialog_PresetBrowser window, PresetEntry entry)
{
    try
    {
        return AskLoad(window, entry);
    }
    catch (Exception e)
    {
        Check($"{SourceRule}: построение вопроса о пресете с записью без имени вида в окне {window.GetType().Name} брошено ({e.GetType().Name}) — записи без имени пропускаются, окно строится", false, true);
        return null;
    }
}

var namelessOne = SourceFile("NamelessOne", PresetScope.All, AllText(Nameless(null), Slice("Hen", females: SlaughterPreference.YoungestFirst, protectKeep: 5), Slice("Cow"), Slice("Boar")));
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.OldestFirst);
Messages.Shown.Clear();
Open(kindBrowser);
var namelessOneQuestion = AskLoadSafely(kindBrowser, namelessOne);
var namelessOneChoice = ChoiceOf(namelessOneQuestion);
Check($"{SourceRule}: All, где у одной записи нет имени вида, — такой записи в списке нет: пустой строки нет, остальные виды по имени, включён текущий вид",
    (NamelessOf(namelessOne), namelessOneQuestion is Dialog_ConfirmPresetLoad, Labels(namelessOneChoice?.Kinds), namelessOneChoice?.Kinds.Any(kind => string.IsNullOrWhiteSpace(kind.Label.ToString())) ?? true, namelessOneChoice?.Chosen?.Label.ToString()),
    (1, true, $"{boar.LabelCap}|{cow.LabelCap}|{hen.LabelCap}", false, cow.LabelCap.ToString()));
namelessOneChoice!.Select(namelessOneChoice.Kinds[2]);
namelessOneQuestion!.buttonAAction?.Invoke();
namelessOneQuestion.Close();
Check($"{SourceRule}: выбор и загрузка работают и с такой записью в пресете — настройки из среза выбранного вида (Hen), сообщение «Пресет загружен»",
    (cowSettings.preferenceSettings.femalePref, string.Join("|", Messages.Shown)), (SlaughterPreference.YoungestFirst, "ASM.PresetLoaded"));

// An All preset of such slices only: no kind with a name in the windows of a kind, of a list and of a special list — no
// question anywhere, the no-slice at once, the settings as before. The asking goes through AskLoadSafely: a build that
// looks a nameless slice up by its name fails the check with a line (round 8, R2).
var namelessAll = SourceFile("NamelessAll", PresetScope.All, AllText(Nameless(null), Nameless(""), Nameless(" ")));
var stateBeforeNameless = CowState();
Messages.Shown.Clear();
Open(kindBrowser);
var namelessAllNoQuestion = AskLoadSafely(kindBrowser, namelessAll) is null && string.Join("|", Messages.Shown) == $"ASM.PresetNoSlice[{cow.LabelCap}]";
Open(maleBrowser);
var namelessListNoQuestion = AskLoadSafely(maleBrowser, namelessAll) is null;
Open(protectBrowser);
var namelessSpecialNoQuestion = AskLoadSafely(protectBrowser, namelessAll) is null;
Check($"{SourceRule}: All, где записей без имени вида только и есть, — вопроса нет в окнах вида, списка и особого списка, сразу «нет среза», настройки прежние (окно всех настроек — в проверке раунда 9 ниже)",
    (NamelessOf(namelessAll), namelessAllNoQuestion, namelessListNoQuestion, namelessSpecialNoQuestion, CowState() == stateBeforeNameless), (3, true, true, true, true));
Find.WindowStack.Windows.Clear();

// A preset with nothing to take from it — no rules in any list: round 8 asks it in the window of a kind (the whole
// slice) and in a list's window (every list stands with the mark of an empty one, the window's own on since nothing has
// rules — the confirming clears the target's list); the window of a special list does not ask it — at once «нет среза».
var nothing = SourceFile("Nothing", PresetScope.All, AllText(Slice("Cow"), Slice("Hen")));
var stateBeforeNothing = CowState();
Messages.Shown.Clear();
Open(kindBrowser);
var nothingKind = AskLoad(kindBrowser, nothing)?.GetType() == typeof(Dialog_ConfirmPresetLoad);
var nothingKindKept = CowState() == stateBeforeNothing;
Find.WindowStack.Windows.Clear();
Open(maleBrowser);
var nothingListQuestion = AskLoad(maleBrowser, nothing);
var nothingListChoice = ChoiceOf(nothingListQuestion);
Messages.Shown.Clear();
nothingListQuestion?.buttonAAction?.Invoke();
var nothingListMessages = string.Join("|", Messages.Shown);
Find.WindowStack.Windows.Clear();
Open(protectBrowser);
var nothingSpecial = AskLoad(protectBrowser, nothing) is null;
Check($"{SourceRule}: All, где во всех списках нужного типа нет правил, — окно вида спрашивает его списком (загрузка целого среза, пустые корзины ей не мешают; настройки прежде целика не менялись); окно списка спрашивает окном выбора: обе строки вида с нулём, под открытой все корзины с пометкой пустого списка, включена текущая корзина, подтверждение обнуляет список корзины; окно особого списка с раунда 9 спрашивает его окном выбора (проверка «окно особого списка, ни у одного вида…» ниже)",
    (nothingKind, nothingKindKept, nothingListQuestion is Dialog_ConfirmPresetLoad, Labels(nothingListChoice?.Kinds), nothingListChoice is null ? "" : Source(nothingListChoice), cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, nothingListMessages, AskLoad(protectBrowser, nothing) is Dialog_ConfirmPresetLoad),
    (true, true, true, $"{Count(cow.LabelCap, 0)}|{Count(hen.LabelCap, 0)}", "Cow|AdultMale", 0, "ASM.PresetLoaded", true));
cowSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 3), (RuleBucket.YoungMale, 3), (RuleBucket.AdultFemale, 3), (RuleBucket.YoungFemale, 3)), cow);
Find.WindowStack.Windows.Clear();

// The rules of the preset's lists in the window: a rule under its list's row, two steps in; a rule that does not fit
// the window's own bucket stands muted — the pregnancy rule of the females' list in the window of the males' list —,
// the rules that fit stand in the usual color.
// The muted rule of a special list: the pregnancy rule does not work for a kind without sexes — in the window of
// its protection list it stands muted (it would not load).
var lumenProtect = lumenSettings.specialRules.protectRules;
var lumenProtectBrowser = new Dialog_SpecialSettingsListPresetBrowser(lumen, "ASM.PresetTitleKeep", SpecialListKind.Protect, _ => { },
    (e, kindName, allowEmpty) => PresetRepository.ReadSpecialList(e, lumen, SpecialListKind.Protect, kindName, allowEmpty) is { } dto && lumenProtect.FromPreset(dto, lumen),
    () => lumenProtect.HasRules);
var lumenMutedChoice = ChoiceOf(PressLoad(Open(lumenProtectBrowser), SourceFile("LumenProtect", PresetScope.All, AllText(Slice("Cow", protectKeep: 2)))));
Check($"{SourceRule}: правило особого списка, не работающее для животных вида, приглушено (беременные в защите вида без полов), работающее — обычным",
    (lumenMutedChoice!.Kinds.Count, lumenMutedChoice.Kinds[0].Rows.Single().Label.ToString(), lumenMutedChoice.Kinds[0].Rows.Single().IsMuted),
    (1, Preg, true));
Find.WindowStack.Windows.Clear();

var mutedPriorities = new PrioritySettingsPreset();
mutedPriorities.SetBucket(RuleBucket.AdultMale, [new BondRulePreset()]);
mutedPriorities.SetBucket(RuleBucket.AdultFemale, [new PregnancyRulePreset { Has = true }]);
var mutedChoice = ChoiceOf(PressLoad(Open(maleBrowser), SourceFile("Muted", PresetScope.All, AllText(Slice("Cow", mutedPriorities)))));
var mutedRows = mutedChoice!.Kinds[0].Rows;
Check($"{SourceRule}: правила списков пресета в окне вопроса — под строкой своей корзины, на две ступени в уступ; правило, которое в корзину окна не попадёт, приглушено (беременные в списке самцов), подходящее — в обычном",
    (List(mutedChoice), mutedChoice.Chosen?.Label.ToString(), mutedRows[0].Rows.Single().Label.ToString(), mutedRows[0].Rows.Single().IsMuted,
        mutedRows[2].Rows.Single().Label.ToString(), mutedRows[2].Rows.Single().IsMuted),
    ($"-{Count(cow.LabelCap, 2)}|{BucketRows(B("*", maleTitle, Bond), B("", Empty(youngMaleTitle)), B("", femaleTitle, Preg), B("", Empty(youngFemaleTitle)))}", maleTitle.ToString(), Bond, false, Preg, true));
Check($"{SourceRule}: отступ строк правил списков — значением: корзины на ступень под строкой вида (Depth 1), правила под корзиной — ещё на ступень (Depth 2)",
    (string.Join(",", mutedRows.Select(bucket => bucket.Depth)), string.Join(",", mutedRows.SelectMany(bucket => bucket.Rows).Select(rule => rule.Depth))), ("1,1,1,1", "2,2"));
Find.WindowStack.Windows.Clear();

// Round 6 of ASM-0010: the other two reasons of the muting of a rule of a priority list, each alone — a rule whose def
// does not resolve (HasNullDef): a rule by a hediff the game does not know, beside a rule that fits; and a rule that
// cannot work for the kind's animals (WorksForKind): the pregnancy rule in the window of the adult females of a kind the
// game generates as males only — it fits the bucket, and would not load for the kind.
var nullDefPriorities = new PrioritySettingsPreset();
nullDefPriorities.SetBucket(RuleBucket.AdultMale, [new BondRulePreset(), new HediffRulePreset { Has = true, Hediff = "NoSuchHediff" }]);
var nullDefChoice = ChoiceOf(PressLoad(Open(maleBrowser), SourceFile("NullDef", PresetScope.All, AllText(Slice("Cow", nullDefPriorities)))));
var nullDefRows = nullDefChoice!.Kinds[0].Rows[0].Rows;
Check($"{SourceRule}: правило списка приоритетов, чьё определение не читается, приглушено (правило по отсутствующему hediff в списке самцов), соседнее подходящее — обычным",
    (nullDefRows.Count, nullDefRows[0].Label.ToString(), nullDefRows[0].IsMuted, nullDefRows[1].IsMuted), (2, Bond, false, true));
Find.WindowStack.Windows.Clear();

var bull = Kind("Bull");
bull.race.forceGender = Gender.Male;
var bullSettings = comp.settings.GetKindSettings(bull);
var femaleBullBrowser = new Dialog_KindPrioritiesListPresetBrowser(bull, RuleBucket.AdultFemale, bullSettings.prioritySettings);
var maleOnlyPriorities = new PrioritySettingsPreset();
maleOnlyPriorities.SetBucket(RuleBucket.AdultFemale, [new BondRulePreset(), new PregnancyRulePreset { Has = true }]);
var maleOnlyChoice = ChoiceOf(PressLoad(Open(femaleBullBrowser), SourceFile("MaleOnly", PresetScope.All, AllText(Slice("Bull", maleOnlyPriorities)))));
var maleOnlyRows = maleOnlyChoice!.Kinds[0].Rows[2].Rows;
Check($"{SourceRule}: правило списка приоритетов, не работающее для животных вида, приглушено (беременные в списке самок вида, которого игра рождает только самцами), подходящее — обычным",
    (maleOnlyRows.Count, maleOnlyRows[0].Label.ToString(), maleOnlyRows[0].IsMuted, maleOnlyRows[1].Label.ToString(), maleOnlyRows[1].IsMuted), (2, Bond, false, Preg, true));
Find.WindowStack.Windows.Clear();

// The load of an empty list chosen in the question clears the target's list (the rule «Выбор источника загрузки»):
// the bucket with the mark of an empty list loads, the message is the loaded one, the list is empty.
Messages.Shown.Clear();
Open(maleBrowser);
var emptyLoadChoice = ChoiceOf(PressLoad(maleBrowser, listKind));
emptyLoadChoice!.Select(emptyLoadChoice.Kinds[0].Rows[1]);
emptyLoadChoice.Select(emptyLoadChoice.Kinds[0].Rows[1]);
Find.WindowStack.Windows.OfType<Dialog_MessageBox>().Last().buttonAAction?.Invoke();
Find.WindowStack.Windows.Clear();
Check($"{SourceRule}: загрузка выбранного пустого списка — корзина с пометкой пустого списка применяется: список корзины обнулен, сообщение «Пресет загружен»",
    (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, string.Join("|", Messages.Shown)), (0, "ASM.PresetLoaded"));

// The same in the window of a special list: the kind with an empty list of this type loads, the target's list is cleared.
Messages.Shown.Clear();
Open(protectBrowser);
var protectEmptyChoice = ChoiceOf(PressLoad(protectBrowser, protectAll));
protectEmptyChoice!.Select(protectEmptyChoice.Kinds[2]);
Find.WindowStack.Windows.OfType<Dialog_MessageBox>().Last().buttonAAction?.Invoke();
Find.WindowStack.Windows.Clear();
Check($"{SourceRule}: загрузка пустого списка защиты — правила выбранного вида без правил этого списка применяются: список защиты обнулен, сообщение «Пресет загружен»",
    (protect.Count, string.Join("|", Messages.Shown)), (0, "ASM.PresetLoaded"));

// The default choice stands on a row with rules: the target's own bucket empty while the kind holds rules in another
// one — the kind's first bucket with rules stands on, so a load without a look does not clear the target's list.
var onlyFemale = SourceFile("OnlyFemale", PresetScope.Kind, KindText(Slice("Cow", Rules((RuleBucket.AdultFemale, 2)))));
Open(maleBrowser);
var onlyFemaleChoice = ChoiceOf(PressLoad(maleBrowser, onlyFemale));
Check($"{SourceRule}: своя корзина окна пуста, у вида правила в другой корзине — включена первая непустая корзина вида, не пустая своя; источник — AdultFemale",
    (onlyFemaleChoice?.Chosen?.Label.ToString(), onlyFemaleChoice is null ? "" : Source(onlyFemaleChoice)), (femaleTitle.ToString(), "Cow|AdultFemale"));
Find.WindowStack.Windows.Clear();

// Round 8 of ASM-0010 — the five points of the owner's comment in the issue. Point 2 (a preset without a single
// non-empty list is asked, its empty list clears the target) is checked above: «окно списка, пресет Kind без единого
// непустого списка» and «All, где во всех списках нужного типа нет правил».
// Point 1: the window of the list of the adult males, a preset of its own scope — the question is the window of the
// choice, not the game's plain box: the title of the window's list with the preset's rules under it; nothing to choose,
// «Load» takes the preset whole.
string ListText(PriorityListPreset list) => PresetSerializer.Serialize(new V2PriorityListPresetConverter().ToFile(list, PresetScope.PriorityList));
var ownListPreset = SourceFile("OwnList", PresetScope.PriorityList, ListText(new PriorityListPreset { Rules = [new BondRulePreset(), new BondRulePreset()] }));
Messages.Shown.Clear();
Open(maleBrowser);
var ownListQuestion = PressLoad(maleBrowser, ownListPreset);
var ownListChoice = ChoiceOf(ownListQuestion);
Check($"{SourceRule}: окно списка, пресет своего скоупа — вопрос окном выбора, не простым окном игры: заголовок корзины окна, под ним правила пресета (2 строки); выбора нет — ни кнопок, ни чекбоксов у строк; источник — целый пресет",
    (ownListQuestion is Dialog_ConfirmPresetLoad, List(ownListChoice), ownListChoice?.Kinds.Count ?? -1, ownListChoice?.Kinds[0].IsChoosable ?? true, ownListChoice?.Kinds[0].IsFoldable ?? false,
        ownListChoice?.Rows.All(row => !row.IsChoosable && !row.IsCheckable) ?? false, ownListChoice is null ? "" : Source(ownListChoice)),
    (true, $"-{maleTitle}|{Bond}|{Bond}", 1, false, true, true, "null|null"));
CheckLayout("окна списка с пресетом своего скоупа", ownListQuestion, 3);
ownListQuestion.buttonAAction?.Invoke();
ownListQuestion.Close();
Check($"{SourceRule}: «Загрузить» вопроса о пресете своего скоупа применяет его целиком — 2 правила в корзине окна, сообщение «Пресет загружен»",
    (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, string.Join("|", Messages.Shown)), (2, "ASM.PresetLoaded"));
cowSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 3), (RuleBucket.YoungMale, 3), (RuleBucket.AdultFemale, 3), (RuleBucket.YoungFemale, 3)), cow);

// Point 3: the window of a kind, a Kind preset with rules in two lists — the kind's row with the radio on, under it a
// checkbox row per list of the preset, all on, the rules under their lists; «Load» with all on applies every list;
// one switched off — that list is not applied (the target's own stays), the others are.
var kindLists = SourceFile("KindLists", PresetScope.Kind, KindText(Slice("Cow", Rules((RuleBucket.AdultMale, 1), (RuleBucket.AdultFemale, 2)))));
Open(kindBrowser);
var kindListsQuestion = PressLoad(kindBrowser, kindLists);
var kindListsChoice = ChoiceOf(kindListsQuestion);
Check($"{SourceRule}: окно вида, пресет Kind — строка вида с радиокнопкой (включена), под ней строка-чекбокс на каждый список пресета, все включены, правила под своими списками; источник — вид пресета со всеми четырьмя списками",
    (kindListsQuestion is Dialog_ConfirmPresetLoad, List(kindListsChoice), kindListsChoice?.Kinds[0].Rows.All(list => list.IsCheckable && list.IsChecked && !list.IsChoosable && list.Depth == 1) ?? false,
        kindListsChoice is null ? "" : kindListsChoice.Source.KindDefName, kindListsChoice is null ? "" : string.Join(",", kindListsChoice.Source.Buckets!)),
    (true, $"*{cow.LabelCap}|{maleTitle}|{Bond}|{Empty(youngMaleTitle)}|{femaleTitle}|{Bond}|{Bond}|{Empty(youngFemaleTitle)}", true, "Cow", "AdultMale,YoungMale,AdultFemale,YoungFemale"));
CheckLayout("окна вида с пресетом Kind", kindListsQuestion, 8);
Messages.Shown.Clear();
kindListsQuestion.buttonAAction?.Invoke();
kindListsQuestion.Close();
Check($"{SourceRule}: подтверждение со всеми включёнными списками применяет все — AdultMale 1 правило, AdultFemale 2 правила из пресета, сообщение «Пресет загружен»",
    (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, cowSettings.prioritySettings.Get(RuleBucket.AdultFemale).Count, string.Join("|", Messages.Shown)), (1, 2, "ASM.PresetLoaded"));
cowSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 3), (RuleBucket.AdultFemale, 3)), cow);
Open(kindBrowser);
var kindListsOffQuestion = PressLoad(kindBrowser, kindLists);
var kindListsOff = ChoiceOf(kindListsOffQuestion);
kindListsOff!.ToggleCheck(kindListsOff.Kinds[0].Rows[2]);
Check($"{SourceRule}: чекбокс списка выключается — AdultFemale выключен, остальные включены; источник называет включённые списки",
    (kindListsOff.Kinds[0].Rows[2].IsChecked, kindListsOff.Kinds[0].Rows.Take(2).Concat(kindListsOff.Kinds[0].Rows.Skip(3)).All(list => list.IsChecked), string.Join(",", kindListsOff.Source.Buckets!)), (false, true, "AdultMale,YoungMale,YoungFemale"));
Messages.Shown.Clear();
kindListsOffQuestion.buttonAAction?.Invoke();
kindListsOffQuestion.Close();
Check($"{SourceRule}: подтверждение с одним выключенным списком — выключенный список не применён (AdultFemale — прежние 3 правила), остальные применены (AdultMale — 1 из пресета), сообщение «Пресет загружен»",
    (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, cowSettings.prioritySettings.Get(RuleBucket.AdultFemale).Count, string.Join("|", Messages.Shown)), (1, 3, "ASM.PresetLoaded"));
cowSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 3), (RuleBucket.YoungMale, 3), (RuleBucket.AdultFemale, 3), (RuleBucket.YoungFemale, 3)), cow);

// Point 4: the window of a kind, an All preset — the kinds by the radio, under the chosen one (the target's own) its
// lists by checkboxes, all on; a switch of the kind shows the lists of the new one, all on — whatever was switched off
// under the old one; «Load» applies the lists on under the chosen kind only.
var allKindsLists = SourceFile("AllKindsLists", PresetScope.All, AllText(Slice("Hen", Rules((RuleBucket.AdultFemale, 2))), Slice("Cow", Rules((RuleBucket.AdultMale, 1))), Slice("Boar", Rules((RuleBucket.AdultMale, 1), (RuleBucket.YoungMale, 1)))));
Open(kindBrowser);
var allKindsQuestion = PressLoad(kindBrowser, allKindsLists);
var allKindsChoice = ChoiceOf(allKindsQuestion);
Check($"{SourceRule}: окно вида, All — виды радиокнопками, под выбранным (Cow, текущий) его списки чекбоксами, все включены; под остальными видами списков не видно",
    (Labels(allKindsChoice?.Kinds), List(allKindsChoice), allKindsChoice?.Kinds.Count(kind => kind.IsExpanded) ?? -1),
    ($"{boar.LabelCap}|{cow.LabelCap}|{hen.LabelCap}", $"{boar.LabelCap}|*{cow.LabelCap}|{maleTitle}|{Bond}|{Empty(youngMaleTitle)}|{Empty(femaleTitle)}|{Empty(youngFemaleTitle)}|{hen.LabelCap}", 1));
CheckLayout("окна вида с пресетом All и списками под видом", allKindsQuestion, 8);
allKindsChoice!.ToggleCheck(allKindsChoice.Kinds[1].Rows[0]);
allKindsChoice.Select(allKindsChoice.Kinds[0]);
Check($"{SourceRule}: переключение вида — под новым видом (Boar) его списки чекбоксами, все включены, хотя под прежним один был выключен; источник — Boar со всеми списками",
    (List(allKindsChoice), allKindsChoice.Source.KindDefName, string.Join(",", allKindsChoice.Source.Buckets!), allKindsChoice.Kinds[1].Rows[0].IsChecked),
    ($"*{boar.LabelCap}|{maleTitle}|{Bond}|{youngMaleTitle}|{Bond}|{Empty(femaleTitle)}|{Empty(youngFemaleTitle)}|{cow.LabelCap}|{hen.LabelCap}", "Boar", "AdultMale,YoungMale,AdultFemale,YoungFemale", true));
allKindsChoice.ToggleCheck(allKindsChoice.Kinds[0].Rows[1]);
Messages.Shown.Clear();
allKindsQuestion.buttonAAction?.Invoke();
allKindsQuestion.Close();
Check($"{SourceRule}: подтверждение — применены только включённые списки выбранного вида: AdultMale кабана (1 правило) пришёл в AdultMale коровы, выключенный YoungMale не применён (3 прежних правила), сообщение «Пресет загружен»",
    (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, cowSettings.prioritySettings.Get(RuleBucket.YoungMale).Count, string.Join("|", Messages.Shown)), (1, 3, "ASM.PresetLoaded"));
cowSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 3), (RuleBucket.YoungMale, 3), (RuleBucket.AdultFemale, 3), (RuleBucket.YoungFemale, 3)), cow);

// Point 5: the window of all settings, an All preset — a checkbox row per kind (the count of its non-empty lists in
// the name), all on, under each kind its lists by checkboxes, all on, the rules under the lists; a kind switched off is
// not applied and switches its lists off, switched on again — every list under it is on again; a list switched off
// under a kind on is not applied.
var settingsLists = SourceFile("SettingsLists", PresetScope.All, AllText(Slice("Cow", Rules((RuleBucket.AdultMale, 2), (RuleBucket.AdultFemale, 1))), Slice("Hen", Rules((RuleBucket.AdultFemale, 1))), Slice("Boar", Rules((RuleBucket.AdultMale, 1)))));
var henSettings = comp.settings.GetKindSettings(hen);
var boarSettings = comp.settings.GetKindSettings(boar);
henSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultFemale, 2)), hen);
boarSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 2)), boar);
Open(allBrowser);
var settingsQuestion = PressLoad(allBrowser, settingsLists);
var settingsChoice = ChoiceOf(settingsQuestion);
Check($"{SourceRule}: окно всех настроек, All — строка-чекбокс на каждый вид (в имени — число непустых списков), все включены; под каждым видом его списки чекбоксами, все включены, правила под списками; радиокнопок нет, включённой строки нет",
    (settingsQuestion is Dialog_ConfirmPresetLoad, List(settingsChoice), settingsChoice?.Kinds.All(kind => kind.IsCheckable && kind.IsChecked && kind.IsFoldable && !kind.IsChoosable) ?? false,
        settingsChoice?.Kinds.SelectMany(kind => kind.Rows).All(list => list.IsCheckable && list.IsChecked && !list.IsChoosable && list.Depth == 1) ?? false, settingsChoice?.Chosen),
    (true, $"-{Count(boar.LabelCap, 1)}|{maleTitle}|{Bond}|{Empty(youngMaleTitle)}|{Empty(femaleTitle)}|{Empty(youngFemaleTitle)}|-{Count(cow.LabelCap, 2)}|{maleTitle}|{Bond}|{Bond}|{Empty(youngMaleTitle)}|{femaleTitle}|{Bond}|{Empty(youngFemaleTitle)}|-{Count(hen.LabelCap, 1)}|{Empty(maleTitle)}|{Empty(youngMaleTitle)}|{femaleTitle}|{Bond}|{Empty(youngFemaleTitle)}", true, true, (PresetLoadRow?)null));
CheckLayout("окна всех настроек", settingsQuestion, 20);
settingsChoice!.ToggleCheck(settingsChoice.Kinds[2]);
Check($"{SourceRule}: окно всех настроек — чекбокс вида выключается: Hen и все списки под ним выключены, в источнике его нет; источник называет остальных виды со всеми их списками",
    (settingsChoice.Kinds[2].IsChecked, settingsChoice.Kinds[2].Rows.All(list => !list.IsChecked), string.Join(",", settingsChoice.Source.ListsOfKinds!.Keys), string.Join(",", settingsChoice.Source.ListsOfKinds![cow.defName])),
    (false, true, $"{boar.defName},{cow.defName}", "AdultMale,YoungMale,AdultFemale,YoungFemale"));
settingsChoice.ToggleCheck(settingsChoice.Kinds[2]);
Check($"{SourceRule}: окно всех настроек — вид включённый обратно: все списки под ним включены снова",
    (settingsChoice.Kinds[2].IsChecked, settingsChoice.Kinds[2].Rows.All(list => list.IsChecked), string.Join(",", settingsChoice.Source.ListsOfKinds!.Keys)), (true, true, $"{boar.defName},{cow.defName},{hen.defName}"));
settingsChoice.ToggleCheck(settingsChoice.Kinds[2]);
settingsChoice.ToggleCheck(settingsChoice.Kinds[1].Rows[2]);
Messages.Shown.Clear();
settingsQuestion.buttonAAction?.Invoke();
settingsQuestion.Close();
Check($"{SourceRule}: подтверждение в окне всех настроек — выключенный вид не применён (AdultFemale кур — прежние 2 правила), выключенный список вида не применён (AdultFemale коровы — прежние 3), остальное применено (AdultMale коров — 2, AdultMale кабана — 1), сообщение «Пресет загружен»",
    (henSettings.prioritySettings.Get(RuleBucket.AdultFemale).Count, cowSettings.prioritySettings.Get(RuleBucket.AdultFemale).Count, cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, boarSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, string.Join("|", Messages.Shown)),
    (2, 3, 2, 1, "ASM.PresetLoaded"));
cowSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 3), (RuleBucket.YoungMale, 3), (RuleBucket.AdultFemale, 3), (RuleBucket.YoungFemale, 3)), cow);
Find.WindowStack.Windows.Clear();

// Round 6 of ASM-0010, the window of a special list: the current kind's row stands on while its list of this type holds
// rules (the check «окно особого списка, All — …» above); where that list is empty and another kind holds rules, the
// first kind with rules stands on — the empty row never does, its load would clear the target's list; where no kind
// holds rules of this type, the question is not asked at all.
var protectOther = SourceFile("ProtectOther", PresetScope.All, AllText(Slice("Cow"), Slice("Hen", protectKeep: 5)));
Open(protectBrowser);
var protectOtherChoice = ChoiceOf(PressLoad(protectBrowser, protectOther));
Check($"{SourceRule}: окно особого списка, список этого типа у текущего вида пуст, у другого вида пресета правила есть — включён первый вид с правилами (Hen), пустая строка текущего вида не включена; источник — Hen",
    (protectOtherChoice?.Kinds.Count ?? -1, Labels(protectOtherChoice?.Kinds), protectOtherChoice?.Chosen?.Label.ToString(), protectOtherChoice?.Kinds[0].IsChosen ?? true,
        protectOtherChoice?.Kinds.Count(kind => kind.IsChosen) ?? -1, protectOtherChoice is null ? "" : Source(protectOtherChoice), protectOtherChoice?.Kinds[0].IsExpanded ?? false),
    (2, $"{Empty(cow.LabelCap)}|{hen.LabelCap}", hen.LabelCap.ToString(), false, 1, "Hen|null", true));
Find.WindowStack.Windows.Clear();

var protectNone = SourceFile("ProtectNone", PresetScope.All, AllText(Slice("Cow", females: SlaughterPreference.YoungestFirst), Slice("Hen", cull: true)));
var protectBeforeNone = protect.Count;
Messages.Shown.Clear();
Open(protectBrowser);
// Round 9 (R1): such a preset is asked here as in a list's window — every kind with the mark of an empty list, the current
// kind on; the confirming clears the target's list.
var protectNoneQuestion = PressLoad(protectBrowser, protectNone);
var protectNoneChoice = ChoiceOf(protectNoneQuestion);
Check($"{SourceRule}: окно особого списка, ни у одного вида пресета правил этого типа нет — вопрос окном выбора: обе строки вида с пометкой пустого списка, включён текущий вид (Cow), правил под строками нет; источник — Cow",
    (protectNoneQuestion is Dialog_ConfirmPresetLoad, List(protectNoneChoice), protectNoneChoice?.Kinds.All(kind => !kind.IsFoldable && kind.Rows.Count == 0) ?? false, protectNoneChoice is null ? "" : Source(protectNoneChoice)),
    (true, $"*{Empty(cow.LabelCap)}|{Empty(hen.LabelCap)}", true, "Cow|null"));
Messages.Shown.Clear();
protectNoneQuestion.buttonAAction?.Invoke();
protectNoneQuestion.Close();
Check($"{SourceRule}: подтверждение вопроса о пресете без правил этого типа — пустой список защиты выбранного вида применён: список защиты обнулен (было {protectBeforeNone}), сообщение «Пресет загружен»",
    (protect.Count, string.Join("|", Messages.Shown)), (0, "ASM.PresetLoaded"));
Find.WindowStack.Windows.Clear();

// A preset whose only rules are in a bucket of a kind with another set of buckets (a kind without sexes — two buckets
// instead of four): the gate asks it in the window of the opposite kind — the question with the rows is open, the
// kind's own buckets stand under its name, the first kind with rules stands on by default, and the load takes it.
var sexlessOnly = SourceFile("SexlessOnly", PresetScope.All, AllText(Slice("Hen"), Slice("Lumen", Rules((RuleBucket.AdultSexless, 3)))));
Messages.Shown.Clear();
Open(maleBrowser);
var sexlessOnlyQuestion = PressLoad(maleBrowser, sexlessOnly);
var sexlessOnlyChoice = ChoiceOf(sexlessOnlyQuestion);
Check($"{SourceRule}: All, где правила только у вида без полов (в его собственной корзине) — окно списка вида с полами спрашивает его списком: строка вида без полов с его собственными корзинами под именем, включён первый непустой источник списка (его корзина), а не пустая строка вида с полами",
    (sexlessOnlyQuestion is Dialog_ConfirmPresetLoad, sexlessOnlyChoice?.Kinds.Count ?? -1, List(sexlessOnlyChoice), sexlessOnlyChoice is null ? "" : Source(sexlessOnlyChoice)),
    (true, 2, $"-{Count(hen.LabelCap, 0)}|{HenBuckets("")}|-{Count(lumen.LabelCap, 1)}|{LumenBuckets("", "*")}", "Lumen|AdultSexless"));
sexlessOnlyQuestion.buttonAAction?.Invoke();
sexlessOnlyQuestion.Close();
Check($"{SourceRule}: подтверждение — в корзину окна приходят правила собственной корзины вида без полов (3), сообщение «Пресет загружен»",
    (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, string.Join("|", Messages.Shown)), (3, "ASM.PresetLoaded"));
Find.WindowStack.Windows.Clear();

// A rule of a foreign integration in the protection list of a preset: the question shows it under the kind's name by
// the name of its type — the window cannot read the rule's condition —, not muted while it works for the kind's
// animals; it loads with the kind's list.
var foreign = SourceFile("Foreign", PresetScope.All, AllText(new KindPreset
{
    AnimalDefName = "Hen",
    Preferences = new PreferenceSettingsPreset { FemalePref = SlaughterPreference.OldestFirst },
    Priorities = new PrioritySettingsPreset(),
    ProtectRules = [new ForeignRulePreset()]
}));
Messages.Shown.Clear();
Open(protectBrowser);
var foreignQuestion = PressLoad(protectBrowser, foreign);
var foreignChoice = ChoiceOf(foreignQuestion);
Check($"{SourceRule}: правило чужой интеграции в списке пресета — строка под именем вида по имени типа правила (не потеряна и не помечена пустым списком), работающее для животных вида — обычным цветом; строка вида с правилами сворачивается",
    (foreignQuestion is Dialog_ConfirmPresetLoad, foreignChoice?.Kinds.Count ?? -1, foreignChoice?.Kinds.Single().Label.ToString(), foreignChoice?.Kinds.Single().IsFoldable ?? false,
        foreignChoice?.Kinds.Single().Rows.Single().Label.ToString(), foreignChoice?.Kinds.Single().Rows.Single().IsMuted ?? false),
    (true, 1, hen.LabelCap.ToString(), true, "ForeignRule", false));
foreignChoice!.Select(foreignChoice.Kinds[0]);
foreignQuestion.buttonAAction?.Invoke();
foreignQuestion.Close();
Check($"{SourceRule}: подтверждение — правило чужой интеграции в списке защиты вида (1 правило), сообщение «Пресет загружен»",
    (protect.Count, protect.ToPreset().Rules.Single().GetType().Name, string.Join("|", Messages.Shown)), (1, "ForeignRulePreset", "ASM.PresetLoaded"));
Find.WindowStack.Windows.Clear();

// Round 9 of ASM-0010 — the review r9 (R1, R2, R5 and the branches of round 8 without a mutant, R3). The checks of the round
// stand together: the windows and files above are reused, the settings are put back after each load.
const string Keep = "ASM.KeepTraits";
string GetKeptMark(object label) => $"ASM.LoadSourceListsKept[{label}]";
// R1-а: the window of a special list asks a Kind preset and a preset of its own scope as a list's window asks a preset of
// its own scope since round 8 — by the window of the choice, not the game's plain box: the list's title with the preset's
// rules one step in under it, muted where a rule would not load for the kind of the window; nothing to choose — «Load»
// takes the preset whole.
// A preset of the window's own scope whose file cannot be read: no rows to show, and the window takes no preset whole
// (IsOwnLoad) — no question, the no-slice at once (a list's window asks the game's plain box here).
var specialUnreadable = CountingBrowser.Entry("Special none", 0, PresetScope.SpecialList, SpecialListPresetBuckets.GetBucket(SpecialListKind.Protect));
Messages.Shown.Clear();
Open(protectBrowser);
var specialUnreadableNoQuestion = AskLoadSafely(protectBrowser, specialUnreadable) is null && string.Join("|", Messages.Shown) == $"ASM.PresetNoSlice[{cow.LabelCap}]";
Find.WindowStack.Windows.Clear();
Check($"{SourceRule}: окно особого списка, пресет своего скоупа, чей файл не читается — вопроса нет, сразу «нет среза» (окно не принимает пресет целиком, показывать нечего)",
    (specialUnreadableNoQuestion, Find.WindowStack.Windows.Count), (true, 0));
var protectKindQuestion = PressLoad(Open(protectBrowser), protectKind);
var protectKindChoice = ChoiceOf(protectKindQuestion);
Check($"{SourceRule}: окно особого списка, пресет Kind — вопрос окном выбора, не простым окном игры: заголовок списка, под ним правило пресета (одна строка, на ступени 1), работающее для вида окна — обычным; выбора нет — ни кнопок, ни чекбоксов у строк; источник — целый пресет",
    (protectKindQuestion is Dialog_ConfirmPresetLoad, List(protectKindChoice), protectKindChoice?.Kinds.Count ?? -1, protectKindChoice?.Kinds[0].Label.ToString(), protectKindChoice?.Kinds[0].IsFoldable ?? false, protectKindChoice?.Kinds[0].IsExpanded ?? false,
        protectKindChoice?.Kinds[0].Rows.Single().Label.ToString(), protectKindChoice?.Kinds[0].Rows.Single().Depth ?? -1, protectKindChoice?.Kinds[0].Rows.Single().IsMuted ?? true,
        protectKindChoice?.Rows.All(row => !row.IsChoosable && !row.IsCheckable) ?? false, protectKindChoice is null ? "" : Source(protectKindChoice)),
    (true, $"-{Keep}|{Preg}", 1, Keep, true, true, Preg, 1, false, true, "null|null"));
CheckLayout("окна особого списка с пресетом Kind", protectKindQuestion, 2);
Messages.Shown.Clear();
protectKindQuestion.buttonAAction?.Invoke();
protectKindQuestion.Close();
Check($"{SourceRule}: «Загрузить» вопроса о пресете Kind в окне особого списка применяет его список целиком — 1 правило защиты (7) в списке вида окна, сообщение «Пресет загружен»",
    (protect.Count, string.Join(",", protect.ToPreset().Rules.OfType<ConditionProtectRulePreset>().Select(rule => rule.KeepCount)), string.Join("|", Messages.Shown)), (1, "7", "ASM.PresetLoaded"));

// A preset of the window's own scope (SpecialList, the protection's folder) — the same asking: the list's title with the
// preset's rules under it; the confirming applies the whole list.
var ownSpecialEntry = SourceFile("OwnSpecial", PresetScope.SpecialList, PresetSerializer.Serialize(new V2SpecialListPresetConverter().ToFile(new SpecialListPreset
{ List = SpecialListKind.Protect, Rules = [new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = true }, KeepCount = 3 }] }, PresetScope.SpecialList, SpecialListPresetBuckets.GetBucket(SpecialListKind.Protect))));
ownSpecialEntry.bucket = SpecialListPresetBuckets.GetBucket(SpecialListKind.Protect);
Open(protectBrowser);
var ownSpecialQuestion = PressLoad(protectBrowser, ownSpecialEntry);
var ownSpecialChoice = ChoiceOf(ownSpecialQuestion);
Check($"{SourceRule}: окно особого списка, пресет своего скоупа (SpecialList) — вопрос окном выбора: заголовок списка, под ним правило пресета (ступень 1); выбора нет, источник — целый пресет",
    (ownSpecialQuestion is Dialog_ConfirmPresetLoad, List(ownSpecialChoice), ownSpecialChoice?.Kinds[0].Rows.Single().Depth ?? -1, ownSpecialChoice is null ? "" : Source(ownSpecialChoice)),
    (true, $"-{Keep}|{Preg}", 1, "null|null"));
Messages.Shown.Clear();
ownSpecialQuestion.buttonAAction?.Invoke();
ownSpecialQuestion.Close();
Check($"{SourceRule}: «Загрузить» вопроса о пресете своего скоупа применяет его целиком — 1 правило защиты (3), сообщение «Пресет загружен»",
    (protect.Count, string.Join(",", protect.ToPreset().Rules.OfType<ConditionProtectRulePreset>().Select(rule => rule.KeepCount)), string.Join("|", Messages.Shown)), (1, "3", "ASM.PresetLoaded"));
protect.FromPreset(new SpecialListPreset { List = SpecialListKind.Protect, Rules = [new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = true }, KeepCount = 5 }] }, cow);

// R2 (a): the muting and the titles in the window of a kind are by the kind of the window — the target —, not by the kind of
// the preset: in the window of a kind the game generates as males only, the All preset's slice of a kind with sexes under
// the pregnancy rule in the females' list — the rule works for the preset's kind and does not for the window's: muted.
var bullKindBrowser = new Dialog_KindSettingsPresetBrowser(bull, bullSettings);
Open(bullKindBrowser);
var bullChoice = ChoiceOf(PressLoad(bullKindBrowser, SourceFile("MutedBull", PresetScope.All, AllText(Slice("Cow", mutedPriorities)))));
var bullRows = bullChoice!.Kinds[0].Rows;
Check($"{SourceRule}: окно вида, которого игра рождает только самцами, All со срезом вида с полами — правило «беременные» в списке самок приглушено по виду окна (не загрузится), правило связи в списке самцов — обычным; заголовок списка — по виду окна",
    (bullChoice.Source.KindDefName, bullRows[0].Rows.Single().IsMuted, bullRows[2].Rows.Single().Label.ToString(), bullRows[2].Rows.Single().IsMuted, bullRows[2].Label.ToString()),
    ("Cow", false, Preg, true, KindPrioritySettings.GetTitle(bull, RuleBucket.AdultFemale).ToString()));
Find.WindowStack.Windows.Clear();

// R2 (b): the window of a kind with sexes, a switch to a kind without sexes in the question: its lists are another set than the
// target's — shown as the kind's own two, without checkboxes and muted, under a name that says the lists stay as they are;
// the source names no list for the load; the confirming leaves the target's lists as they were and takes the slice's
// preferences and special lists (the fields the copy of the slice carries — R3).
var lumenSlice = SourceFile("LumenSlice", PresetScope.All, AllText(Slice("Cow", Rules((RuleBucket.AdultMale, 1))),
    Slice("Lumen", Rules((RuleBucket.AdultSexless, 2), (RuleBucket.YoungSexless, 1)), protectKeep: 4, cull: true, females: SlaughterPreference.YoungestFirst)));
cowSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 3), (RuleBucket.YoungMale, 3), (RuleBucket.AdultFemale, 3), (RuleBucket.YoungFemale, 3)), cow);
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.OldestFirst);
var lumenLists = Lists(cowSettings);
Open(kindBrowser);
var lumenSliceQuestion = PressLoad(kindBrowser, lumenSlice);
var lumenSliceChoice = ChoiceOf(lumenSliceQuestion);
lumenSliceChoice!.Select(lumenSliceChoice.Kinds[1]);
var lumenKindRow = lumenSliceChoice.Kinds[1];
var adultsTitle = KindPrioritySettings.GetTitle(lumen, RuleBucket.AdultSexless);
var youngSexlessOfLumen = KindPrioritySettings.GetTitle(lumen, RuleBucket.YoungSexless);
Check($"{SourceRule}: окно вида с полами, All — переключение на вид без полов: его две корзины показаны под именем вида с пометкой «списки остаются прежними», без чекбоксов и приглушены, правила под ними приглушены; источник — вид без полов, списков к загрузке нет; под прежним видом списков не видно",
    (lumenSliceChoice.Source.KindDefName, lumenSliceChoice.Source.Buckets!.Count, List(lumenSliceChoice), lumenKindRow.Rows.All(list => !list.IsCheckable && list.IsMuted && list.Depth == 1 && list.Rows.Count > 0),
        lumenKindRow.Rows.All(list => list.Rows.All(rule => rule.IsMuted)), lumenKindRow.IsExpanded, lumenSliceChoice.Kinds[0].IsExpanded),
    ("Lumen", 0, $"{cow.LabelCap}|*{GetKeptMark(lumen.LabelCap)}|{adultsTitle}|{Bond}|{Bond}|{youngSexlessOfLumen}|{Bond}", true, true, true, false));
Messages.Shown.Clear();
lumenSliceQuestion.buttonAAction?.Invoke();
lumenSliceQuestion.Close();
Check($"{SourceRule}: подтверждение после переключения на вид без полов — все четыре списка вида окна остались прежними, предпочтения среза (направление возраста самок), защита (1 правило, 4) и принудительный забой (1) загрузились, сообщение «Пресет загружен»",
    (Lists(cowSettings) == lumenLists, cowSettings.preferenceSettings.femalePref, protect.Count, string.Join(",", protect.ToPreset().Rules.OfType<ConditionProtectRulePreset>().Select(rule => rule.KeepCount)), cowSettings.specialRules.forceCullRules.Count, string.Join("|", Messages.Shown)),
    (true, SlaughterPreference.YoungestFirst, 1, "4", 1, "ASM.PresetLoaded"));
cowSettings.specialRules.forceCullRules.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [] }, cow);
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.OldestFirst);
protect.FromPreset(new SpecialListPreset { List = SpecialListKind.Protect, Rules = [new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = true }, KeepCount = 5 }] }, cow);
Find.WindowStack.Windows.Clear();

// The same in the window of all settings: a kind with its one list switched off — the list stays as it is, the slice's
// preferences and special lists load (the fields the copy of the slice carries — R3).
var settingsFields = SourceFile("SettingsFields", PresetScope.All, AllText(Slice("Cow", Rules((RuleBucket.AdultMale, 1)), females: SlaughterPreference.YoungestFirst, protectKeep: 6, cull: true)));
Open(allBrowser);
var settingsFieldsQuestion = PressLoad(allBrowser, settingsFields);
var settingsFieldsChoice = ChoiceOf(settingsFieldsQuestion);
settingsFieldsChoice!.ToggleCheck(settingsFieldsChoice.Kinds[0].Rows[0]);
Messages.Shown.Clear();
settingsFieldsQuestion.buttonAAction?.Invoke();
settingsFieldsQuestion.Close();
Check($"{SourceRule}: окно всех настроек, под видом один список выключен — список не применён (AdultMale — прежние 3 правила), остальные списки среза включены и пусты — применены (YoungMale обнулен), предпочтения среза (направление возраста самок), защита (1 правило, 6) и принудительный забой (1) применены, сообщение «Пресет загружен»",
    (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, cowSettings.prioritySettings.Get(RuleBucket.YoungMale).Count, cowSettings.preferenceSettings.femalePref, protect.Count,
        string.Join(",", protect.ToPreset().Rules.OfType<ConditionProtectRulePreset>().Select(rule => rule.KeepCount)), cowSettings.specialRules.forceCullRules.Count, string.Join("|", Messages.Shown)),
    (3, 0, SlaughterPreference.YoungestFirst, 1, "6", 1, "ASM.PresetLoaded"));
cowSettings.specialRules.forceCullRules.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [] }, cow);
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.OldestFirst);
protect.FromPreset(new SpecialListPreset { List = SpecialListKind.Protect, Rules = [new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = true }, KeepCount = 5 }] }, cow);
cowSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 3), (RuleBucket.YoungMale, 3), (RuleBucket.AdultFemale, 3), (RuleBucket.YoungFemale, 3)), cow);
Find.WindowStack.Windows.Clear();

// A list preset of another bucket in the window of the adult males: the title is the bucket it was saved as (R3, the title of
// the own-scope preset in the question); the rules stand one step in; the confirming applies them into the window's bucket.
var ownYoungEntry = SourceFile("OwnYoungList", PresetScope.PriorityList, ListText(new PriorityListPreset { Rules = [new BondRulePreset()] }));
ownYoungEntry.bucket = PriorityPresetBuckets.GetBucket(RuleBucket.YoungMale);
Open(maleBrowser);
var ownYoungQuestion = PressLoad(maleBrowser, ownYoungEntry);
var ownYoungChoice = ChoiceOf(ownYoungQuestion);
Check($"{SourceRule}: окно списка, пресет своего скоупа другой корзины — заголовок по корзине сохранения (YoungMale), правило под ним на ступени 1; выбора нет",
    (ownYoungQuestion is Dialog_ConfirmPresetLoad, List(ownYoungChoice), ownYoungChoice?.Kinds[0].Rows.Single().Depth ?? -1, ownYoungChoice?.Rows.All(row => !row.IsChoosable && !row.IsCheckable) ?? false),
    (true, $"-{youngMaleTitle}|{Bond}", 1, true));
Messages.Shown.Clear();
ownYoungQuestion.buttonAAction?.Invoke();
ownYoungQuestion.Close();
Check($"{SourceRule}: «Загрузить» вопроса о пресете другой корзины применяет его в корзину окна — 1 правило в AdultMale, сообщение «Пресет загружен»",
    (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, string.Join("|", Messages.Shown)), (1, "ASM.PresetLoaded"));
cowSettings.prioritySettings.FromPreset(Rules((RuleBucket.AdultMale, 3), (RuleBucket.YoungMale, 3), (RuleBucket.AdultFemale, 3), (RuleBucket.YoungFemale, 3)), cow);
Find.WindowStack.Windows.Clear();

// R5: an All preset of nameless slices only in the window of all settings — no question, the no-slice at once (not «Preset
// loaded» over an empty load), the settings as before. A Kind file carries no name of its kind — the reader takes it as the
// window's kind — so a Kind text written from a nameless slice asks here as the window's kind's preset: with its rule
// under the list's title, and the asking does not throw.
var stateBeforeNamelessAll = CowState();
Messages.Shown.Clear();
Open(allBrowser);
var namelessAllSettingsNoQuestion = AskLoadSafely(allBrowser, namelessAll) is null && string.Join("|", Messages.Shown) == "ASM.PresetNoSlice[ASM.PresetTitleAll]";
var namelessAllSettingsShown = string.Join("|", Messages.Shown);
var namelessKindSpecialEntry = SourceFile("NamelessKind", PresetScope.Kind, KindText(Nameless(null)));
Messages.Shown.Clear();
Open(protectBrowser);
var namelessKindSpecialQuestion = AskLoadSafely(protectBrowser, namelessKindSpecialEntry);
var namelessKindSpecialList = List(ChoiceOf(namelessKindSpecialQuestion));
var namelessKindSpecialShown = string.Join("|", Messages.Shown);
Find.WindowStack.Windows.Clear();
Check($"{SourceRule}: All, где записей без имени вида только и есть, — в окне всех настроек вопроса нет, сразу «нет среза» (не «Пресет загружен» над пустой загрузкой); пресет Kind, записанный из среза без имени, в окне особого списка читается как пресет вида окна — вопрос окном выбора с его правилом под заголовком списка, без исключения; настройки прежние",
    (NamelessOf(namelessAll), namelessAllSettingsNoQuestion, namelessAllSettingsShown, namelessKindSpecialQuestion is Dialog_ConfirmPresetLoad, namelessKindSpecialList, namelessKindSpecialShown, CowState() == stateBeforeNamelessAll),
    (3, true, "ASM.PresetNoSlice[ASM.PresetTitleAll]", true, $"-{Keep}|{Preg}", "", true));
Find.WindowStack.Windows.Clear();

// The root of the preset folders: where the stand-in's Application takes one, the folder checks run; where the property is
// read-only (the game's own UnityStubs.dll), they are skipped with a line.
var setRoot = typeof(UnityEngine.Application).GetProperty("persistentDataPath")?.SetMethod;
var folders = setRoot != null;
var root = Path.Combine(Path.GetTempPath(), "asm-preset-browser-check", Guid.NewGuid().ToString("N"));
string PresetFolder(params string[] parts) => Path.Combine(root, "AnimalSlaughterManagerPresets", Path.Combine(parts));
string Rel(string path) => Path.GetRelativePath(Path.Combine(root, "AnimalSlaughterManagerPresets"), path).Replace('\\', '/');

if (folders)
{
    setRoot!.Invoke(null, [root]);
}
else
{
    Console.WriteLine("skip: the preset folders — this build's UnityEngine.Application takes no root (the Unity types come from the game's UnityStubs.dll); the folder checks do not run");
}

if (folders)
{
    Console.WriteLine("раскладка на диске: папка кнопки каждого окна");
    Check($"{FolderRule}: папка кнопки окна всех настроек — папка скоупа All", Rel(Folder(allBrowser)), "All");
    Check($"{FolderRule}: папка кнопки окна вида — папка скоупа Kind", Rel(Folder(kindBrowser)), "Kind");
    Check($"{FolderRule}: папка кнопки окна списка — папка PriorityList со своей корзиной", Rel(Folder(listBrowser)), "PriorityList/AdultMale");
    Check($"{FolderRule}: папка кнопки окна особого списка — папка SpecialList со своим списком", Rel(Folder(specialBrowser)), "SpecialList/Keep");

    // The steps of the browser on a real window: a real file is written, removed; the folders are read again.
    Messages.Shown.Clear();
    var overwritten = CountingBrowser.Entry("Overwritten", 8, PresetScope.Kind);
    overwriteEntry!.Invoke(kindBrowser, [overwritten]);
    Check($"{OverwriteRule}: шаг перезаписи записывает под именем строки, читает папки снова и сообщает «Пресет перезаписан»",
        (File.Exists(PresetFolder("Kind", "Overwritten.xml")),
            ((Dictionary<PresetScope, List<PresetEntry>>)entriesField.GetValue(kindBrowser)!)[PresetScope.Kind].Any(entry => entry.name == "Overwritten"),
            string.Join("|", Messages.Shown)),
        (true, true, "ASM.PresetOverwritten"));
    PresetRepository.Save("Doomed", PresetScope.Kind, cowSettings.ToPreset(cow));
    var doomed = new PresetEntry { name = "Doomed", path = PresetFolder("Kind", "Doomed.xml"), scope = PresetScope.Kind };
    deleteEntry!.Invoke(kindBrowser, [doomed]);
    Check($"{DeleteRule}: шаг удаления удаляет настоящий файл и читает папки снова — строки удалённого нет",
        (File.Exists(doomed.path), ((Dictionary<PresetScope, List<PresetEntry>>)entriesField.GetValue(kindBrowser)!)[PresetScope.Kind].Any(entry => entry.name == "Doomed")), (false, false));

    try
    {
        Directory.Delete(root, true);
    }
    catch
    {
        // The table's own files under the temp folder: nothing to do when one stays.
    }
}

try
{
    Directory.Delete(sliceFiles, true);
}
catch
{
    // The table's own files under the temp folder: nothing to do when one stays.
}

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

/// <summary>A protection rule of a foreign integration, as an integration would bring it into the lists: a type of its
/// own that is not a ConditionSpecialRule — the mod's windows do not know its condition and show it by the name of the
/// type. The stub of the checks of the rule «Выбор источника загрузки».</summary>
public sealed class ForeignRule : IProtectRule
{
    public bool HasNullDef => false;

    public bool Matches(Pawn? pawn) => false;

    public bool WorksForKind(ThingDef? animalDef) => true;

    public ISpecialRule Copy() => new ForeignRule();

    public BaseSpecialRulePreset ToPreset() => new ForeignRulePreset();

    public List<Pawn> SelectProtected(List<Pawn> kindPawns) => [];
}

/// <summary>The preset model of the stub rule above.</summary>
public sealed class ForeignRulePreset : BaseProtectRulePreset
{
    public override IProtectRule ToProtectRule() => new ForeignRule();
}

/// <summary>The frozen file model of the stub rule above.</summary>
[XmlType("ForeignProtect")]
public sealed class V2ForeignRulePreset : V2SpecialRulePreset
{
}

/// <summary>The version-2 conversion of the stub rule above: the file model carries nothing — the rule is its type.</summary>
public sealed class V2ForeignRuleConverter : V2SpecialRuleConverter<ForeignRulePreset, V2ForeignRulePreset>
{
    protected override V2ForeignRulePreset ToFileModel(ForeignRulePreset dto) => new();

    protected override ForeignRulePreset ToDto(V2ForeignRulePreset file) => new();
}
