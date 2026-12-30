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
var specialBrowser = new Dialog_SpecialSettingsListPresetBrowser(cow, "ASM.CondPresetTitle", SpecialListKind.Protect, _ => { }, (_, _) => true, () => specialHasData);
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
var maleBrowser = new Dialog_KindPrioritiesListPresetBrowser(cow, RuleBucket.AdultMale, cowSettings.prioritySettings);
var femaleBrowser = new Dialog_KindPrioritiesListPresetBrowser(cow, RuleBucket.AdultFemale, cowSettings.prioritySettings);
var protect = cowSettings.specialRules.protectRules;
var protectBrowser = new Dialog_SpecialSettingsListPresetBrowser(cow, "ASM.PresetTitleKeep", SpecialListKind.Protect, _ => { },
    (e, kindName) => PresetRepository.ReadSpecialList(e, cow, SpecialListKind.Protect, kindName) is { } dto && protect.FromPreset(dto, cow),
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
PresetLoadChoice? ChoiceOf(Dialog_MessageBox question) => question as Dialog_ConfirmPresetLoad is { Choice: { } choice } ? choice : null;
string Labels(PresetLoadRow? row) => row is null ? "" : string.Join("|", row.Labels.Select(label => label.ToString()));
string Source(PresetLoadChoice choice) => $"{choice.Source.KindDefName ?? "null"}|{choice.Source.Bucket?.ToString() ?? "null"}";
// The settings of the target as the loads below change them: the females' age direction, the rule lists of the buckets, the protection list.
string CowState() => $"{cowSettings.preferenceSettings.femalePref}|{Lists(cowSettings)}|{protect.Count}|{string.Join(",", protect.ToPreset().Rules.OfType<ConditionProtectRulePreset>().Select(rule => rule.KeepCount))}";
// The rows of a question in the inner rect of its own size; the text's height measured as the window measures it.
void CheckLayout(string name, Dialog_MessageBox question, int rows)
{
    var size = question.InitialSize;
    var inRect = new Rect(0f, 0f, size.x - 2f * 18f, size.y - 2f * 18f);
    var rects = ((Dialog_ConfirmPresetLoad)question).GetRowRects(inRect);
    var font = Verse.Text.Font;
    Verse.Text.Font = GameFont.Small;
    var textHeight = Verse.Text.CalcHeight(question.text.ToString(), size.x - 2f * 18f - UIConstants.ScrollbarWidth);
    Verse.Text.Font = font;
    var apart = true;

    for (var i = 1; i < rects.Count; i++)
    {
        apart &= rects[i].yMin >= rects[i - 1].yMax;
    }

    Check($"{SourceRule}: раскладка {name} — ширина 640, прямоугольников по числу строк, первый на промежутк ниже текста, последний целиком выше кнопок, строки не пересекаются",
        (size.x, rects.Count, rects[0].y - textHeight, rects[^1].yMax <= inRect.height - 35f, apart), (640f, rows, 10f, true, true));
}

// The window of a kind, an All preset with five kinds — one of them (Zebra) a defName the game does not know, listed in the file out of order.
var five = SourceFile("Five", PresetScope.All, AllText(Slice("Zebra"), Slice("Hen", females: SlaughterPreference.YoungestFirst, protectKeep: 5), Slice("Cow"), Slice("Lumen", cull: true), Slice("Boar")));
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.OldestFirst);
Messages.Shown.Clear();
Open(kindBrowser);
var fiveQuestion = PressLoad(kindBrowser, five);
var fiveChoice = ChoiceOf(fiveQuestion);
Check($"{SourceRule}: окно вида, All с пятью видами — вопрос с выбором открыт: одно окно вопроса поверх окна пресетов; одна строка «Вид в пресете» с каждым видом пресета по имени, кнопка нажимается, выбран текущий вид; источник — Cow",
    (Find.WindowStack.Windows.Count, Find.WindowStack.Windows[0] == kindBrowser, Find.WindowStack.Windows[^1] == fiveQuestion, fiveQuestion is Dialog_ConfirmPresetLoad, fiveChoice?.Rows.Count ?? -1, fiveChoice?.Kind?.Caption.ToString(),
        Labels(fiveChoice?.Kind), fiveChoice?.Kind?.IsPressable ?? false, fiveChoice?.Kind?.Selected ?? -1, fiveChoice is null ? "" : Source(fiveChoice)),
    (2, true, true, true, 1, "ASM.LoadSourceKind", $"{boar.LabelCap}|{cow.LabelCap}|{hen.LabelCap}|{lumen.LabelCap}|Zebra", true, 1, "Cow|null"));
