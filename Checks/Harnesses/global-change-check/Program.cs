// The asking before a change of a global age direction — Specs/kind-settings.md, спека 6 — on the real assembly
// outside the game: who a change reaches and when it is asked («Общие настройки»), the lists of the kinds it reaches
// and does not reach («Списки видов в подтверждении») — of the bucket's sex alone, a list with nothing to show not
// drawn —, the number of the kinds without settings of their own in the title of the first list and at its end
// («Виды без настроек забоя в подтверждении»), what the "don't show again" box
// turns off and writes («Чекбокс «Больше не показывать»»), the change made without the asking («Выключенное
// предупреждение») and the mod's setting in the file of the mod's settings («Настройка предупреждения в настройках
// мода»). The game's assemblies are stand-ins: the window stack keeps what was added to it and what it was asked to
// remove, and the dialog is driven as the player would — the state of its box, then its confirm. The look of the
// window is the game's; what the stand-ins hold of it is the rects — the one the dialog gives the box of the game,
// the ones of its own row and of the labels and the scroll view of its lists — by which the placing of the row over
// the buttons and of the lists between the text and the row is judged, and the height of the text — in the font
// standing — and of the screen, and the font and the way of every label of the lists.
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

Console.WriteLine("the lists of the kinds in the asking — whom the change reaches and whom it does not");
const float LineHeight = 24f;   // the game's line of the small font (Text.cs: 20 px) with the mod's padding, 2 px over and under
const float ListsGap = 10f;
const float Margin = 18f;
float TextHeight(Dialog_ConfirmGlobalChange asking) => Text.CalcHeight(asking.text.ToString(), 640f - 2f * Margin - UIConstants.ScrollbarWidth);

// The rect the game gives a window of the size the asking asks for (InitialSize), less the margins of a window.
Rect Inner(Dialog_ConfirmGlobalChange asking) => new(0f, 0f, asking.InitialSize.x - 2f * Margin, asking.InitialSize.y - 2f * Margin);

// The asking drawn once: its labels — the texts of the lists, each with the way and the font it was drawn in — are
// returned, its scroll view stays in the stand-in.
(Rect rect, string label, bool ellipsed, GameFont font)[] Drawn(Dialog_ConfirmGlobalChange asking)
{
    Widgets.Labels.Clear();
    Widgets.ScrollViews.Clear();
    asking.DoWindowContents(Inner(asking));

    return [.. Widgets.Labels];
}

string GetLabel(ThingDef def) => def.LabelCap.ToString();
string GetNames(IReadOnlyList<ThingDef> kinds) => string.Join(", ", kinds.Select(GetLabel));
Dictionary<ThingDef, string> GetSnapshot() => kinds.ToDictionary(pair => pair.Key, pair => All(pair.Value.preferenceSettings));
string GetWritten(Dictionary<ThingDef, string> before) => string.Join(", ", kinds.Where(pair => All(pair.Value.preferenceSettings) != before[pair.Key]).Select(pair => GetLabel(pair.Key)));

// The mod's lists name a kind by the label of its def: here the labels are not the def names, to tell them apart.
cow.label = "the cow kind";
lumen.label = "the lumen kind";
hare.label = "the hare kind";
var before = GetSnapshot();
Change(RuleBucket.AdultMale);
var listed = Asking();
Same("the first list is the kinds the confirming writes the direction to — the follower that has the bucket", GetNames(listed.GetReachedKinds()), "The cow kind");
Same("the second list is every other kind of the settings of the bucket's sex — the kind with a direction of its own; the follower without the bucket is a kind without a sex —, by the def names", GetNames(listed.GetNotReachedKinds()), "The hare kind");
Check("a bucket of males and females names no kind without a sex in either list — it has no such bucket: the change is not about its animals", !listed.GetReachedKinds().Contains(lumen) && !listed.GetNotReachedKinds().Contains(lumen), true);
listed.Confirm();
Same("confirmed: the first list is exactly what was written — and nothing of the second list", GetWritten(before), GetNames(listed.GetReachedKinds()));
Find.WindowStack.Windows.Clear();

