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
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...] [-p:UnityStub=...]
using System.Reflection;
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
    (browserType, "Apply", Private), (browserType, "entries", Private), (specialBrowserType, "CanApply", Private),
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
var specialBrowser = new Dialog_SpecialSettingsListPresetBrowser(cow, "ASM.CondPresetTitle", SpecialListKind.Protect, _ => { }, _ => true, () => specialHasData);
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

// The stand-in's translator gives a key with its arguments in brackets: the tip of a cross-scope row of the list window.
string CondScopeTip(PresetScope scope) => "ASM.CondPresetCrossBucket".Translate(scope.ToString());
Check($"{MarksRule}: окно списка — подсказка у строк Kind и All называет их скоуп, у списка своей корзины её нет",
    $"{Text(listBrowser, "GetRowTip", allRow)}|{Text(listBrowser, "GetRowTip", kindRow)}|{Text(listBrowser, "GetRowTip", ownBucket) ?? ""}",
    $"{CondScopeTip(PresetScope.All)}|{CondScopeTip(PresetScope.Kind)}|");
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