Check($"{SourceRule}: кнопки и поля вопроса с выбором — как у вопроса без выбора: «Загрузить» и «Нет»; «Нет» без действия своего; крестик закрывает; Esc — отказ с пустым действием; Enter без действия; текст называет пресет и цель",
    $"{fiveQuestion.buttonAText}|{fiveQuestion.buttonBText}|{fiveQuestion.buttonBAction == null}|{fiveQuestion.doCloseX}|{fiveQuestion.cancelAction != null}|{fiveQuestion.acceptAction == null}|{fiveQuestion.text.ToString()}",
    $"ASM.LoadPreset|ASM.No|True|True|True|True|{"ASM.ConfirmLoadPreset".Translate(five.name, "ASM.LoadTargetKind".Translate(cow.LabelCap))}");
CheckLayout("окна с одной строкой", fiveQuestion, 1);
// The menu of a row is built once, at the first asking, and is the same list at every next asking while the row lives (the
// window asks for it at every frame): the labels in their order, one item each; an item chooses the label's place — Lumen.
var fiveRow = fiveChoice!.Kind!;
var fiveMenu = fiveRow.MenuOptions;
fiveMenu[3].action?.Invoke();
Check($"{SourceRule}: меню строки строится один раз и хранится, пока строка жива — повторное чтение даёт тот же список; пункты — подписи строки по порядку; пункт выбирает свой вариант (Lumen)",
    (ReferenceEquals(fiveMenu, fiveRow.MenuOptions), string.Join("|", fiveMenu.Select(option => option.Label)), fiveRow.Selected, Source(fiveChoice)), (true, Labels(fiveRow), 3, "Lumen|null"));
fiveChoice!.Kind!.Select(2);
Check($"{SourceRule}: выбор строки «Hen» тем же шагом, что зовёт пункт меню, — источник: Hen", Source(fiveChoice), "Hen|null");
var fiveLists = ListsRead(kindBrowser, PresetScope.All);
fiveQuestion.buttonAAction?.Invoke();
fiveQuestion.Close();
Check($"{SourceRule}: «Загрузить» в вопросе с выбором закрывает его, применяет настройки из среза выбранного вида, читает папки снова и сообщает «Пресет загружен»",
    (Find.WindowStack.Windows.Contains(fiveQuestion), cowSettings.preferenceSettings.femalePref, ReferenceEquals(ListsRead(kindBrowser, PresetScope.All), fiveLists), string.Join("|", Messages.Shown)),
    (false, SlaughterPreference.YoungestFirst, false, "ASM.PresetLoaded"));

// All without the current kind: the first by name is chosen, and the load goes — the slice of that kind.
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
Messages.Shown.Clear();
var two = SourceFile("Two", PresetScope.All, AllText(Slice("Hen", females: SlaughterPreference.YoungestFirst), Slice("Boar")));
Open(kindBrowser);
var twoQuestion = PressLoad(kindBrowser, two);
var twoChoice = ChoiceOf(twoQuestion);
Check($"{SourceRule}: All без текущего вида — выбран первый по имени (Boar)", (Labels(twoChoice?.Kind), twoChoice?.Kind?.Selected ?? -1), ($"{boar.LabelCap}|{hen.LabelCap}", 0));
twoQuestion.buttonAAction?.Invoke();
twoQuestion.Close();
Check($"{SourceRule}: подтверждение загружает срез первого вида — настройки из пресета Boar, сообщение «Пресет загружен»", (cowSettings.preferenceSettings.femalePref, string.Join("|", Messages.Shown)), (SlaughterPreference.OldestFirst, "ASM.PresetLoaded"));