before = GetSnapshot();
Change(RuleBucket.AdultSexless);
listed = Asking();
Same("a bucket of the kinds without a sex: the first list is the follower that has the bucket — the kind without a sex", GetNames(listed.GetReachedKinds()), "The lumen kind");
Count("…the second list is empty: the follower without the bucket and the kind with a direction of its own are kinds with sexes — of the other sex", listed.GetNotReachedKinds().Count, 0);
Check("a bucket without a sex names no kind with sexes in either list — they have no such bucket", !listed.GetReachedKinds().Contains(cow) && !listed.GetNotReachedKinds().Contains(cow) && !listed.GetReachedKinds().Contains(hare) && !listed.GetNotReachedKinds().Contains(hare), true);
listed.Confirm();
Same("…and again the first list is what was written", GetWritten(before), GetNames(listed.GetReachedKinds()));
Find.WindowStack.Windows.Clear();

// The order of the lists is the one of the def names: whatever order the kinds got their settings in, and whatever they are called.
ThingDef Kind(string defName, string label) => new() { defName = defName, label = label, race = new RaceProperties { hasGenders = true } };
var first = new Dictionary<ThingDef, KindSettings> { [Kind("Zebra", "aaa")] = new(globals), [Kind("Alpaca", "mmm")] = new(globals), [Kind("Muffalo", "zzz")] = new(globals) };
GlobalSettingsChangeHelper.Change(globals, first, RuleBucket.YoungMale, Last);
var ordered = Asking();
Same("the order of the lists is the one of the def names — not of the kinds' names, which the other language changes", GetNames(ordered.GetReachedKinds()), "Mmm, Zzz, Aaa");
Count("…every kind of the settings takes the change here: the second list is empty", ordered.GetNotReachedKinds().Count, 0);
var lines = Drawn(ordered);
Same("the first list is named with its number: the kinds it names and the kinds without settings of their own — here the three kinds, and no such kind", lines.Length > 0 ? lines[0].label : "(no line)", $"{ASMKeys.ConfirmGlobalChangeReached}[3]");
Count("the second list is empty — every kind takes the change: it is not drawn at all, neither its title nor a line under it", lines.Length, 4);
Same("…the first list's kinds are drawn right under its title, the last of them in the last line", lines.Length > 3 ? lines[3].label : "(no line)", "Aaa");
Check("…and the list that is not drawn takes no line: the view is four lines tall — the title and three kinds, no air of a second list", Widgets.ScrollViews.Count == 1 && Mathf.Abs(Widgets.ScrollViews[0].viewRect.height - 4f * LineHeight) < 0.01f, true);
Check("…as is the window: as tall as its margins, text, gaps, the four lines, the row and the buttons", Mathf.Abs(ordered.InitialSize.y - (2f * Margin + TextHeight(ordered) + 2f * ListsGap + 4f * LineHeight + 35f + 6f + 28f)) < 0.01f, true);
Find.WindowStack.Windows.Clear();

var second = new Dictionary<ThingDef, KindSettings> { [Kind("Muffalo", "zzz")] = new(globals), [Kind("Alpaca", "mmm")] = new(globals), [Kind("Zebra", "aaa")] = new(globals) };
GlobalSettingsChangeHelper.Change(globals, second, RuleBucket.YoungFemale, Last);
Same("…the same whatever order the kinds got their settings in", GetNames(Asking().GetReachedKinds()), "Mmm, Zzz, Aaa");
Find.WindowStack.Windows.Clear();

// A kind's name too long for its line: one line all the same — the game's label with an ellipsis cuts the name, and
// the next kind stands exactly one line lower. The title stays a plain label.
Fresh();
var longKind = Kind("Aardvark", "a name of a kind far too long for its line " + new string('w', 120));
GlobalSettingsChangeHelper.Change(globals, new Dictionary<ThingDef, KindSettings> { [longKind] = new(globals), [Kind("Zebra", "zzz")] = new(globals) }, RuleBucket.AdultMale, Last);
var longAsked = Asking();
lines = Drawn(longAsked);
Check("a kind's name too long for its line is drawn by the game's one-line label with an ellipsis", lines.Length > 1 && lines[1].ellipsed && lines[1].label == GetLabel(longKind), true);
Check("…as one line of the small font", lines.Length > 1 && Mathf.Abs(lines[1].rect.height - Text.LineHeight) < 0.01f, true);
Check("…and the next kind stands exactly one line lower — the name does not run over it", lines.Length > 2 && lines[2].ellipsed && Mathf.Abs(lines[2].rect.y - lines[1].rect.y - LineHeight) < 0.01f, true);
Check("…the title stays a plain label, and the empty second list is not drawn — three lines in all", lines.Length == 3 && !lines[0].ellipsed, true);
Find.WindowStack.Windows.Clear();

