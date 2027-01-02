// The asking before a reset in the window of a kind's settings — Specs/kind-settings.md, спека 5 — on the real
// assembly outside the game: the header buttons of the tabs («Кнопки шапки»), when the asking comes and what it lets
// through («Подтверждение сброса»), what each confirmed reset leaves («Сброс приоритетов», «Сброс особых
// правил», «Сброс настроек вида»), that it reports the change itself («Сброс сообщает об изменении») and the reset
// button of the window of the mod's settings («Сброс настроек мода»: the entry class's window drawn on the stand-ins
// Listing / Listing_Standard — its checkboxes and its button, a click queued on a label; the file of the settings as
// the game writes it on closing). The game's
// assemblies are stand-ins: the window is built by its constructor, the buttons are the header's own lists and are pressed the way the header presses them, and the message box is driven
// as the player would — the actions of its buttons, of Enter and of Esc, then the closing; nothing is drawn, so the
// look of the windows stays for the game.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Reflection;
using System.Runtime.CompilerServices;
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

void Same(string name, string actual, string expected)
{
    checks++;

    if (actual != expected)
    {
        failures++;
    }

    Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: {actual}{(actual == expected ? "" : $", expected {expected}")}");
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

// The mod registers the source of its own special rules from a static constructor; the window has the tab of the
// special rules only while a source is there.
RuntimeHelpers.RunClassConstructor(typeof(SpecialSettingsTabRegistration).TypeHandle);

const SlaughterPreference First = SlaughterPreference.OldestFirst;
const SlaughterPreference Last = SlaughterPreference.YoungestFirst;

// A fresh world at every step: the globals all "oldest first"; a kind with sexes and a kind without, both following
// the globals with empty lists; a twin of the first kind for what a reset changes when it is made directly; a current
// game of two maps, each with the mod's component.
GlobalSettings globals = null!;
ThingDef cow = null!, lumen = null!;
KindSettings cattle = null!, lumens = null!, twin = null!;

// The current game with two maps and the mod's component on each — built as mapcomp-lifetime-check builds them: a change
// of the settings marks their lists stale (SettingsChangeTracker → ASM_MapComp), and a confirmed reset is to do so at
// once, not at the game's next Notify_*.
Game game = null!;

// The marks of the current game's maps, in the game's order.
string GetMarks() => string.Join(", ", game.Maps.Select(map => map.GetComponent<ASM_MapComp>()!.dirty ? "marked" : "clean"));

// The lists are built after the last change (Patch_AutoSlaughter): the marks are dropped.
void DropMarks()
{
    foreach (var map in game.Maps)
    {
        map.GetComponent<ASM_MapComp>()!.dirty = false;
    }
}

// By how much a reset made directly moves the change tracker's counter: 0 — nothing was reported.
int GetReports(Action reset)
{
    var before = SettingsChangeTracker.Version;
    reset();
    return SettingsChangeTracker.Version - before;
}

void Fresh()
{
    Find.WindowStack.Windows.Clear();
    globals = new GlobalSettings();
    cow = new ThingDef { defName = "Cow", label = "cow", race = new RaceProperties { hasGenders = true } };
    lumen = new ThingDef { defName = "Lumen", label = "lumen", race = new RaceProperties { hasGenders = false } };
    cattle = new KindSettings(globals);
    lumens = new KindSettings(globals);
    twin = new KindSettings(globals);
    game = new Game();
    Current.Game = game;

    for (var i = 0; i < 2; i++)
    {
        var map = new Map();
        map.components.Add(new ASM_MapComp(map));
        game.Maps.Add(map);
        MapComponentUtility.FinalizeInit(map);
    }
}

// All six directions, in the order of the buckets.
string Directions(BasePreferenceSettings s) => string.Join("/", Enum.GetValues<RuleBucket>().Select(s.Get));

// The directions of the kind's buckets, in their order: "oldest first" is O, "youngest first" is Y.
string Own(KindSettings kind, ThingDef def) =>
    string.Join("/", KindPrioritySettings.GetBuckets(def).Select(bucket => kind.preferenceSettings.Get(bucket) == First ? "O" : "Y"));

// Every list empty, bucket by bucket.
string NoRules = string.Join("|", Enum.GetValues<RuleBucket>().Select(_ => "-"));

// The lists of conditions, bucket by bucket: the types of the rules in order; an empty list is one dash.
string Rules(KindSettings kind) =>
    string.Join("|", Enum.GetValues<RuleBucket>().Select(bucket => kind.prioritySettings.ruleSets.TryGetValue(bucket, out var set) && set.rules.Count > 0
        ? string.Join(",", set.rules.Select(rule => rule.GetType().Name))
        : "-"));

// The special rules: how many rules each list holds — protection, force slaughter.
string Special(KindSettings kind) => $"{kind.specialRules.protectRules.rules.Count},{kind.specialRules.forceCullRules.rules.Count}";

// What the kind has in the window: its own directions, its lists and its special rules — what a reset changes.
string State(KindSettings kind, ThingDef def) => $"{Own(kind, def)}|{Rules(kind)}|{Special(kind)}";

// Everything the buttons can change: both kinds and the globals.
string World() => $"{State(cattle, cow)};{State(lumens, lumen)};{Directions(globals.preferenceSettings)}";

const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

// The window of a kind's settings, open: on the stack, with the tabs it was built with.
(Dialog_KindSlaughterSettings Window, ISettingsTab[] Tabs) Open(ThingDef def)
{
    var provider = new Provider(globals, new Dictionary<ThingDef, KindSettings> { [cow] = cattle, [lumen] = lumens });
    var window = new Dialog_KindSlaughterSettings(provider, def);
    Find.WindowStack.Windows.Add(window);

    return (window, [.. (List<ISettingsTab>)typeof(Dialog_KindSlaughterSettings).GetField("tabs", Private)!.GetValue(window)!]);
}

// The header buttons of a tab — what the header draws: the key of the text and the action it calls.
List<(string Text, Action<ISettingsProvider, ThingDef, KindSettings> Action)> Buttons(ISettingsTab tab) =>
    (List<(string Text, Action<ISettingsProvider, ThingDef, KindSettings> Action)>)typeof(BaseSettingsTab).GetProperty("HeaderButtons", Private)!.GetValue(tab)!;

string Keys(ISettingsTab tab) => string.Join(", ", Buttons(tab).Select(button => button.Text));

// The header's press of the button with the key: the action with the very arguments the header passes when it draws
// this window for this kind.
void Press(Dialog_KindSlaughterSettings window, ThingDef def, ISettingsTab tab, string key)
{
    var provider = (ISettingsProvider)typeof(Dialog_KindSlaughterSettings).GetField("settingsProvider", Private)!.GetValue(window)!;
    var settings = (KindSettings)typeof(Dialog_KindSlaughterSettings).GetField("settings", Private)!.GetValue(window)!;
    Buttons(tab).Single(button => button.Text == key).Action(provider, def, settings);
}

// The asking as the player gets it: one message box of the game on the stack, on top of the kind's window — or alone
// (ofMod): the window of the mod's settings is the game's own, it is not on the stand-in's stack.
Dialog_MessageBox Asking(string name, bool ofMod = false)
{
    var windows = Find.WindowStack.Windows.ToList();
    var askings = windows.OfType<Dialog_MessageBox>().ToList();
    Count($"{name}: one asking on the stack, a message box of the game", askings.Count, 1);
    Check(ofMod ? "…alone: the game's own settings window is not on the stack of the stand-in" : "…on top of the kind's window, which stays", ofMod
        ? windows.Count == 1
        : windows.Count == 2 && windows[0] is Dialog_KindSlaughterSettings && windows[1] == askings.LastOrDefault(), true);
    return askings[^1];
}

// The asking's shape, as the game makes it: its own two buttons, the confirming red and bound to Enter, the way back
// with nothing of its own, and the text of this reset — with the kind's name, or without one (ofMod: the reset of the
// mod's settings).
void Shape(Dialog_MessageBox box, string name, string textKey, bool ofMod = false)
{
    Check("…the game's own window, not one of the mod's", box.GetType() == typeof(Dialog_MessageBox), true);
    Same("…the confirming and the way back as the game names them", $"{box.buttonAText}/{box.buttonBText}", "Confirm/GoBack");
    Check("…the confirming is destructive — the red button", box.buttonADestructive, true);
    Check("…the way back has no action of its own", box.buttonBAction == null, true);
    Check("…Enter is the confirming button", box.acceptAction?.Equals(box.buttonAAction) == true, true);
    Check("…Esc has an action of its own — the game's empty one, so that Esc closes the box", box.cancelAction != null, true);
    Same(ofMod ? $"{name}: the asking carries the text of the reset of the mod's settings" : $"{name}: the asking carries the text of this reset with the kind's name",
        box.text.ToString(), ofMod ? textKey : $"{textKey}[{cow.LabelCap}]");
}

// The asking leaves the stack without the confirming: what stays when the way back or Esc took it.
void Dismiss() => Find.WindowStack.Windows.RemoveAll(window => window is Dialog_MessageBox);

// What the game does for the player on the box: the way back and Esc run the action of their own, if any, and close;
// the confirming button and Enter run the confirming and close.
void Back(Dialog_MessageBox box)
{
    box.buttonBAction?.Invoke();
    box.Close();
}

void Esc(Dialog_MessageBox box)
{
    box.cancelAction?.Invoke();
    box.Close();
}

void Confirm(Dialog_MessageBox box)
{
    box.buttonAAction?.Invoke();
    box.Close();
}

void Enter(Dialog_MessageBox box)
{
    box.acceptAction?.Invoke();
    box.Close();
}

// Nothing changed: both kinds, the globals and the change tracker.
bool Still(string world, int version) => World() == world && SettingsChangeTracker.Version == version;

// The kind set up in every way its resets touch: a direction of its own in two buckets, rules in two lists, a rule
// in each special list. The other kind keeps a rule of its own.
void SetEverything(KindSettings kind)
{
    kind.preferenceSettings.Set(RuleBucket.AdultMale, Last);
    kind.preferenceSettings.Set(RuleBucket.YoungFemale, Last);
    kind.prioritySettings.Add(RuleBucket.AdultMale, new BondPriorityRule());
    kind.prioritySettings.Add(RuleBucket.YoungFemale, new PregnancyPriorityRule());
    kind.specialRules.protectRules.Add([new ConditionProtectRule { condition = new BondCondition() }]);
    kind.specialRules.forceCullRules.Add([new ConditionCullRule { condition = new PregnancyCondition() }]);
}

Console.WriteLine("the header buttons of the tabs");
Fresh();
var (window, tabs) = Open(cow);
Same("the window has three tabs, in their order", string.Join(", ", tabs.Select(tab => tab.Name.ToString())), $"{ASMKeys.TabPriorities}, {ASMKeys.TabExceptions}, {ASMKeys.TabGeneral}");
Same("«Приоритеты»: presets for the kind, the reset of the tab, the reset of the kind", Keys(tabs[0]), $"{ASMKeys.KindPresets}, {ASMKeys.ResetPriorities}, {ASMKeys.ResetKind}");
Same("«Особые правила»: presets for the kind, the reset of the tab, the reset of the kind", Keys(tabs[1]), $"{ASMKeys.KindPresets}, {ASMKeys.ResetSpecialRules}, {ASMKeys.ResetKind}");
Count("«Общие»: no header buttons", Buttons(tabs[2]).Count, 0);

Console.WriteLine("a kind without settings of its own: there is nothing to reset — no asking, nothing changes");
Fresh();
(window, tabs) = Open(cow);
var world = World();
var version = SettingsChangeTracker.Version;

foreach (var (tab, key) in new[] { (0, ASMKeys.ResetPriorities), (0, ASMKeys.ResetKind), (1, ASMKeys.ResetSpecialRules), (1, ASMKeys.ResetKind) })
{
    Press(window, cow, tabs[tab], key);
}

Count("each of the four reset buttons pressed: no asking", Find.WindowStack.Windows.Count, 1);
Check("…and nothing changes — the kinds, the globals, the change tracker", Still(world, version), true);

Console.WriteLine("«Сброс приоритетов»: asked first, reset on the confirming only");
Fresh();
SetEverything(cattle);
lumens.prioritySettings.Add(RuleBucket.YoungSexless, new BondPriorityRule { has = false });
(window, tabs) = Open(cow);
world = World();
version = SettingsChangeTracker.Version;
var other = State(lumens, lumen);
Press(window, cow, tabs[0], ASMKeys.ResetPriorities);
var asked = Asking("«Сброс приоритетов»");
Shape(asked, "«Сброс приоритетов»", ASMKeys.ConfirmResetPriorities);
Check("before the confirming nothing changes — the kinds, the globals, the change tracker", Still(world, version), true);
Back(asked);
Count("the way back closes the asking", Find.WindowStack.Windows.Count, 1);
Check("«Назад» changes nothing", Still(world, version), true);
Press(window, cow, tabs[0], ASMKeys.ResetPriorities);
Esc(Asking("«Сброс приоритетов» again"));
Count("Esc closes the asking", Find.WindowStack.Windows.Count, 1);
Check("Esc changes nothing", Still(world, version), true);
DropMarks();
Press(window, cow, tabs[0], ASMKeys.ResetPriorities);
Confirm(Asking("«Сброс приоритетов» a third time"));
Count("the confirming button closes the asking", Find.WindowStack.Windows.Count, 1);
Check("…and the change is reported: the tracker's counter moved", SettingsChangeTracker.Version > version, true);
Same("…and both maps of the current game are marked", GetMarks(), "marked, marked");
Same("confirmed by the button: the directions are the global ones — all six", Directions(cattle.preferenceSettings), Directions(globals.preferenceSettings));
Same("…the kind follows the globals again", Own(cattle, cow), "O/O/O/O");
Same("…every list of conditions is empty", Rules(cattle), NoRules);
Same("…the special rules stay", Special(cattle), "1,1");
Same("…the other kind stays", State(lumens, lumen), other);
Check("…and the globals stay", Directions(globals.preferenceSettings) == $"{First}/{First}/{First}/{First}/{First}/{First}", true);

Find.WindowStack.Windows.Clear();
(window, tabs) = Open(lumen);
DropMarks();
Press(window, lumen, tabs[0], ASMKeys.ResetPriorities);
Count("a kind without sexes that follows the globals and keeps its one rule: asked for that rule too", Find.WindowStack.Windows.Count, 2);
Enter(Find.WindowStack.Windows.OfType<Dialog_MessageBox>().Last());
Same("…confirmed: its two lists are empty, its two directions follow the globals", State(lumens, lumen), "O/O|" + NoRules + "|0,0");
Same("…and both maps of the current game are marked", GetMarks(), "marked, marked");

Fresh();
SetEverything(cattle);
(window, tabs) = Open(cow);
DropMarks();
var beforeEnter = SettingsChangeTracker.Version;
Press(window, cow, tabs[0], ASMKeys.ResetPriorities);
Enter(Asking("«Сброс приоритетов» by Enter"));
Count("Enter closes the asking", Find.WindowStack.Windows.Count, 1);
Same("confirmed by Enter: the directions are the global ones", Directions(cattle.preferenceSettings), Directions(globals.preferenceSettings));
Same("…every list of conditions is empty", Rules(cattle), NoRules);
Same("…the special rules stay", Special(cattle), "1,1");
Check("confirmed by Enter: the change is reported — the tracker's counter moved", SettingsChangeTracker.Version > beforeEnter, true);
Same("…and both maps of the current game are marked", GetMarks(), "marked, marked");

Console.WriteLine("«Сброс особых правил»: asked first, reset on the confirming only");
Fresh();
SetEverything(cattle);
(window, tabs) = Open(cow);
world = World();
version = SettingsChangeTracker.Version;
Press(window, cow, tabs[1], ASMKeys.ResetSpecialRules);
asked = Asking("«Сброс особых правил»");
Shape(asked, "«Сброс особых правил»", ASMKeys.ConfirmResetSpecialRules);
Check("before the confirming nothing changes — the kinds, the globals, the change tracker", Still(world, version), true);
Back(asked);
Count("the way back closes the asking", Find.WindowStack.Windows.Count, 1);
Check("«Назад» changes nothing", Still(world, version), true);
Press(window, cow, tabs[1], ASMKeys.ResetSpecialRules);
Esc(Asking("«Сброс особых правил» again"));
Count("Esc closes the asking", Find.WindowStack.Windows.Count, 1);
Check("Esc changes nothing", Still(world, version), true);
DropMarks();
Press(window, cow, tabs[1], ASMKeys.ResetSpecialRules);
Enter(Asking("«Сброс особых правил» a third time"));
Count("Enter closes the asking", Find.WindowStack.Windows.Count, 1);
Check("confirmed: the change is reported — the tracker's counter moved", SettingsChangeTracker.Version > version, true);
Same("…and both maps of the current game are marked", GetMarks(), "marked, marked");
Same("confirmed: both special lists are empty", Special(cattle), "0,0");
Same("…the directions of the kind stay", Own(cattle, cow), "Y/O/O/Y");
Check("…the lists of conditions stay", Rules(cattle).Contains("BondPriorityRule") && Rules(cattle).Contains("PregnancyPriorityRule"), true);

Console.WriteLine("«Сброс настроек вида»: asked first on either tab, reset of everything on the confirming only");
foreach (var tab in new[] { 0, 1 })
{
    Fresh();
    SetEverything(cattle);
    (window, tabs) = Open(cow);
    world = World();
    version = SettingsChangeTracker.Version;
    Press(window, cow, tabs[tab], ASMKeys.ResetKind);
    asked = Asking($"«Сброс настроек вида» on tab {tab + 1}");
    Shape(asked, "«Сброс настроек вида»", ASMKeys.ConfirmResetKind);
    Check("before the confirming nothing changes — the kinds, the globals, the change tracker", Still(world, version), true);
    Back(asked);
    Check("«Назад» closes the asking and changes nothing", Find.WindowStack.Windows.Count == 1 && Still(world, version), true);
    Press(window, cow, tabs[tab], ASMKeys.ResetKind);
    Esc(Asking("«Сброс настроек вида» again"));
    Check("Esc closes the asking and changes nothing", Find.WindowStack.Windows.Count == 1 && Still(world, version), true);
    DropMarks();
    Press(window, cow, tabs[tab], ASMKeys.ResetKind);
    Action<Dialog_MessageBox> answer = tab == 0 ? Enter : Confirm;
    answer(Asking("«Сброс настроек вида» a third time"));
    Count("the confirming closes the asking", Find.WindowStack.Windows.Count, 1);
    Check("confirmed: the change is reported — the tracker's counter moved", SettingsChangeTracker.Version > version, true);
    Same("…and both maps of the current game are marked", GetMarks(), "marked, marked");
    Same("confirmed: the directions are the global ones", Directions(cattle.preferenceSettings), Directions(globals.preferenceSettings));
    Same("…every list of conditions is empty", Rules(cattle), NoRules);
    Same("…both special lists are empty", Special(cattle), "0,0");
    Check("…the kind is a follower of the globals again, with nothing of its own", cattle.IsPrioritiesCustomized(cow, globals) || cattle.specialRules.Customized, false);

    foreach (var (otherTab, key) in new[] { (0, ASMKeys.ResetPriorities), (0, ASMKeys.ResetKind), (1, ASMKeys.ResetSpecialRules), (1, ASMKeys.ResetKind) })
    {
        Press(window, cow, tabs[otherTab], key);
    }

    Count("…nothing is left to reset: every button pressed again, no asking", Find.WindowStack.Windows.Count, 1);
}

Console.WriteLine("the asking comes exactly when the reset would change something");
// What each reset changes when made directly: the arrangement set up on the twin once more, then the reset on it.
bool ChangesPriorities(Action<KindSettings> arrange, KindSettings kind, ThingDef def)
{
    arrange(kind);
    var before = State(kind, def);
    kind.preferenceSettings.Reset(globals.preferenceSettings);
    kind.prioritySettings.Reset();
    return State(kind, def) != before;
}

bool ChangesSpecial(Action<KindSettings> arrange, KindSettings kind, ThingDef def)
{
    arrange(kind);
    var before = State(kind, def);
    kind.specialRules.Reset();
    return State(kind, def) != before;
}

bool ChangesAll(Action<KindSettings> arrange, KindSettings kind, ThingDef def)
{
    arrange(kind);
    var before = State(kind, def);
    kind.Reset(globals);
    return State(kind, def) != before;
}

(string Name, Action<KindSettings> Arrange)[] arrangements =
[
    ("a direction of its own", kind => kind.preferenceSettings.Set(RuleBucket.AdultMale, Last)),
    ("a rule in one list", kind => kind.prioritySettings.Add(RuleBucket.AdultFemale, new BondPriorityRule())),
    ("a rule in a list of a bucket far from the first", kind => kind.prioritySettings.Add(RuleBucket.YoungMale, new PregnancyPriorityRule { has = false })),
    ("a special rule alone", kind => kind.specialRules.forceCullRules.Add([new ConditionCullRule { condition = new BondCondition() }])),
    ("a direction in a bucket the kind has not", kind => kind.preferenceSettings.Set(RuleBucket.AdultSexless, Last)),
    ("directions of the vanilla default, which are the globals'", kind => kind.preferenceSettings.Set(RuleBucket.AdultMale, First)),
];

foreach (var arrangement in arrangements)
{
    Fresh();
    arrangement.Arrange(cattle);
    (window, tabs) = Open(cow);

    // The twin is set up anew before every reset made on it directly: each looks at the arrangement, not at what the previous one left.
    var changes = ChangesPriorities(arrangement.Arrange, twin, cow);
    Press(window, cow, tabs[0], ASMKeys.ResetPriorities);
    Check($"{arrangement.Name}: «Сброс приоритетов» is asked exactly when the reset would change the kind (it would{(changes ? "" : " not")})", Find.WindowStack.Windows.Count == (changes ? 2 : 1), true);
    Dismiss();
    changes = ChangesSpecial(arrangement.Arrange, twin, cow);
    Press(window, cow, tabs[1], ASMKeys.ResetSpecialRules);
    Check($"…«Сброс особых правил» likewise (it would{(changes ? "" : " not")})", Find.WindowStack.Windows.Count == (changes ? 2 : 1), true);
    Dismiss();
    // The kind's reset is on both tabs: each is asked by its own predicate.
    changes = ChangesAll(arrangement.Arrange, twin, cow);
    Press(window, cow, tabs[0], ASMKeys.ResetKind);
    Check($"…«Сброс настроек вида» on «Приоритетах» likewise (it would{(changes ? "" : " not")})", Find.WindowStack.Windows.Count == (changes ? 2 : 1), true);
    Dismiss();
    changes = ChangesAll(arrangement.Arrange, twin, cow);
    Press(window, cow, tabs[1], ASMKeys.ResetKind);
    Check($"…«Сброс настроек вида» on «Особых правилах» likewise (it would{(changes ? "" : " not")})", Find.WindowStack.Windows.Count == (changes ? 2 : 1), true);
    Dismiss();
}

Console.WriteLine("«Сброс сообщает об изменении»: each part of a reset reports the change itself, with no other part to lean on");
// A kind with one thing of its own — its own direction, or one rule — and nothing else: the reset of the priorities has no
// other part that could report for it. The reset of the whole kind is on either tab; the kind's special lists report as they
// are (SpecialRulesSet.Clear, asked of or not), so for it the fact of the report is what is looked at.
(string Name, Action<KindSettings> Arrange)[] alone =
[
    ("a direction of its own", kind => kind.preferenceSettings.Set(RuleBucket.AdultMale, Last)),
    ("a rule in one list", kind => kind.prioritySettings.Add(RuleBucket.AdultFemale, new BondPriorityRule())),
];

foreach (var part in alone)
{
    for (var tab = 0; tab < 2; tab++)
    {
        Fresh();
        part.Arrange(cattle);
        (window, tabs) = Open(cow);
        DropMarks();
        version = SettingsChangeTracker.Version;
        Press(window, cow, tabs[tab], tab == 0 ? ASMKeys.ResetPriorities : ASMKeys.ResetKind);
        Enter(Asking($"{(tab == 0 ? "«Сброс приоритетов»" : "«Сброс настроек вида»")} with {part.Name} alone"));

        if (tab == 0)
        {
            // That part alone reports: the other one has nothing to undo and stays silent.
            Count("confirmed: the change is reported by that part alone — the tracker's counter moved once", SettingsChangeTracker.Version - version, 1);
        }
        else
        {
            Check("confirmed: the change is reported — the tracker's counter moved", SettingsChangeTracker.Version > version, true);
        }

        Same("…and both maps of the current game are marked", GetMarks(), "marked, marked");
    }
}

Console.WriteLine("…and so does every reset method called directly");
Fresh();
twin.preferenceSettings.Set(RuleBucket.AdultMale, Last);
Count("the directions' reset to the vanilla default: a direction of its own is reported", GetReports(() => twin.preferenceSettings.Reset()), 1);
Count("…nothing of its own left: nothing is reported", GetReports(() => twin.preferenceSettings.Reset()), 0);
twin.preferenceSettings.Set(RuleBucket.AdultMale, Last);
Count("the directions' reset to a source: a direction other than the source's is reported", GetReports(() => twin.preferenceSettings.Reset(globals.preferenceSettings)), 1);
Count("…the directions already those of the source: nothing is reported", GetReports(() => twin.preferenceSettings.Reset(globals.preferenceSettings)), 0);
twin.prioritySettings.Add(RuleBucket.AdultMale, new BondPriorityRule());
Count("a list's reset: a rule in the list is reported", GetReports(() => twin.prioritySettings.ruleSets[RuleBucket.AdultMale].Reset()), 1);
Count("…an empty list: nothing is reported", GetReports(() => twin.prioritySettings.ruleSets[RuleBucket.AdultMale].Reset()), 0);
twin.prioritySettings.Add(RuleBucket.AdultMale, new BondPriorityRule());
Count("the reset of all the kind's lists: the one rule is reported", GetReports(() => twin.prioritySettings.Reset()), 1);
Fresh();
twin.specialRules.protectRules.Add([new ConditionProtectRule { condition = new BondCondition() }]);
Check("the special rules' reset: the rule of one list is reported", GetReports(() => twin.specialRules.Reset()) > 0, true);
Fresh();
twin.preferenceSettings.Set(RuleBucket.AdultMale, Last);
Check("the whole kind's reset, without a source: a direction of its own is reported", GetReports(() => twin.Reset()) > 0, true);
Fresh();
twin.preferenceSettings.Set(RuleBucket.AdultMale, Last);
Check("the whole kind's reset to the globals: a direction of its own is reported", GetReports(() => twin.Reset(globals)) > 0, true);
globals.preferenceSettings.Set(RuleBucket.AdultMale, Last);
Count("the globals' reset: a direction of their own is reported", GetReports(() => globals.Reset()), 1);

Console.WriteLine("a kind that follows the globals, whatever they are: nothing to reset");
Fresh();
globals.preferenceSettings.Set(RuleBucket.AdultMale, Last);
globals.preferenceSettings.Set(RuleBucket.AdultSexless, Last);
cattle = new KindSettings(globals);
lumens = new KindSettings(globals);
(window, tabs) = Open(cow);
world = World();
version = SettingsChangeTracker.Version;
Check("the kinds carry the globals' directions — not the vanilla default, yet nothing of their own", Own(cattle, cow) == "Y/O/O/O" && Own(lumens, lumen) == "Y/O", true);

foreach (var (tab, key) in new[] { (0, ASMKeys.ResetPriorities), (0, ASMKeys.ResetKind), (1, ASMKeys.ResetSpecialRules), (1, ASMKeys.ResetKind) })
{
    Press(window, cow, tabs[tab], key);
}

Count("every button pressed: no asking", Find.WindowStack.Windows.Count, 1);
Check("…and nothing changes — the kinds, the globals, the change tracker", Still(world, version), true);
cattle.preferenceSettings.Set(RuleBucket.YoungMale, Last);
Press(window, cow, tabs[0], ASMKeys.ResetPriorities);
Count("a direction of its own next to those globals: asked", Find.WindowStack.Windows.Count, 2);

Console.WriteLine("a direction of its own in a bucket of the kind: asked — in every bucket, of a kind with sexes and of a kind without");

foreach (bool sexed in new[] { true, false })
{
    foreach (var bucket in sexed ? KindPrioritySettings.keys : KindPrioritySettings.sexlessKeys)
    {
        Fresh();
        var def = sexed ? cow : lumen;
        var kind = sexed ? cattle : lumens;
        kind.preferenceSettings.Set(bucket, Last);
        (window, tabs) = Open(def);
        Press(window, def, tabs[0], ASMKeys.ResetPriorities);
        Count($"{def.defName}, {bucket}: asked", Find.WindowStack.Windows.Count, 2);
        Enter(Find.WindowStack.Windows.OfType<Dialog_MessageBox>().Last());
        Same($"…confirmed: {def.defName} follows the globals in every bucket of it", Own(kind, def), string.Join("/", KindPrioritySettings.GetBuckets(def).Select(_ => "O")));
    }
}

// «Сброс настроек мода»: the window of the mod's settings is the entry class's own (ASMMod.DoSettingsWindowContents) —
// built by its constructor on the stand-ins, drawn frame by frame: the checkboxes and the button record their labels,
// a click queued on a label is made on its frame. The game's window that holds these contents is not on the
// stand-in's stack, so the asking comes alone.
Console.WriteLine("the window of the mod's settings: the checkboxes, and the reset button under them");
var settingsWindow = typeof(ASMMod).GetMethod("DoSettingsWindowContents")!;
var frame = settingsWindow.GetParameters()[0].ParameterType;
ASMMod mod = new(new ModContentPack());
void NewSettings() => mod = new ASMMod(new ModContentPack());
void Draw() => settingsWindow.Invoke(mod, [Activator.CreateInstance(frame)]);
void Click(string label)
{
    Listing_Standard.Clicks.Add(label);
    Draw();
}

// The six settings of the mod: the label of the checkbox in the window, the setting it ticks.
(string Label, Func<ASMSettings, bool> Get, Action<ASMSettings, bool> Set)[] toggles =
[
    (ASMKeys.SettingHideVanillaSlaughterButton, s => s.hideVanillaSlaughterButton, (s, v) => s.hideVanillaSlaughterButton = v),
    (ASMKeys.SettingConfirmGlobalChange, s => s.confirmGlobalChange, (s, v) => s.confirmGlobalChange = v),
    (ASMKeys.SettingShowImpossibleItems, s => s.showImpossibleItems, (s, v) => s.showImpossibleItems = v),
    (ASMKeys.SettingShowRuleProblemsAlert, s => s.showRuleProblemsAlert, (s, v) => s.showRuleProblemsAlert = v),
    (ASMKeys.SettingLogging, s => s.enableLogging, (s, v) => s.enableLogging = v),
    (ASMKeys.SettingUseSlaughterSignals, s => s.useSlaughterSignals, (s, v) => s.useSlaughterSignals = v),
];

// The three weights of the measurements of the slaughter signal (Specs/slaughter-list.md, «Веса измерений в настройках мода»):
// the label of their slider in the window, the setting it sets — the diseases of the core and two measurements outside it,
// as an integration brings its own. Outside the game only the slider of the diseases is drawn — no source of the other two
// measurements is registered — but all three are settings of the mod and go with the reset.
var Third = new SlaughterMeasurement("third", "ASM.TestThirdWeight", "ASM.TestThirdWeightDesc", order: 5);
var Fourth = new SlaughterMeasurement("fourth", "ASM.TestFourthWeight", "ASM.TestFourthWeightDesc", order: 20);
const string ThirdLabel = "ASM.TestThirdWeight";
const string FourthLabel = "ASM.TestFourthWeight";
(string Label, Func<ASMSettings, int> Get, Action<ASMSettings, int> Set)[] weights =
[
    (ThirdLabel, s => s.GetSignalWeight(Third) ?? SlaughterSignalWeightsHelper.Default, (s, v) => s.SetSignalWeight(Third, v)),
    (FourthLabel, s => s.GetSignalWeight(Fourth) ?? SlaughterSignalWeightsHelper.Default, (s, v) => s.SetSignalWeight(Fourth, v)),
    (ASMKeys.SettingSignalWeightDiseases, s => s.GetSignalWeight(SlaughterMeasurement.Diseases) ?? SlaughterSignalWeightsHelper.Default, (s, v) => s.SetSignalWeight(SlaughterMeasurement.Diseases, v)),
];

// The slider's label with its weight: the key of the row, the colon and the percent the game's own GenText.ToStringPercent writes.
string Slider(int weight) => $"{ASMKeys.SettingSignalWeightDiseases}: {(weight / 100f).ToStringPercent()}";

const string Button = ASMKeys.ResetModSettings;

// The mode of a gravship flight (Specs/gravship-settings.md, «Сброс режима»): the dropdown of the row shows the key of
// its label; a choice from the dropdown sets the mode.
string ModeLabel(GravshipSettingsMode mode) => mode switch
{
    GravshipSettingsMode.Carry => ASMKeys.GravshipSettingsCarry,
    GravshipSettingsMode.CarryToNewMap => ASMKeys.GravshipSettingsNewMap,
    _ => ASMKeys.GravshipSettingsStay,
};

// Every setting in the order of the window: on or off, then the mode of a gravship flight. The defaults are what a fresh
// settings has.
string GetToggles(ASMSettings s) => string.Join("/", toggles.Select(toggle => toggle.Get(s) ? "on" : "off"));
string GetValues(ASMSettings s) => GetToggles(s) + "/" + s.gravshipSettingsMode + "/" + string.Join("/", weights.Select(weight => weight.Get(s))) + "/" + s.slaughterGroupingMode;
var defaults = GetValues(new ASMSettings());
void ChangeAll()
{
    foreach (var toggle in toggles)
    {
        toggle.Set(ASMMod.Settings, !toggle.Get(ASMMod.Settings));
    }

    ASMMod.Settings.gravshipSettingsMode = GravshipSettingsMode.Carry;
    ASMMod.Settings.slaughterGroupingMode = SlaughterGroupingMode.ByType;

    foreach (var weight in weights)
    {
        weight.Set(ASMMod.Settings, 200);
    }
}

// The file of the mod's settings as the game writes it on closing the window: the labels written, in letter order.
string GetSettingsFile()
{
    ASMMod.Settings.Write();
    return string.Join(",", (ASMMod.Settings.Written ?? []).Keys.Order(StringComparer.Ordinal));
}

// The frame as the stand-ins recorded it: everything it drew, in its order, and the states of its boxes.
string GetFrame() => string.Join(" | ", Listing_Standard.Drawn);
string GetBoxes() => string.Join("/", Listing_Standard.Boxes.Select(box => box.Ticked ? "on" : "off"));

// The frame as the window is to draw it: the six checkboxes in the order of the window, the dropdown of the gravship mode
// under them, the slider of the weight of the diseases (the one row of the weights drawn without the mods: the core measures
// the diseases itself), then the reset button.
var expectedFrame = $"{string.Join(" | ", toggles.Select(toggle => $"box {toggle.Label}"))} | button {ModeLabel(GravshipSettingsMode.StayWithMap)} | slider {Slider(100)} | button {Button}";
var changedFrame = $"{string.Join(" | ", toggles.Select(toggle => $"box {toggle.Label}"))} | button {ModeLabel(GravshipSettingsMode.Carry)} | slider {Slider(100)} | button {Button}";
var weightsFrame = $"{string.Join(" | ", toggles.Select(toggle => $"box {toggle.Label}"))} | button {ModeLabel(GravshipSettingsMode.Carry)} | slider {Slider(200)} | button {Button}";

NewSettings();
Draw();
Same("the frame: six checkboxes, the dropdown of the mode, the slider of the weight of the diseases, then the reset button under them — «Сброс настроек мода»", GetFrame(), expectedFrame);
ChangeAll();
Draw();
Same("…the same frame with every setting changed — the dropdown now shows A, the slider shows 200 %", GetFrame(), weightsFrame);
Same("…and the boxes of the frame are ticked as the settings are", GetBoxes(), GetToggles(ASMMod.Settings));

Console.WriteLine("the settings at their defaults: nothing to reset — no asking, nothing changes");
NewSettings();
Fresh();
DropMarks();
world = World();
version = SettingsChangeTracker.Version;
Check("fresh settings: nothing to reset", ASMMod.Settings.HasSomethingToReset(), false);
Same("…and the file the game writes on closing holds no setting", GetSettingsFile(), "");
Click(Button);
Count("the button pressed: no asking", Find.WindowStack.Windows.Count, 0);
Check("…and nothing changes — the settings, the kinds, the globals, the change tracker, the maps", GetValues(ASMMod.Settings) == defaults && Still(world, version) && GetMarks() == "clean, clean", true);

Console.WriteLine("every setting changed: asked first, everything back to the defaults on the confirming only");
NewSettings();
Fresh();
SetEverything(cattle);
ChangeAll();
Check("every setting changed: there is something to reset", ASMMod.Settings.HasSomethingToReset(), true);
Same("…and the file the game would write on closing holds all nine settings", GetSettingsFile(),
    "confirmGlobalChange,enableLogging,gravshipSettingsMode,hideVanillaSlaughterButton,showImpossibleItems,showRuleProblemsAlert,signalWeights,slaughterGroupingMode,useSlaughterSignals");
DropMarks();
world = World();
version = SettingsChangeTracker.Version;
var changed = GetValues(ASMMod.Settings);
Click(Button);
asked = Asking("«Сброс настроек мода»", ofMod: true);
Shape(asked, "«Сброс настроек мода»", ASMKeys.ConfirmResetModSettings, ofMod: true);
Check("before the confirming nothing changes — the settings, the kinds, the globals, the change tracker", GetValues(ASMMod.Settings) == changed && Still(world, version), true);
Back(asked);
Count("the way back closes the asking", Find.WindowStack.Windows.Count, 0);
Check("«Назад» changes nothing", GetValues(ASMMod.Settings) == changed && Still(world, version), true);
Click(Button);
Esc(Asking("«Сброс настроек мода» again", ofMod: true));
Count("Esc closes the asking", Find.WindowStack.Windows.Count, 0);
Check("Esc changes nothing", GetValues(ASMMod.Settings) == changed && Still(world, version), true);
Click(Button);
Confirm(Asking("«Сброс настроек мода» a third time", ofMod: true));
Count("the confirming button closes the asking", Find.WindowStack.Windows.Count, 0);
Same("…and every setting is at its default — what a fresh settings has", GetValues(ASMMod.Settings), defaults);
Draw();
Same("…and the next frame shows every box at its default", GetBoxes(), GetToggles(ASMMod.Settings));
Check("…nothing to reset any more", ASMMod.Settings.HasSomethingToReset(), false);
Same("…the file the game writes on closing holds no setting — a value equal to its default is not written", GetSettingsFile(), "");
Check("…the settings of the kinds and the globals are not touched", World() == world, true);
Count("…the change is reported once: the setting of the signals changed, as its checkbox reports it", SettingsChangeTracker.Version - version, 1);
Same("…and both maps of the current game are marked", GetMarks(), "marked, marked");
DropMarks();
Click(Button);
Count("the button pressed again, the settings at their defaults: no asking", Find.WindowStack.Windows.Count, 0);
Check("…and nothing changes — the settings and the change tracker", GetValues(ASMMod.Settings) == defaults && SettingsChangeTracker.Version == version + 1, true);

Console.WriteLine("the mode of a gravship flight: a row of a dropdown in the window of the mod's settings, reset with the rest");
NewSettings();
Fresh();
Draw();
Same("the frame: six checkboxes, the dropdown of the mode showing B, the slider of the weight of the diseases, then the reset button under them", GetFrame(), expectedFrame);
Check("…the tooltip of the row tells what travels with the ship", TooltipHandler.Tips.Any(text => text == ASMKeys.SettingGravshipSettingsDesc), true);
Click(ASMKeys.GravshipSettingsStay);
var menus = Find.WindowStack.Windows.OfType<FloatMenu>().ToList();
Count("…a click on the dropdown opens one menu", menus.Count, 1);
Same("…of the three modes in their order: B, A, C", string.Join(" | ", menus[0].Options.Select(option => option.Label)), $"{ASMKeys.GravshipSettingsStay} | {ASMKeys.GravshipSettingsCarry} | {ASMKeys.GravshipSettingsNewMap}");
menus[0].Options[1].action();
Find.WindowStack.Windows.Remove(menus[0]); // as the game's choosing closes the menu
Same("…choosing A sets the mode to A", ASMMod.Settings.gravshipSettingsMode.ToString(), "Carry");
Draw();
Same("…and the dropdown of the next frame shows A", GetFrame(), changedFrame);
Check("the mode changed alone: there is something to reset", ASMMod.Settings.HasSomethingToReset(), true);
Same("…and the file the game writes on closing names the mode alone", GetSettingsFile(), "gravshipSettingsMode");
DropMarks();
world = World();
version = SettingsChangeTracker.Version;
Click(Button);
Confirm(Asking("«Сброс настроек мода» with only the mode changed", ofMod: true));
Same("…confirmed: the mode is back at B, the checkboxes are as they were", GetValues(ASMMod.Settings), defaults);
Check("…nothing to reset any more", ASMMod.Settings.HasSomethingToReset(), false);
Same("…the file holds nothing again", GetSettingsFile(), "");
Count("…the change tracker is not told: the mode is read at the landing alone", SettingsChangeTracker.Version - version, 0);
Same("…and no map is marked", GetMarks(), "clean, clean");
NewSettings();
Fresh();
DropMarks();
ASMMod.Settings.gravshipSettingsMode = GravshipSettingsMode.CarryToNewMap;
Count("the reset called directly with only C changed tells the tracker nothing", GetReports(ASMMod.Settings.Reset), 0);
Same("…and the mode is back at B", ASMMod.Settings.gravshipSettingsMode.ToString(), "StayWithMap");

Console.WriteLine("the grouping mode of the slaughter manager: written immediately on change, loaded safely, reset with the rest");
var groupingHelper = typeof(ASMSettings).Assembly.GetType("ASM.SlaughterGroupingHelper");
var setGroupingMode = groupingHelper?.GetMethod("SetMode", BindingFlags.Public | BindingFlags.Static);
Check("grouping mode: SlaughterGroupingHelper.SetMode is present", setGroupingMode != null, true);

NewSettings();
Fresh();
DropMarks();
world = World();
version = SettingsChangeTracker.Version;
setGroupingMode!.Invoke(null, [SlaughterGroupingMode.ByType]);
Same("SetMode(ByType): updates the setting field", ASMMod.Settings.slaughterGroupingMode.ToString(), "ByType");
Count("…writes the settings file once immediately", ASMMod.Settings.Writes, 1);
Same("…and the written file holds slaughterGroupingMode alone", string.Join(",", (ASMMod.Settings.Written ?? []).Keys.Order(StringComparer.Ordinal)), "slaughterGroupingMode");
Same("…with value ByType", ASMMod.Settings.Written?["slaughterGroupingMode"]?.ToString() ?? "", "ByType");
Check("…and there is something to reset", ASMMod.Settings.HasSomethingToReset(), true);
Count("…the change tracker is not told", SettingsChangeTracker.Version - version, 0);
Same("…and no map is marked", GetMarks(), "clean, clean");
setGroupingMode.Invoke(null, [SlaughterGroupingMode.None]);
Same("SetMode(None): updates the setting field back to None", ASMMod.Settings.slaughterGroupingMode.ToString(), "None");
Count("…writes the settings file a second time", ASMMod.Settings.Writes, 2);
Check("…written dictionary omits the default", ASMMod.Settings.Written != null && !ASMMod.Settings.Written.ContainsKey("slaughterGroupingMode"), true);
Check("…and nothing to reset any more", ASMMod.Settings.HasSomethingToReset(), false);
Same("…and the settings file is empty", GetSettingsFile(), "");

NewSettings();
Fresh();
DropMarks();
setGroupingMode.Invoke(null, [SlaughterGroupingMode.ByType]);
version = SettingsChangeTracker.Version;
Click(Button);
Confirm(Asking("«Сброс настроек мода» with only the grouping mode changed", ofMod: true));
Same("only grouping mode changed -> confirmed reset restores defaults", GetValues(ASMMod.Settings), defaults);
Check("…nothing to reset any more", ASMMod.Settings.HasSomethingToReset(), false);
Same("…and the file holds nothing again", GetSettingsFile(), "");
Count("…the change tracker is not told", SettingsChangeTracker.Version - version, 0);
Same("…and no map is marked", GetMarks(), "clean, clean");

NewSettings();
Fresh();
DropMarks();
ASMMod.Settings.slaughterGroupingMode = SlaughterGroupingMode.ByMod;
Check("grouping mode changed alone: HasSomethingToReset is true", ASMMod.Settings.HasSomethingToReset(), true);
Count("the reset called directly with only grouping mode changed tells the tracker nothing", GetReports(ASMMod.Settings.Reset), 0);
Same("…and the grouping mode is back at None", ASMMod.Settings.slaughterGroupingMode.ToString(), "None");

// File persistence via ScribeTree: missing field, unknown number, unknown name, valid roundtrips, after Reset.
Same("a fresh settings: grouping mode is None", new ASMSettings().slaughterGroupingMode.ToString(), "None");
var noGroupField = new XmlDocument().CreateElement("SettingsBlock");
var readMissing = new ASMSettings();
ScribeTree.Load(noGroupField, () => readMissing.ExposeData());
Same("a config without slaughterGroupingMode reads as None", readMissing.slaughterGroupingMode.ToString(), "None");

var badNumDoc = new XmlDocument();
var badNumRoot = badNumDoc.CreateElement("SettingsBlock");
badNumDoc.AppendChild(badNumRoot);
badNumRoot.AppendChild(badNumDoc.CreateElement("slaughterGroupingMode")).InnerText = "7";
var readBadNum = new ASMSettings();
ScribeTree.Load(badNumRoot, () => readBadNum.ExposeData());
Same("a config with undefined enum number 7 falls back to None", readBadNum.slaughterGroupingMode.ToString(), "None");

var badNameDoc = new XmlDocument();
var badNameRoot = badNameDoc.CreateElement("SettingsBlock");
badNameDoc.AppendChild(badNameRoot);
badNameRoot.AppendChild(badNameDoc.CreateElement("slaughterGroupingMode")).InnerText = "NoSuchMode";
var readBadName = new ASMSettings { slaughterGroupingMode = SlaughterGroupingMode.ByResource };
var badNameThrew = false;
try
{
    ScribeTree.Load(badNameRoot, () => readBadName.ExposeData());
}
catch
{
    badNameThrew = true;
}
Check("a config with unknown enum name loads without exception", badNameThrew, false);
Same("…and falls back to None", readBadName.slaughterGroupingMode.ToString(), "None");

foreach (var mode in new[] { SlaughterGroupingMode.ByMod, SlaughterGroupingMode.ByType, SlaughterGroupingMode.ByResource })
{
    var savedTree = ScribeTree.Save(new ASMSettings { slaughterGroupingMode = mode }.ExposeData);
    Same($"the settings {mode} write slaughterGroupingMode={mode}", savedTree["slaughterGroupingMode"]?.InnerText ?? "(not written)", mode.ToString());
    var reloaded = new ASMSettings();
    ScribeTree.Load(savedTree, () => reloaded.ExposeData());
    Same($"…and reading back restores {mode}", reloaded.slaughterGroupingMode.ToString(), mode.ToString());
}

var resetSettings = new ASMSettings { slaughterGroupingMode = SlaughterGroupingMode.ByType };
resetSettings.Reset();
var afterResetTree = ScribeTree.Save(resetSettings.ExposeData);
Same("after Reset, ScribeTree.Save omits slaughterGroupingMode", afterResetTree["slaughterGroupingMode"]?.InnerText ?? "(not written)", "(not written)");

Console.WriteLine("…Enter confirms too");
NewSettings();
Fresh();
ChangeAll();
Click(Button);
Enter(Asking("«Сброс настроек мода»", ofMod: true));
Count("Enter closes the asking", Find.WindowStack.Windows.Count, 0);
Same("…and every setting is at its default", GetValues(ASMMod.Settings), defaults);

Console.WriteLine("one setting changed at a time: asked, and back at its default on the confirming — every setting is among the reset ones");
foreach (var toggle in toggles)
{
    NewSettings();
    Fresh();
    toggle.Set(ASMMod.Settings, !toggle.Get(ASMMod.Settings));
    Check($"{toggle.Label}: changed alone, there is something to reset", ASMMod.Settings.HasSomethingToReset(), true);
    Click(Button);
    Confirm(Asking($"«Сброс настроек мода» with only {toggle.Label} changed", ofMod: true));
    Same($"…confirmed: {toggle.Label} is back at its default, the others are as they were", GetValues(ASMMod.Settings), defaults);
    Check("…nothing to reset any more", ASMMod.Settings.HasSomethingToReset(), false);
}

Console.WriteLine("one weight changed at a time: asked, and back at its default on the confirming — every weight is among the reset ones");
foreach (var weight in weights)
{
    NewSettings();
    Fresh();
    weight.Set(ASMMod.Settings, 0);
    Check($"{weight.Label}: changed alone, there is something to reset", ASMMod.Settings.HasSomethingToReset(), true);
    Click(Button);
    Confirm(Asking($"«Сброс настроек мода» with only {weight.Label} changed", ofMod: true));
    Same($"…confirmed: {weight.Label} is back at its default, the others are as they were", GetValues(ASMMod.Settings), defaults);
    Check("…nothing to reset any more", ASMMod.Settings.HasSomethingToReset(), false);
}

Console.WriteLine("the change tracker: told by a change of the setting of the signals or of a weight — by the button and by the reset called directly");
foreach (var toggle in toggles)
{
    NewSettings();
    Fresh();
    DropMarks();
    version = SettingsChangeTracker.Version;
    toggle.Set(ASMMod.Settings, !toggle.Get(ASMMod.Settings));
    Click(Button);
    Confirm(Asking($"«Сброс настроек мода» with only {toggle.Label} changed", ofMod: true));
    var signals = toggle.Label == ASMKeys.SettingUseSlaughterSignals;
    Count($"{toggle.Label}: the tracker moved", SettingsChangeTracker.Version - version, signals ? 1 : 0);
    Same("…the maps of the current game", GetMarks(), signals ? "marked, marked" : "clean, clean");
}

foreach (var weight in weights)
{
    NewSettings();
    Fresh();
    DropMarks();
    version = SettingsChangeTracker.Version;
    weight.Set(ASMMod.Settings, 0);
    Click(Button);
    Confirm(Asking($"«Сброс настроек мода» with only {weight.Label} changed", ofMod: true));
    Count($"{weight.Label}: the tracker moved", SettingsChangeTracker.Version - version, 1);
    Same("…the maps of the current game", GetMarks(), "marked, marked");
}

NewSettings();
Fresh();
DropMarks();
ASMMod.Settings.enableLogging = true;
Count("the reset called directly: a setting read at every use tells the tracker nothing", GetReports(ASMMod.Settings.Reset), 0);
Same("…and marks no map", GetMarks(), "clean, clean");
ASMMod.Settings.useSlaughterSignals = false;
Count("…the setting of the signals tells the tracker once", GetReports(ASMMod.Settings.Reset), 1);
Same("…and marks both maps", GetMarks(), "marked, marked");
DropMarks();
ASMMod.Settings.SetSignalWeight(SlaughterMeasurement.Diseases, 300);
Count("…a weight of the measurements tells the tracker once", GetReports(ASMMod.Settings.Reset), 1);
Same("…and marks both maps", GetMarks(), "marked, marked");
Count("…a reset with nothing to undo tells the tracker nothing", GetReports(ASMMod.Settings.Reset), 0);

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

// What the window of a kind's settings needs of its host: the kind's settings and the globals — the very objects the
// resets change.
sealed class Provider(GlobalSettings globals, Dictionary<ThingDef, KindSettings> kinds) : ISettingsProvider
{
    public KindSettings GetKindSettings(ThingDef def) => kinds[def];

    public GlobalSettings GlobalSettings => globals;

    public Dictionary<ThingDef, KindSettings> AllKindSettings => kinds;
}