// All with one kind: the button shows it and does not press.
var one = SourceFile("One", PresetScope.All, AllText(Slice("Cow")));
Open(kindBrowser);
var oneChoice = ChoiceOf(PressLoad(kindBrowser, one));
Check($"{SourceRule}: All с одним видом — одна строка, кнопка показывает его и не нажимается", (oneChoice?.Rows.Count ?? -1, oneChoice?.Kind?.IsPressable ?? false, oneChoice?.Kind?.CurrentLabel.ToString()), (1, false, cow.LabelCap.ToString()));
Find.WindowStack.Windows.Clear();

// All without a single readable kind: the game's box without the rows, and the confirming reports the no-slice.
var nobody = SourceFile("Nobody", PresetScope.All, AllText());
var stateBeforeNobody = CowState();
Messages.Shown.Clear();
Open(kindBrowser);
var nobodyQuestion = PressLoad(kindBrowser, nobody);
Check($"{SourceRule}: All без единого читаемого вида — окно вопроса игры без строк (точный тип, без окна с выбором)", nobodyQuestion.GetType() == typeof(Dialog_MessageBox), true);
nobodyQuestion.buttonAAction?.Invoke();
nobodyQuestion.Close();
Check($"{SourceRule}: его подтверждение — «нет среза», настройки прежние", (CowState() == stateBeforeNobody, string.Join("|", Messages.Shown)), (true, $"ASM.PresetNoSlice[{cow.LabelCap}]"));

// The window of the list of the adult males, a Kind preset with rules in two buckets.
var listKind = SourceFile("ListKind", PresetScope.Kind, KindText(Slice("Cow",  Rules((RuleBucket.AdultMale, 1), (RuleBucket.AdultFemale, 2)))));
Messages.Shown.Clear();
Open(maleBrowser);
var listKindQuestion = PressLoad(maleBrowser, listKind);
var listKindChoice = ChoiceOf(listKindQuestion);
Check($"{SourceRule}: окно списка, пресет Kind с правилами в двух корзинах — одна строка «Корзина вида» с корзинами, где есть правила, выбрана текущая",
    (listKindQuestion is Dialog_ConfirmPresetLoad, listKindChoice?.Rows.Count ?? -1, listKindChoice?.Kind is null, Labels(listKindChoice?.Bucket), listKindChoice?.Bucket?.Caption.ToString(), listKindChoice?.Bucket?.Selected ?? -1, listKindChoice is null ? "" : Source(listKindChoice)),
    (true, 1, true, $"{maleTitle}|{femaleTitle}", "ASM.LoadSourceBucket", 0, "null|AdultMale"));
CheckLayout("окна списка с одной строкой", listKindQuestion, 1);
listKindChoice!.Bucket!.Select(1);
Check($"{SourceRule}: выбор строки «AdultFemale» — источник: AdultFemale пресета Kind", Source(listKindChoice), "null|AdultFemale");
listKindQuestion.buttonAAction?.Invoke();
listKindQuestion.Close();
Check($"{SourceRule}: подтверждение — в AdultMale вида приходит список AdultFemale пресета (2 правила), сообщение «Пресет загружен»", (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, string.Join("|", Messages.Shown)), (2, "ASM.PresetLoaded"));

// The same preset in the window of another bucket: the current bucket is chosen though it is not the first.
Find.WindowStack.Windows.Clear();
Open(femaleBrowser);
var femaleChoice = ChoiceOf(PressLoad(femaleBrowser, listKind));
Check($"{SourceRule}: окно списка другой корзины — по умолчанию выбрана текущая корзина, хотя она не первая", femaleChoice?.Bucket?.Selected ?? -1, 1);
Find.WindowStack.Windows.Clear();