// Both lists empty (the fifth round of ASM-0033, «Списки видов в подтверждении»): the kind without a sex alone is
// of the other sex for a bucket of males and females — it is named by neither list. Neither is drawn: no title, no
// line, no scroll view; the window is the text of the question, the air of the lists, the row of the box and the
// buttons, and the row stands by the drawn lines — right under the air. The asking asks as before.
Fresh();
kinds = new Dictionary<ThingDef, KindSettings> { [lumen] = sexlessFollower };
Change(RuleBucket.AdultMale);
var none = Asking();
Count("no kind of the bucket's sex — a kind without a sex alone: the first list is empty", none.GetReachedKinds().Count, 0);
Count("…and the second too", none.GetNotReachedKinds().Count, 0);
Widgets.LabeledChecks.Clear();
lines = Drawn(none);
Count("both lists empty: neither is drawn — no title, no line", lines.Length, 0);
Count("…no scroll view either", Widgets.ScrollViews.Count, 0);
Check("…the window is as tall as the text of the question, the air over the lists and under them, the row of the box and its buttons — no line of the lists", Mathf.Abs(none.InitialSize.y - (2f * Margin + TextHeight(none) + 2f * ListsGap + 35f + 6f + 28f)) < 0.01f, true);
var noneRow = Widgets.LabeledChecks.Count > 0 ? Widgets.LabeledChecks[^1].rect : default;
Check("…the row of the box is drawn, right under the air of the lists — by the drawn lines", Widgets.LabeledChecks.Count == 1 && Mathf.Abs(noneRow.y - (TextHeight(none) + 2f * ListsGap)) < 0.01f, true);
Check("…the box of the game is drawn in the whole rect of the window — its text and its buttons", Dialog_MessageBox.DrawnIn == Inner(none), true);
Same("…and the asking carries the text of the question as before", none.text.ToString(), $"{ASMKeys.ConfirmGlobalChange}[{KindPrioritySettings.GetTitle(null, RuleBucket.AdultMale)}]");
none.Confirm();
Same("confirmed all the same: the global of the bucket", Global(RuleBucket.AdultMale), Young);
Check("…and the kind of the other sex is not touched", Dirs(sexlessFollower, lumen) == "O/O", true);
Find.WindowStack.Windows.Clear();

// The second list alone: no kind takes the change and one kind of the bucket's sex does not — the first list is not
// drawn, and the second stands at the top of the view, without the air of a first list over it.
kinds = new Dictionary<ThingDef, KindSettings> { [hare] = own };
Change(RuleBucket.YoungMale);
var secondOnly = Asking();
Count("only the second list: the first is empty — no kind takes the change, and no kind without settings", secondOnly.GetReachedKinds().Count + secondOnly.GetKindsWithoutSettingsCount(), 0);
lines = Drawn(secondOnly);
Count("…it is not drawn: two lines — the second list's title and its kind", lines.Length, 2);
Same("…the title at the top of the view, with the number of its kinds", lines.Length > 0 ? lines[0].label : "(no line)", $"{ASMKeys.ConfirmGlobalChangeNotReached}[1]");
Same("…and the kind under it", lines.Length > 1 ? lines[1].label : "(no line)", GetLabel(hare));
Check("…the title on the top line of the view — no air of the first list over it", lines.Length > 1 && Mathf.Abs(lines[0].rect.y) < 0.01f, true);
Check("…the view three lines tall — the two drawn and the floor of three lines of the lists, as before — without the air between the lists", Widgets.ScrollViews.Count == 1 && Mathf.Abs(Widgets.ScrollViews[0].viewRect.height - 3f * LineHeight) < 0.01f, true);
Check("…and the window as tall as its margins, text, gaps, the three lines, the row and the buttons", Mathf.Abs(secondOnly.InitialSize.y - (2f * Margin + TextHeight(secondOnly) + 2f * ListsGap + 3f * LineHeight + 35f + 6f + 28f)) < 0.01f, true);
Find.WindowStack.Windows.Clear();

