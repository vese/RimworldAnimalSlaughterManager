// The asking before a change of a global age direction — Specs/kind-settings.md, спека 6 — on the real assembly
// outside the game: who a change reaches and when it is asked («Общие настройки»), what the "don't show again" box
// turns off and writes («Чекбокс «Больше не показывать»»), the asking going with the window that opened it
// («Подтверждение закрывается вместе с окном вида»), the change made without the asking («Выключенное
// предупреждение») and the mod's setting in the file of the mod's settings («Настройка предупреждения в настройках
// мода»). The game's assemblies are stand-ins: the window stack keeps what was added to it and what it was asked to
// remove, and the dialog is driven as the player would — the state of its box, then its confirm. The look of the
// window is the game's; what the stand-ins hold of it is the rects — the one the dialog gives the box of the game
// and the ones of its own row — by which the placing of the row over the buttons is judged.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using ASM;
using UnityEngine;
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

// The mod's setting of the asking: the tab reads it, the dialog turns it off.
var asking = ASMMod.Settings = new ASMSettings();

// A fresh world at every step: the globals all "oldest first"; a kind with sexes and a kind without, both following
// the globals; a kind with a direction of its own in one of its four buckets.
GlobalSettings globals = null!;
Dictionary<ThingDef, KindSettings> kinds = null!;
ThingDef cow = null!, lumen = null!, hare = null!;
KindSettings follower = null!, sexlessFollower = null!, own = null!;

void Fresh()
{
    Find.WindowStack.Windows.Clear();
    asking.confirmGlobalChange = true;
    globals = new GlobalSettings();
    cow = new ThingDef { defName = "Cow", race = new RaceProperties { hasGenders = true } };
    lumen = new ThingDef { defName = "Lumen", race = new RaceProperties { hasGenders = false } };
    hare = new ThingDef { defName = "Hare", race = new RaceProperties { hasGenders = true } };
    follower = new KindSettings(globals);
    sexlessFollower = new KindSettings(globals);
    own = new KindSettings(globals);
    own.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
    kinds = new Dictionary<ThingDef, KindSettings> { [cow] = follower, [lumen] = sexlessFollower, [hare] = own };
}

const SlaughterPreference First = SlaughterPreference.OldestFirst;
const SlaughterPreference Last = SlaughterPreference.YoungestFirst;
// The same as the file and the interface name them.
const string Old = nameof(SlaughterPreference.OldestFirst);
const string Young = nameof(SlaughterPreference.YoungestFirst);

string Global(RuleBucket bucket) => globals.preferenceSettings.Get(bucket).ToString();

// The directions of the kind's buckets, in their order: "oldest first" is O, "youngest first" is Y.
string Dirs(KindSettings kind, ThingDef def) => string.Join("/", KindPrioritySettings.GetBuckets(def).Select(bucket => kind.preferenceSettings.Get(bucket) == First ? "O" : "Y"));

// All six directions of the settings, in the order of the buckets: the ones a kind has not are looked at too — a
// change must not reach them.
string All(BasePreferenceSettings s) => string.Join("/", Enum.GetValues<RuleBucket>().Select(s.Get));

bool Untouched() =>
    Global(RuleBucket.AdultMale) == Old && Global(RuleBucket.AdultSexless) == Old && Global(RuleBucket.YoungFemale) == Old
    && Dirs(follower, cow) == "O/O/O/O" && All(sexlessFollower.preferenceSettings) == $"{Old}/{Old}/{Old}/{Old}/{Old}/{Old}" && All(own.preferenceSettings) == $"{Old}/{Old}/{Young}/{Old}/{Old}/{Old}";

void Change(RuleBucket bucket) => GlobalSettingsChangeHelper.Change(globals, kinds, bucket, Last);