// The window of the list of the adult males, an All preset: the kind row, and the bucket row under it.
var listAll = SourceFile("ListAll", PresetScope.All, AllText(Slice("Hen"), Slice("Lumen",  Rules((RuleBucket.AdultSexless, 3))), Slice("Cow",  Rules((RuleBucket.AdultMale, 1), (RuleBucket.AdultFemale, 2)))));
Messages.Shown.Clear();
Open(maleBrowser);
var listAllQuestion = PressLoad(maleBrowser, listAll);
var listAllChoice = ChoiceOf(listAllQuestion);
Check($"{SourceRule}: окно списка, All с правилами у двух видов — две строки: вид («Cow|Lumen», выбрана Cow) и корзина («AdultMales|AdultFemales», выбрана текущая)",
    (listAllChoice?.Rows.Count ?? -1, listAllChoice?.Rows[0] == listAllChoice?.Kind, listAllChoice?.Rows[1] == listAllChoice?.Bucket, Labels(listAllChoice?.Kind), listAllChoice?.Kind?.Selected ?? -1, Labels(listAllChoice?.Bucket), listAllChoice?.Bucket?.Selected ?? -1),
    (2, true, true, $"{cow.LabelCap}|{lumen.LabelCap}", 0, $"{maleTitle}|{femaleTitle}", 0));
CheckLayout("окна списка с двумя строками", listAllQuestion, 2);
listAllChoice!.Kind!.Select(1);
Check($"{SourceRule}: смена вида на Lumen пересобирает строку корзины — одна корзина (AdultSexless), выбрана: текущей у вида нет; источник — Lumen и AdultSexless",
    (Labels(listAllChoice.Bucket), listAllChoice.Bucket?.Selected ?? -1, Source(listAllChoice), listAllChoice.Rows[1] == listAllChoice.Bucket), (sexlessTitle.ToString(), 0, "Lumen|AdultSexless", true));
listAllQuestion.buttonAAction?.Invoke();
listAllQuestion.Close();
Check($"{SourceRule}: подтверждение — в AdultMale Коровой приходят правила AdultSexless лума (3), сообщение «Пресет загружен»", (cowSettings.prioritySettings.Get(RuleBucket.AdultMale).Count, string.Join("|", Messages.Shown)), (3, "ASM.PresetLoaded"));

// A Kind preset with empty lists: the game's box, and the no-slice with the bucket's title.
var emptyKind = SourceFile("EmptyKind", PresetScope.Kind, KindText(Slice("Cow")));
var listsBeforeEmpty = Lists(cowSettings);
Messages.Shown.Clear();
Open(maleBrowser);
var emptyQuestion = PressLoad(maleBrowser, emptyKind);
Check($"{SourceRule}: окно списка, пресет Kind с пустыми списками — окно вопроса игры без строк", emptyQuestion.GetType() == typeof(Dialog_MessageBox), true);
emptyQuestion.buttonAAction?.Invoke();
emptyQuestion.Close();
Check($"{SourceRule}: его подтверждение — «нет среза» с заголовком корзины, список прежний", (Lists(cowSettings) == listsBeforeEmpty, string.Join("|", Messages.Shown)), (true, $"ASM.PresetNoSlice[{maleTitle}]"));

// The window of the special list of the protection with the delegates of its section, an All preset.
var protectAll = SourceFile("ProtectAll", PresetScope.All, AllText(Slice("Lumen", cull: true), Slice("Hen", protectKeep: 5), Slice("Cow", protectKeep: 2)));
Messages.Shown.Clear();
Open(protectBrowser);
var protectQuestion = PressLoad(protectBrowser, protectAll);
var protectChoice = ChoiceOf(protectQuestion);
Check($"{SourceRule}: окно особого списка, All — одна строка с видами, у которых есть список этого типа («Cow|Hen»), выбрана Cow",
    (protectQuestion is Dialog_ConfirmPresetLoad, protectChoice?.Rows.Count ?? -1, protectChoice?.Kind is null ? "" : Labels(protectChoice.Kind), protectChoice?.Kind?.Selected ?? -1), (true, 1, $"{cow.LabelCap}|{hen.LabelCap}", 0));