Console.WriteLine("the lists in a scroll view between the text and the row of the box: the window grows with them up to ten lines, and no higher than the screen's room");
Dictionary<ThingDef, KindSettings> Many(int count)
{
    var map = new Dictionary<ThingDef, KindSettings>();

    for (var i = 0; i < count; i++)
    {
        map[Kind($"Kind{i:D3}", $"kind {i}")] = new(globals);
    }

    return map;
}

// A fresh world with as many kinds following the globals, and the asking for a change they all take.
Dialog_ConfirmGlobalChange AskingOf(int count)
{
    Fresh();
    GlobalSettingsChangeHelper.Change(globals, Many(count), RuleBucket.AdultMale, Last);

    return Asking();
}

(Rect outRect, Rect viewRect) Area() => Widgets.ScrollViews.Count > 0 ? Widgets.ScrollViews[0] : (outRect: default, viewRect: default);

var font = Text.Font;
var few = AskingOf(3);
Check("the asking measures its text in the game's small font and leaves the font as it found it", Text.Font == font, true);

// Whatever font stands when the asking opens — here the medium one, whose line is taller in the stand-in: the text
// is measured in the small font all the same, and the font is given back.
Text.Font = GameFont.Medium;
var inMedium = AskingOf(3);
Check("opened with another font standing — the medium one: the text is measured in the small font all the same, the window is as tall", Mathf.Abs(inMedium.InitialSize.y - few.InitialSize.y) < 0.01f, true);
Check("…and the font is given back as it stood", Text.Font == GameFont.Medium, true);
Text.Font = font;

// The ceiling of the lists (the round 3 of ASM-0033, «Списки видов в подтверждении»): ten lines — titles and lines of
// kinds together; the air between two drawn lists is not counted in the ten, and with one list — as in every world
// here, the second being empty since the fifth round — there is none. More kinds do not make the window taller: they scroll.
const float TenLines = 10f * LineHeight;
var many = AskingOf(80);
Check("the window grows with the lists", Inner(many).height > Inner(few).height, true);
Check("…but no taller than ten lines of the lists: as tall as its margins, text, gaps, ten lines, the row and the buttons", Mathf.Abs(many.InitialSize.y - (2f * Margin + TextHeight(many) + 2f * ListsGap + TenLines + 35f + 6f + 28f)) < 0.01f, true);
Check("…and so lower than the screen's room, whatever the number of the kinds", many.InitialSize.y < UI.screenHeight - 2f * Margin, true);
Check("what fits is not cut: the window of a few kinds is lower than the ten lines", few.InitialSize.y < many.InitialSize.y, true);

// A title and nine kinds are ten lines: the last size without scrolling. One kind more makes eleven: the area stays
// as it was, and the view goes a line under it. (The second list is empty here — not drawn, as since the fifth round.)
var ten = AskingOf(9);
Drawn(ten);
Check("ten lines — a title and nine kinds, the second list not drawn: the area is ten lines tall", Mathf.Abs(Area().outRect.height - TenLines) < 0.01f, true);
Check("…and does not scroll — its view is as tall as its area", Mathf.Abs(Area().viewRect.height - Area().outRect.height) < 0.01f, true);
var eleven = AskingOf(10);
Drawn(eleven);
Check("eleven lines — one kind more: the area stays ten lines tall", Mathf.Abs(Area().outRect.height - TenLines) < 0.01f, true);
Check("…and scrolls — its view is one line taller than the area", Mathf.Abs(Area().viewRect.height - Area().outRect.height - LineHeight) < 0.01f, true);
Check("…the window as tall as with ten lines: a kind more does not make it taller", Mathf.Abs(eleven.InitialSize.y - ten.InitialSize.y) < 0.01f, true);