// The asking as the player gets it: one window of the mod's dialog on the stack, on top of it.
Dialog_ConfirmGlobalChange Asking()
{
    var windows = Find.WindowStack.Windows.ToList();
    var askings = windows.OfType<Dialog_ConfirmGlobalChange>().ToList();
    Count("the asking is one window on the stack, the mod's dialog", askings.Count, 1);
    Check("…on top of the stack", windows.Count > 0 && windows[^1] is Dialog_ConfirmGlobalChange, true);
    Check("…a message box of the game, as every asking", askings.Count == 1 && askings[0] is Dialog_MessageBox, true);
    return askings[^1];
}

Console.WriteLine("the general settings: the change is asked first, then reaches the kinds that follow the globals");
Fresh();
var version = SettingsChangeTracker.Version;
Change(RuleBucket.AdultMale);
var asked = Asking();
Same("the asking carries the text of the warning for the changed bucket", asked.text.ToString(), $"{ASMKeys.ConfirmGlobalChange}[{KindPrioritySettings.GetTitle(null, RuleBucket.AdultMale)}]");
Check("before the confirming nothing changes — the globals, the kinds, the change tracker", Untouched() && SettingsChangeTracker.Version == version, true);
asked.Confirm();
Same("confirmed: the global of the bucket", Global(RuleBucket.AdultMale), Young);
Same("the kind that followed the globals takes the direction in this bucket", Dirs(follower, cow), "Y/O/O/O");
Same("a kind that follows the globals but has no such bucket is not touched", Dirs(sexlessFollower, lumen), "O/O");
Same("a kind with a direction of its own is not touched — not in the bucket that happened to match either", Dirs(own, hare), "O/O/Y/O");
Check("the change is told to the caches", SettingsChangeTracker.Version > version, true);
Same("the buckets the kind without a sex has not are left alone — all six of its settings", All(sexlessFollower.preferenceSettings), $"{Old}/{Old}/{Old}/{Old}/{Old}/{Old}");
Same("…as are all six of the kind with a direction of its own", All(own.preferenceSettings), $"{Old}/{Old}/{Young}/{Old}/{Old}/{Old}");
Find.WindowStack.Windows.Clear();

Change(RuleBucket.AdultSexless);
Asking().Confirm();
Same("a bucket of the kinds without a sex: the global", Global(RuleBucket.AdultSexless), Young);
Same("…taken by the kind without a sex that follows the globals", Dirs(sexlessFollower, lumen), "Y/O");
Same("…not by the kind that follows the globals and has no such bucket", Dirs(follower, cow), "Y/O/O/O");
Same("…nor by the kind with a direction of its own", Dirs(own, hare), "O/O/Y/O");
Find.WindowStack.Windows.Clear();

version = SettingsChangeTracker.Version;
Change(RuleBucket.AdultSexless);
Count("the direction that already stands: no asking", Find.WindowStack.Windows.Count, 0);
Check("…and nothing changes", SettingsChangeTracker.Version == version && Global(RuleBucket.AdultSexless) == Young && Dirs(sexlessFollower, lumen) == "Y/O", true);

Console.WriteLine("the \"don't show again\" box of the asking");
Fresh();
var writes = asking.Writes;
Change(RuleBucket.AdultMale);
var box = Asking();
Check("the box is unticked when the asking opens", box.DontShowAgain, false);
Same("the way back is the game's own", box.buttonBText ?? "", "GoBack");
Check("…with no action of its own", box.buttonBAction == null, true);
Check("Enter is the confirming button", box.acceptAction?.Equals(box.buttonAAction) == true, true);
box.cancelAction?.Invoke();
Find.WindowStack.Windows.Clear();
Check("closed without the confirming — the way back, Esc — the globals and the kinds stay", Untouched(), true);
Check("…and the setting of the asking stays on", asking.confirmGlobalChange, true);
Count("…and the file of the mod's settings is not written", asking.Writes - writes, 0);