protectChoice!.Kind!.Select(1);
protectQuestion.buttonAAction?.Invoke();
protectQuestion.Close();
Check($"{SourceRule}: подтверждение — список защиты вида получает правила выбранного вида (Hen), сообщение «Пресет загружен»", (protect.Count, string.Join(",", protect.ToPreset().Rules.OfType<ConditionProtectRulePreset>().Select(rule => rule.KeepCount)), string.Join("|", Messages.Shown)), (1, "5", "ASM.PresetLoaded"));

// The presets that are asked without the rows: a Kind preset in the window of the special list and of the kind, the own-scope list preset.
var protectKind = SourceFile("ProtectKind", PresetScope.Kind, KindText(Slice("Cow", protectKeep: 7)));
Find.WindowStack.Windows.Clear();
Open(protectBrowser);
Check($"{SourceRule}: окно особого списка, пресет Kind — окно вопроса игры без строк", PressLoad(protectBrowser, protectKind).GetType() == typeof(Dialog_MessageBox), true);
Open(kindBrowser);
Check($"{SourceRule}: окно вида, пресет своего скоупа (Kind) — окно вопроса игры без строк", PressLoad(kindBrowser, protectKind).GetType() == typeof(Dialog_MessageBox), true);
Open(maleBrowser);
Check($"{SourceRule}: окно списка, пресет своей корзины (PriorityList) — окно вопроса игры без строк", PressLoad(maleBrowser, ownBucket).GetType() == typeof(Dialog_MessageBox), true);
Open(allBrowser);
Check($"{SourceRule}: окно всех настроек, строка All — окно вопроса игры без строк", PressLoad(allBrowser, five).GetType() == typeof(Dialog_MessageBox), true);

// The refusals of the question with the rows — «No», Esc, the cross: nothing is applied, the folders are not read again, nothing is reported.
Messages.Shown.Clear();
var stateBeforeRefusals = CowState();
Open(kindBrowser);
void RefuseChoice(string how, Action<Dialog_MessageBox> refusal)
{
    var question = PressLoad(kindBrowser, five);
    var lists = ListsRead(kindBrowser, PresetScope.All);
    refusal(question);
    Check($"{SourceRule}: отказ — {how}: вопрос с выбором закрыт, ничего не применено, папки не перечитаны, сообщений нет",
        (Find.WindowStack.Windows.Contains(question), CowState() == stateBeforeRefusals, ReferenceEquals(ListsRead(kindBrowser, PresetScope.All), lists), Messages.Shown.Count), (false, true, true, 0));
}
RefuseChoice("кнопка «Нет»", b => { b.buttonBAction?.Invoke(); b.Close(); });
RefuseChoice("Esc", b => { b.cancelAction?.Invoke(); b.Close(); });
RefuseChoice("крестик", b => b.Close());

// The question with the rows leaves with the window that asked it, without the close sound; its confirming, taken before and run
// after, applies nothing.
var outlivedChoice = PressLoad(kindBrowser, five);
var confirmingChoiceLater = outlivedChoice.buttonAAction;
var stateAtClose = CowState();
kindBrowser.Close(doCloseSound: false);
Check($"{SourceRule}: закрытие окна пресетов закрывает и его вопрос с выбором — без звука закрытия",
    (Find.WindowStack.Windows.Contains(outlivedChoice), Find.WindowStack.Windows.Contains(kindBrowser), Find.WindowStack.Removals.Count(removal => removal.Window == outlivedChoice && !removal.Sound)), (false, false, 1));
Find.WindowStack.Windows.Add(new Dialog_MessageBox("Another window"));
confirmingChoiceLater?.Invoke();
Check($"{SourceRule}: подтверждение вопроса с выбором, пережившего закрытие окна, ничего не применяет — ничего не применено, сообщений нет", (CowState() == stateAtClose, Messages.Shown.Count), (true, 0));
Find.WindowStack.Windows.Clear();