// With another font standing after the box — the medium one: the lines of the lists are the small font's all the same.
Text.Font = GameFont.Medium;
var fewLines = Drawn(few);
var leftFont = Text.Font;
Text.Font = font;
Check("the lines of the lists are drawn in the small font — the one they are measured in — whatever font the box leaves, here the medium one", fewLines.All(line => line.font == GameFont.Small), true);
Check("…and the font is given back as it stood", leftFont == GameFont.Medium, true);
Count("the lists of a few kinds: one scroll view", Widgets.ScrollViews.Count, 1);
var fewArea = Area();
Check("…that does not scroll — its view is as tall as its area", fewArea.viewRect.height == fewArea.outRect.height, true);
Count("…with every line drawn: the title and three kinds — the empty second list is not drawn", fewLines.Length, 4);
var manyLines = Drawn(many);
Count("the lists of many kinds: one scroll view", Widgets.ScrollViews.Count, 1);
var area = Area();
Check("…that scrolls — its view is taller than its area", area.viewRect.height > area.outRect.height, true);
Check("…and its area is the ten lines", Mathf.Abs(area.outRect.height - TenLines) < 0.01f, true);
Check("…the view as tall as the list: its title and the eighty lines of the kinds — the empty second list takes no line and no air", Mathf.Abs(area.viewRect.height - ((1 + 80) * LineHeight)) < 0.01f, true);
Check("the area stands under the text of the box", area.outRect.y >= TextHeight(many), true);
Check("…and over the row of the box — the gap above the buttons, the row and a gap", area.outRect.yMax <= Inner(many).height - 35f - 6f - 28f, true);
Check("…as wide as the window, from its left edge", area.outRect.x == Inner(many).x && Mathf.Abs(area.outRect.width - Inner(many).width) < 0.01f, true);
Check("…and the lines stop short of its scroll bar", manyLines.All(line => line.rect.xMax <= area.outRect.xMax - UIConstants.ScrollbarWidth + 0.01f), true);
Check("the lines stand one under another", manyLines.Zip(manyLines.Skip(1), (upper, lower) => lower.rect.y > upper.rect.y).All(under => under), true);
Same("the title tells the number of its list — the first, the eighty kinds it names and no kind without settings", manyLines.Length > 0 ? manyLines[0].label : "(no line)", $"{ASMKeys.ConfirmGlobalChangeReached}[80]");
Count("…and every kind of the list is drawn under it, and no empty second list: the title and eighty lines", manyLines.Length, 81);
Same("the first list is drawn first, under its title", manyLines.Length > 1 ? manyLines[1].label : "(no line)", GetLabel(many.GetReachedKinds()[0]));

// A screen with room for six lines, no more: the lists take what there is — six lines, between the ten and the three.
var highHeight = many.InitialSize.y;
UI.screenHeight = (int)(4f * Margin + TextHeight(many) + 2f * ListsGap + 6f * LineHeight + 35f + 6f + 28f);
var low = AskingOf(80);
Drawn(low);
Check("a screen with room for six lines: the window is no taller than the screen less its margins", low.InitialSize.y <= UI.screenHeight - 2f * Margin, true);
Check("…lower than the ten lines of a high one", low.InitialSize.y < highHeight, true);
Check("…and the lists take the six lines the window has left over its text, its row and its buttons", Mathf.Abs(Area().outRect.height - 6f * LineHeight) < 1f, true);
var lowHeight = low.InitialSize.y;   // the size is read from the screen at every ask: taken while the screen is still low
UI.screenHeight = 200;
var noRoom = AskingOf(80);
Drawn(noRoom);
Check("a screen with no room for the lists once the text, the row and the buttons have theirs: the lists keep their three lines", Widgets.ScrollViews.Count == 1 && Mathf.Abs(Widgets.ScrollViews[0].outRect.height - 3f * LineHeight) < 0.01f, true);
Check("…and the window goes over the screen's margins for them — as tall as its text, row, buttons and the three lines, no taller", noRoom.InitialSize.y > UI.screenHeight - 2f * Margin && noRoom.InitialSize.y < lowHeight, true);
UI.screenHeight = 1080;
Find.WindowStack.Windows.Clear();


Console.WriteLine("a kind of the map without settings of its own follows the globals — the change reaches it, the lists name it");
Fresh();