Change(RuleBucket.AdultMale);
var kept = Asking();
kept.Confirm();
Find.WindowStack.Windows.Clear();
Check("confirmed with the box unticked: the change is made", Global(RuleBucket.AdultMale) == Young && Dirs(follower, cow) == "Y/O/O/O", true);
Check("…and the asking stays on", asking.confirmGlobalChange, true);
Count("…and the file of the mod's settings is not written", asking.Writes - writes, 0);
Change(RuleBucket.YoungMale);
Count("the next change is asked again", Find.WindowStack.Windows.Count, 1);
Find.WindowStack.Windows.Clear();

Change(RuleBucket.YoungMale);
var ticked = Asking();
ticked.DontShowAgain = true;
ticked.acceptAction?.Invoke();
Check("confirmed by Enter with the box ticked: the change is made", Global(RuleBucket.YoungMale) == Young && Dirs(follower, cow) == "Y/Y/O/O", true);
Check("…and the asking is turned off", asking.confirmGlobalChange, false);
Count("…and the mod's settings are written at once — the game writes them only from its own windows", asking.Writes - writes, 1);
Check("…with the asking off in what was written", asking.Written?.TryGetValue("confirmGlobalChange", out var inFile) == true && inFile is false, true);

Console.WriteLine("the asking turned off: the change is made at once");
Find.WindowStack.Windows.Clear();
version = SettingsChangeTracker.Version;
Change(RuleBucket.YoungFemale);
Count("no window", Find.WindowStack.Windows.Count, 0);
Same("at once: the global of the bucket", Global(RuleBucket.YoungFemale), Young);
Same("…the kind that follows the globals", Dirs(follower, cow), "Y/Y/O/Y");
Same("…not the kind without this bucket", Dirs(sexlessFollower, lumen), "O/O");
Same("…nor the kind with a direction of its own", Dirs(own, hare), "O/O/Y/O");
Check("…told to the caches as a confirmed one", SettingsChangeTracker.Version > version, true);
version = SettingsChangeTracker.Version;
Change(RuleBucket.YoungFemale);
Count("the direction that already stands: nothing", Find.WindowStack.Windows.Count == 0 && SettingsChangeTracker.Version == version ? 0 : 1, 0);

asking.confirmGlobalChange = true;
Change(RuleBucket.AdultSexless);
Asking();
Find.WindowStack.Windows.Clear();
Same("turned back on, the asking asks again — and until confirmed nothing changes", Global(RuleBucket.AdultSexless), Old);

Console.WriteLine("the mod's setting of the asking in the file of the mod's settings");
var settings = new ASMSettings();
Check("on by default", settings.confirmGlobalChange, true);
var saved = Scribe_Values.Save(settings.ExposeData);
Check("a value by default is not written to the file", saved.ContainsKey("confirmGlobalChange"), false);
settings.confirmGlobalChange = false;
saved = Scribe_Values.Save(settings.ExposeData);
Check("turned off, it is written under its name", saved.TryGetValue("confirmGlobalChange", out var written) && written is false, true);
var loaded = new ASMSettings();
Scribe_Values.Load(saved, loaded.ExposeData);
Check("and read back after a restart of the game", loaded.confirmGlobalChange, false);
Scribe_Values.Load(saved, settings.ExposeData);
Check("…into the settings it was written from too", settings.confirmGlobalChange, false);

// A file from before the setting: the two the mod had then.
var old = new ASMSettings();
Scribe_Values.Load(new Dictionary<string, object?> { ["enableLogging"] = true, ["hideVanillaSlaughterButton"] = true }, old.ExposeData);
Check("a file from before the setting is read without an error, the asking is on", old.confirmGlobalChange, true);
Check("…and the two settings of that time are read as they were", old.enableLogging && old.hideVanillaSlaughterButton, true);