// An All preset with a slice that names no kind — the element is missing, empty or blank (the file is hand-made or damaged):
// the slice is skipped, as the applying of an All preset as a whole skips a kind the game does not know: no empty label,
// no option; the other kinds are offered and load. A kind the game does not know is not skipped: it is offered under its
// defName («Zebra» above) and its slice loads.
KindPreset Nameless(string? defName) => new()
{
    AnimalDefName = defName!,
    Preferences = new PreferenceSettingsPreset { FemalePref = SlaughterPreference.OldestFirst },
    Priorities = new PrioritySettingsPreset(),
    ProtectRules = [new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = true }, KeepCount = 9 }]
};
int NamelessOf(PresetEntry entry) => PresetRepository.ReadAllKindsSettings(entry)?.Kinds.Count(slice => string.IsNullOrWhiteSpace(slice.AnimalDefName)) ?? -1;

var namelessOne = SourceFile("NamelessOne", PresetScope.All, AllText(Nameless(null), Slice("Hen", females: SlaughterPreference.YoungestFirst, protectKeep: 5), Slice("Cow"), Slice("Boar")));
cowSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.OldestFirst);
Messages.Shown.Clear();
Open(kindBrowser);
var namelessOneQuestion = PressLoad(kindBrowser, namelessOne);
var namelessOneChoice = ChoiceOf(namelessOneQuestion);
Check($"{SourceRule}: All, где у одной записи нет имени вида, — такой записи в строке нет: пустой подписи среди вариантов нет, остальные виды предложены по имени, выбран текущий вид",
    (NamelessOf(namelessOne), namelessOneQuestion is Dialog_ConfirmPresetLoad, namelessOneChoice?.Kind is null ? "" : Labels(namelessOneChoice.Kind),
        namelessOneChoice?.Kind is null || namelessOneChoice.Kind.Labels.Any(label => string.IsNullOrWhiteSpace(label.ToString())), namelessOneChoice?.Kind?.Selected ?? -1),
    (1, true, $"{boar.LabelCap}|{cow.LabelCap}|{hen.LabelCap}", false, 1));
namelessOneChoice!.Kind!.Select(2);
namelessOneQuestion.buttonAAction?.Invoke();
namelessOneQuestion.Close();
Check($"{SourceRule}: выбор и загрузка работают и с такой записью в пресете — настройки из среза выбранного вида (Hen), сообщение «Пресет загружен»",
    (cowSettings.preferenceSettings.femalePref, string.Join("|", Messages.Shown)), (SlaughterPreference.YoungestFirst, "ASM.PresetLoaded"));

// An All preset of such slices only: the game's box without the rows in the windows of a kind, of a list and of a special
// list; the confirming reports the no-slice, the settings are as before.
var namelessAll = SourceFile("NamelessAll", PresetScope.All, AllText(Nameless(null), Nameless(""), Nameless(" ")));
var stateBeforeNameless = CowState();
Messages.Shown.Clear();
Open(kindBrowser);
var namelessAllQuestion = PressLoad(kindBrowser, namelessAll);
var namelessAllBox = namelessAllQuestion.GetType() == typeof(Dialog_MessageBox);
namelessAllQuestion.buttonAAction?.Invoke();
namelessAllQuestion.Close();
var namelessUntouched = CowState() == stateBeforeNameless && string.Join("|", Messages.Shown) == $"ASM.PresetNoSlice[{cow.LabelCap}]";
Open(maleBrowser);
var namelessListBox = PressLoad(maleBrowser, namelessAll).GetType() == typeof(Dialog_MessageBox);
Open(protectBrowser);
var namelessSpecialBox = PressLoad(protectBrowser, namelessAll).GetType() == typeof(Dialog_MessageBox);
Check($"{SourceRule}: All, где записей без имени вида только и есть, — окно вопроса игры без строк в окнах вида, списка и особого списка; подтверждение — «нет среза», настройки прежние",
    (NamelessOf(namelessAll), namelessAllBox, namelessListBox, namelessSpecialBox, namelessUntouched), (3, true, true, true, true));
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