// The kinds without settings of their own are taken from the spawned colony animals of the map — the animals of the
// player's faction on it. The manager's table of the game has its rows in the stand too — one for every tameable kind
// of the game, among them a kind that has no settings and no animal on the map: the table is no source, and that kind
// is in no list, though the change reaches it through the globals.
var sheep = Kind("Sheep", "the sheep kind");
var moth = new ThingDef { defName = "Moth", label = "the moth kind", race = new RaceProperties { hasGenders = false } };
var duck = new ThingDef { defName = "Duck", label = "the duck kind", race = new RaceProperties { hasGenders = true } };
var map = new Map();
map.mapPawns.SpawnedColonyAnimals.AddRange([new Pawn { def = sheep }, new Pawn { def = sheep }, new Pawn { def = moth }, new Pawn { def = cow }]);
map.autoSlaughterManager.configs.AddRange([new AutoSlaughterConfig { animal = cow }, new AutoSlaughterConfig { animal = sheep }, new AutoSlaughterConfig { animal = moth }, new AutoSlaughterConfig { animal = duck }]);
var records = kinds.Count;
GlobalSettingsChangeHelper.Change(globals, kinds, RuleBucket.AdultMale, Last, map);
var unrecorded = Asking();
Same("a kind of the map without settings of its own takes the change in a bucket it has — the first list", GetNames(unrecorded.GetReachedKinds()), $"{GetLabel(cow)}, {GetLabel(sheep)}");
Same("…the kind of the settings with a direction of its own does not — the second list, with the kinds of the settings of the bucket's sex", GetNames(unrecorded.GetNotReachedKinds()), GetLabel(hare));
Check("…a kind without a sex is named by neither list — the kind of the settings and the kind without settings on the map: of the other sex for a bucket of males and females", !unrecorded.GetReachedKinds().Contains(moth) && !unrecorded.GetNotReachedKinds().Contains(moth) && !unrecorded.GetReachedKinds().Contains(lumen) && !unrecorded.GetNotReachedKinds().Contains(lumen), true);
lines = Drawn(unrecorded);
Same("the title of the first list tells the kinds it names and the kind without settings of the manager's table together — two and the duck", lines.Length > 0 ? lines[0].label : "(no line)", $"{ASMKeys.ConfirmGlobalChangeReached}[3]");
Count("…named once, with two animals of it on the map", unrecorded.GetReachedKinds().Count(kind => kind == sheep), 1);
Check("…and the kind of the settings that is on the map too is not named twice", unrecorded.GetReachedKinds().Count(kind => kind == cow) == 1 && unrecorded.GetNotReachedKinds().Count(kind => kind == cow) == 0, true);
Count("the manager's table of the game has a row for a kind without settings and without an animal on the map — in the stand too", map.autoSlaughterManager.configs.Count(config => config.animal == duck), 1);
Check("…but its rows are no source: that kind is in neither list — the asking takes the kinds without settings from the animals of the map", !unrecorded.GetReachedKinds().Contains(duck) && !unrecorded.GetNotReachedKinds().Contains(duck), true);
Check("…though the change reaches it: it follows the globals, having no settings of its own", !kinds.ContainsKey(duck) && KindPrioritySettings.GetBuckets(duck).Contains(RuleBucket.AdultMale), true);
Count("…no settings are made for it by the asking", kinds.Count, records);
unrecorded.Confirm();
Count("…nor by the confirming — the kinds' settings stay as they were", kinds.Count, records);
Find.WindowStack.Windows.Clear();

GlobalSettingsChangeHelper.Change(globals, kinds, RuleBucket.YoungMale, Last);
Same("without a map the lists hold the kinds of the settings alone", GetNames(Asking().GetReachedKinds()), GetLabel(cow));
Find.WindowStack.Windows.Clear();

Console.WriteLine("the kinds of the game without settings of their own, named by no line: the first list tells their number");
const string NumberKey = "ASM.ConfirmGlobalChangeKindsWithoutSettings";
Fresh();