Console.WriteLine("the asking goes with the window that opened it");
Fresh();
writes = asking.Writes;
var owner = new Dialog_KindSlaughterSettings(new Provider(globals, kinds), cow);
Find.WindowStack.Windows.Add(owner);
var removals = Find.WindowStack.Removals.Count;
Change(RuleBucket.AdultMale);
var hanging = Asking();
owner.Close();
Count("the window of the kind's settings closes with its asking still up: nothing is left on the stack", Find.WindowStack.Windows.Count, 0);
Check("…the asking was closed by its window, without the closing sound — the window's own is the one heard", Find.WindowStack.Removals.Count == removals + 2 && Find.WindowStack.Removals[^2] == ((Window)hanging, false) && Find.WindowStack.Removals[^1] == (owner, true), true);
Check("…nothing applied — the globals and the kinds stay", Untouched(), true);
Check("…and the setting of the asking stays on", asking.confirmGlobalChange, true);
Count("…and the file of the mod's settings is not written", asking.Writes - writes, 0);

// An asking closed before — by the way back, by the confirming — leaves the window to close as it always did.
Change(RuleBucket.AdultMale);
var gone = Asking();
gone.cancelAction?.Invoke();
gone.Close();
removals = Find.WindowStack.Removals.Count;
owner = new Dialog_KindSlaughterSettings(new Provider(globals, kinds), cow);
Find.WindowStack.Windows.Add(owner);
owner.Close();
Count("the asking closed before (Esc): the window closes as it always did, removing itself alone", Find.WindowStack.Removals.Count - removals, 1);
Check("…nothing applied either", Untouched(), true);

Console.WriteLine("the row of the box stands over the buttons of the box — as the checkboxes in the game's own Dialog_ConfirmModUpload");
Fresh();
Change(RuleBucket.AdultMale);
var drawn = Asking();
Widgets.LabeledChecks.Clear();
drawn.DontShowAgain = true;

// The rect the game gives a window of the box's size — 640 x 460 (InitialSize) less the margins of a window, 18 px
// each — at the origin, as the game passes it. What the game's box draws in it is not seen here: the stand-in only
// remembers the rect, and the game's measures — the buttons in the last 35 px — are the stand-in's (Messages.cs).
var window = new Rect(0f, 0f, 604f, 424f);
drawn.DoWindowContents(window);
Check("the box of the game is told to draw: the text and the buttons are its", Dialog_MessageBox.DrawnIn.HasValue, true);
Check("…in the whole rect of the window — its text and its buttons stay where the game puts them", Dialog_MessageBox.DrawnIn == window, true);
Count("…and over its buttons the mod draws one row, a labeled checkbox", Widgets.LabeledChecks.Count, 1);
var row = Widgets.LabeledChecks.Count > 0 ? Widgets.LabeledChecks[0].rect : default;
var buttons = Dialog_MessageBox.Buttons;
Check("the row stands over the buttons, not under them: its low edge is above the buttons' top", row.yMax <= buttons.yMin, true);
Same("…right over them — the gap between the row and the buttons", $"{buttons.yMin - row.yMax}", "6");
Check("…as wide as the box, from its left edge", row.x == window.x && row.width == window.width, true);
Check("…tall enough for the game's checkbox", row.height >= Widgets.CheckboxSize, true);
Check("…it is the mod's «don't show again» box: the label is its key", Widgets.LabeledChecks.Count == 1 && Widgets.LabeledChecks[0].label == ASMKeys.ConfirmGlobalChangeDontShowAgain.Translate().ToString(), true);
Check("…bound to the state of the box of the asking — ticked here before the drawing", Widgets.LabeledChecks.Count == 1 && Widgets.LabeledChecks[0].ticked, true);
Find.WindowStack.Windows.Clear();

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

// What the window of a kind's settings needs of its host: the kind's settings and the globals — the very objects the
// asking changes.
sealed class Provider(GlobalSettings globals, Dictionary<ThingDef, KindSettings> kinds) : ISettingsProvider
{
    public KindSettings GetKindSettings(ThingDef def) => kinds[def];

    public GlobalSettings GlobalSettings => globals;

    public Dictionary<ThingDef, KindSettings> AllKindSettings => kinds;
}