// The table of the manager has a row for every tameable kind of the game — the game fills it itself. On the map:
// the cow of the settings and the sheep and the moth without settings — both are named by their lines. Not on the
// map: the hare of the settings, with a direction of its own — named in the second list —, the duck and the hen
// without settings, with the bucket — they are what the number counts —, and the drone without settings and without
// the bucket — it takes no change and is not counted. The cow, the sheep and the hare are not counted either: the
// cow and the hare have settings, the sheep is named. A row twice is one kind.
var hen = Kind("Hen", "the hen kind");
var drone = new ThingDef { defName = "Drone", label = "the drone kind", race = new RaceProperties { hasGenders = false } };
map.mapPawns.SpawnedColonyAnimals.Clear();
map.mapPawns.SpawnedColonyAnimals.AddRange([new Pawn { def = cow }, new Pawn { def = sheep }, new Pawn { def = moth }]);
map.autoSlaughterManager.configs.Clear();
map.autoSlaughterManager.configs.AddRange([new AutoSlaughterConfig { animal = cow }, new AutoSlaughterConfig { animal = sheep }, new AutoSlaughterConfig { animal = moth }, new AutoSlaughterConfig { animal = hare }, new AutoSlaughterConfig { animal = duck }, new AutoSlaughterConfig { animal = hen }, new AutoSlaughterConfig { animal = drone }, new AutoSlaughterConfig { animal = hen }]);
var settingsRecords = kinds.Count;
GlobalSettingsChangeHelper.Change(globals, kinds, RuleBucket.AdultMale, Last, map);
var numbered = Asking();
var reachedCount = numbered.GetReachedKinds().Count;
lines = Drawn(numbered);
Same("the number line stands under the named kinds of the first list, before the second list's title", lines.Length > reachedCount + 1 ? lines[reachedCount + 1].label : "(no line)", $"{NumberKey}[2]");
Same("…the second list's title comes right after it", lines.Length > reachedCount + 2 ? lines[reachedCount + 2].label : "(no line)", $"{ASMKeys.ConfirmGlobalChangeNotReached}[{numbered.GetNotReachedKinds().Count}]");
Same("…the second list holds the kinds of the bucket's sex alone — the kind with a direction of its own; the kind without a sex of the settings is of the other sex", GetNames(numbered.GetNotReachedKinds()), GetLabel(hare));
Count("the number for a bucket of males and females counts no kind without a sex without settings — the drone is in the table and is not counted: the duck and the hen", numbered.GetKindsWithoutSettingsCount(), 2);
Check("…drawn as a plain label of the small font, not a kind's one-line label with an ellipsis", lines.Length > reachedCount + 1 && !lines[reachedCount + 1].ellipsed && lines[reachedCount + 1].font == GameFont.Small, true);
Check("…one line under the last kind, on the lines of the kinds", lines.Length > reachedCount + 1 && reachedCount > 0 && Mathf.Abs(lines[reachedCount + 1].rect.y - lines[reachedCount].rect.y - LineHeight) < 0.01f && Mathf.Abs(lines[reachedCount + 1].rect.x - lines[reachedCount].rect.x) < 0.01f, true);
Check("…and no kind of the number is named by a line", lines.Length > 0 && lines.All(line => line.label != GetLabel(duck) && line.label != GetLabel(hen)), true);
Same("the title of the first list tells the kinds it names together with the kinds without settings of their own — two and two", lines.Length > 0 ? lines[0].label : "(no line)", $"{ASMKeys.ConfirmGlobalChangeReached}[{reachedCount + 2}]");
Check("the line is measured with the lists: the view is taller by its line", Widgets.ScrollViews.Count == 1 && Mathf.Abs(Widgets.ScrollViews[0].viewRect.height - ((2 + reachedCount + 1 + numbered.GetNotReachedKinds().Count) * LineHeight + ListsGap)) < 0.01f, true);
Check("…and the window by the same line", Mathf.Abs(numbered.InitialSize.y - (2f * Margin + TextHeight(numbered) + 2f * ListsGap + (2 + reachedCount + 1 + numbered.GetNotReachedKinds().Count) * LineHeight + ListsGap + 35f + 6f + 28f)) < 0.01f, true);
Check("…the kinds without settings: the change reaches them — they have the bucket", !kinds.ContainsKey(duck) && !kinds.ContainsKey(hen) && KindPrioritySettings.GetBuckets(duck).Contains(RuleBucket.AdultMale), true);
numbered.Confirm();
Count("…and the confirming makes no settings for them", kinds.Count, settingsRecords);
Find.WindowStack.Windows.Clear();

GlobalSettingsChangeHelper.Change(globals, kinds, RuleBucket.YoungMale, Last);
var noNumber = Asking();
lines = Drawn(noNumber);
Check("without a map there is no such kind: the number line is not drawn", lines.Length > 0 && lines.All(line => !line.label.StartsWith(NumberKey)), true);
Same("…and the title of the first list tells the kinds it names alone", lines.Length > 0 ? lines[0].label : "(no line)", $"{ASMKeys.ConfirmGlobalChangeReached}[{noNumber.GetReachedKinds().Count}]");
Find.WindowStack.Windows.Clear();

// No kind named in the first list, but kinds without settings: the list is drawn — its title with the number of
// them and the number line, two lines. Here the settings hold the kind without a sex alone, and no animal is on
// the map: the cow and the hare of the earlier world are kinds without settings now too — the cow, the hare, the
// sheep, the duck and the hen. The second list is empty — the kind without a sex is of the other sex — and is not
// drawn.
Fresh();
kinds = new Dictionary<ThingDef, KindSettings> { [lumen] = sexlessFollower };
map.mapPawns.SpawnedColonyAnimals.Clear();
GlobalSettingsChangeHelper.Change(globals, kinds, RuleBucket.AdultMale, Last, map);
var onlyNumber = Asking();
lines = Drawn(onlyNumber);
Count("no kind named in the first list, five kinds of the game without settings: the first list is drawn — two lines, its title and the number line", lines.Length, 2);
Same("…its title tells the five kinds it does not name — the number of the first list is the kinds it names and these", lines.Length > 0 ? lines[0].label : "(no line)", $"{ASMKeys.ConfirmGlobalChangeReached}[5]");
Same("…and the number line under it, alone", lines.Length > 1 ? lines[1].label : "(no line)", $"{NumberKey}[5]");
Count("…and the second list is not drawn — empty: the kind of the settings is of the other sex — nothing after the number line", onlyNumber.GetNotReachedKinds().Count, 0);
Check("…the view three lines tall — the two drawn and the floor of three lines of the lists — and the window as tall as its margins, text, gaps, the three lines, the row and the buttons", Mathf.Abs(Area().viewRect.height - 3f * LineHeight) < 0.01f && Mathf.Abs(onlyNumber.InitialSize.y - (2f * Margin + TextHeight(onlyNumber) + 2f * ListsGap + 3f * LineHeight + 35f + 6f + 28f)) < 0.01f, true);
Find.WindowStack.Windows.Clear();

// A bucket of the kinds without a sex: of the kinds without settings only those having it are counted — the moth
// and the drone, both without a sex; the cow, the hare, the sheep, the hen and the duck, with sexes, take no change of it.
GlobalSettingsChangeHelper.Change(globals, kinds, RuleBucket.AdultSexless, Last, map);
var sexless = Asking();
var sexlessReached = sexless.GetReachedKinds().Count;
lines = Drawn(sexless);
Same("a bucket of the kinds without a sex: the number counts the kinds without settings that have this bucket — the moth and the drone", lines.Length > sexlessReached + 1 ? lines[sexlessReached + 1].label : "(no line)", $"{NumberKey}[2]");
Count("the number for a bucket without a sex counts no kind with sexes without settings — the cow, the hare, the sheep, the hen and the duck: the moth and the drone", sexless.GetKindsWithoutSettingsCount(), 2);
Same("…the title of the first list tells the kind it names and the two kinds without settings", lines.Length > 0 ? lines[0].label : "(no line)", $"{ASMKeys.ConfirmGlobalChangeReached}[3]");
Same("…the first list is the kind without a sex alone", GetNames(sexless.GetReachedKinds()), GetLabel(lumen));
Count("…and the second list is not drawn: every kind with sexes is of the other sex — three lines, the title, the kind and the number", lines.Length, 3);
Check("a bucket without a sex names no kind with sexes in either list", !sexless.GetReachedKinds().Contains(hare) && sexless.GetNotReachedKinds().Count == 0, true);
Find.WindowStack.Windows.Clear();

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;
