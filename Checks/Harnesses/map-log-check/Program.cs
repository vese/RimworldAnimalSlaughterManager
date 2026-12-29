// The map in the mod's log lines, run on the real mod assembly outside the game: every line the mod writes about a map
// names the map right after its tag, the way the game's own log does — by Map.ToString, "Map-<id>", "Map-<id>-PlayerHome"
// for the home map (the stand-in's Map answers the same) — and the lines of two maps differ by that name.
//   "Карта в строке лога" and the last line of "Расклад выбора" (Specs/slaughter-list.md): the breakdown of the slaughter
//     list as SlaughterListBuilder.Build writes it through SlaughterSelectionLog on two maps (not through
//     ASM_MapComp.Recompute: the component reads the verbose-logging flag off the mod's entry class, whose base the
//     stand-in does not have);
//   "После чтения" (save-compatibility.md) with "Смена области после чтения — в логе" (special-rules.md): a save of main
//     read on two maps, in both orders the game may run the post-load passes in — the root settings' and the kind's,
//     the game's PostLoadIniter keeps its objects in a set and promises no order; the map comes to the settings from
//     their component and is handed down to what writes the lines;
//   the same line at a preset, through the kind's and the list's preset (the whole map's resolves its kinds through
//     DefDatabase, which misses for everything outside the game);
//   settings given no map: the line goes without it;
//   "Не загрузилось" (save-compatibility.md) — a kind whose settings did not read: Scribe leaves null for it in the
//     dictionary until the post-load pass drops it. No pass of the game ends in a fault, the kind is gone once the
//     post-load passes ran and gets fresh settings, with the map, on demand; the kind that read keeps its line.
//   the red and yellow lines ("Карта в строке лога"): the helper's Error, Warning and ErrorOnce with a map and without; a rule
//     of an old save that no reader knows — kept while the list is read, told of by the list's own post-load pass with the
//     map, once, whichever pass comes first; the progress of a forming egg that does not read — once per session, with the
//     animal's map, without a name for an animal off the maps; a signal source that fails on the animal — with the animal's
//     map, without a name off the maps (once per source type is the game's own ErrorOnce, which the stand-in does not repeat).
// Not here: the windows themselves — they change the settings in place, and the map is the component's own.
// The game's assembly is a stand-in (asm-stub).
//   dotnet run -c Release [-p:AsmDir=... -p:GameStub=...]
#pragma warning disable CS0612, CS0618
using System.Reflection;
using System.Reflection.Emit;
using System.Xml;
using ASM;
using RimWorld;
using Verse;

var failures = 0;
var checks = 0;

// What a check compares; null reads "null".
void Check(string name, object? actual, object? expected)
{
    checks++;
    var same = Equals(actual, expected);

    if (!same)
    {
        failures++;
    }

    string Show(object? value) => (value?.ToString() ?? "null").Replace("\n", "\\n");
    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {Show(actual)}{(same ? "" : $", expected [{Show(expected)}]")}");
}

string Join(IEnumerable<string> lines) => string.Join(" | ", lines);

// The first line of a message.
string FirstLine(string message) => message.Split('\n')[0];

// Two maps as the game would name them: by the id, the home one with the game's own suffix.
var first = new Map { uniqueID = 7 };
var second = new Map { uniqueID = 8, IsPlayerHome = true };

Check("the stand-in names a map as the game does", $"{first} | {second}", "Map-7 | Map-8-PlayerHome");
Check("the line helper | no map: the tag and the text", LogHelper.GetLine(null, "text"), "[ASM] text");
Check("the line helper | a map: its name right after the tag", LogHelper.GetLine(first, "text"), "[ASM] Map-7: text");
Check("the line helper | the home map", LogHelper.GetLine(second, "text"), "[ASM] Map-8-PlayerHome: text");

var cow = GenDefDatabase.Register(new ThingDef { defName = "Cow", label = "cow", race = new RaceProperties { hasGenders = true } });
var lumen = GenDefDatabase.Register(new ThingDef { defName = "Lumen", label = "lumen", race = new RaceProperties { hasGenders = false } });
PawnRelationDefOf.Bond = new PawnRelationDef { defName = "Bond", label = "bond" };

int nextId = 1;

// A colony animal of the kind: its sex, whether its stage can breed, and its age in years.
Pawn Animal(ThingDef kind, string name, Gender gender, bool reproductive, float years)
{
    var pawn = new Pawn { def = kind, LabelShort = name, gender = gender, thingIDNumber = nextId++ };
    pawn.ageTracker.AgeBiologicalTicks = (long)(years * GenDate.TicksPerYear);
    pawn.ageTracker.CurLifeStage.reproductive = reproductive;
    return pawn;
}

// What the game logged since the mark.
List<string> NewLines(int logged) => [.. Log.Messages.Skip(logged)];
int logged;

Console.WriteLine("the breakdown of the slaughter list (SlaughterListBuilder.Build through SlaughterSelectionLog)");

// Three cows over a limit of one female: two are culled, and with verbose logging on the breakdown is written as one
// message. The mod's entry class holds the setting and its base is not in the stand-in, so the flag is the log's own.
List<string> Breakdown(Map? map, bool logging = true)
{
    var pawns = new List<Pawn> { Animal(cow, "A", Gender.Female, true, 3f), Animal(cow, "B", Gender.Female, true, 2f), Animal(cow, "C", Gender.Female, true, 1f) };
    var manager = new AutoSlaughterManager { configs = [new AutoSlaughterConfig { animal = cow, maxFemales = 1 }] };
    int from = Log.Messages.Count;
    SlaughterListBuilder.Build(pawns, new SlaughterSettings(), manager, new SlaughterSelectionLog(logging, map));
    return NewLines(from);
}

// The text after the map's name. A line of another form reads "not named".
string AfterName(string line, Map map) => line.StartsWith(LogHelper.GetLine(map, "")) ? line[LogHelper.GetLine(map, "").Length..] : "(not named)";

const string BreakdownLine = "Slaughter list: 2 of 3 animals; protected: 0 by rules, 0 individually";

var breakdownFirst = Breakdown(first);
var breakdownSecond = Breakdown(second);
Check("on a map: one message", breakdownFirst.Count, 1);
Check("its first line names the map right after the tag", FirstLine(breakdownFirst[0]), LogHelper.GetLine(first, BreakdownLine));
Check("the same herd on the home map", FirstLine(breakdownSecond[0]), LogHelper.GetLine(second, BreakdownLine));
Check("the two breakdowns differ", breakdownFirst[0] == breakdownSecond[0], false);
Check("and by the map's name alone", AfterName(FirstLine(breakdownFirst[0]), first), AfterName(FirstLine(breakdownSecond[0]), second));
Check("no map: the line without a name", FirstLine(Breakdown(null)[0]), "[ASM] " + BreakdownLine);
Check("verbose logging off: nothing is written", Breakdown(first, logging: false).Count, 0);

Console.WriteLine("a save of main read on two maps");

// A save of main: the kind without a sex kept its lists and directions in the females' ones, and had no nodes of its own.
var saved = new SlaughterSettings();
KindPrioritySettings Lists(SlaughterSettings of) => of.GetKindSettings(lumen).prioritySettings;
Lists(saved).Add(RuleBucket.AdultFemale, new BondPriorityRule());
Lists(saved).Add(RuleBucket.AdultFemale, new BondPriorityRule { has = false });
Lists(saved).Add(RuleBucket.YoungFemale, new BondPriorityRule());
Lists(saved).Add(RuleBucket.AdultMale, new BondPriorityRule());
saved.GetKindSettings(lumen).preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
saved.globalSettings.preferenceSettings.Set(RuleBucket.AdultFemale, SlaughterPreference.YoungestFirst);
// Two condition rules the kind cannot fit: a kind without a sex has the one sex, Any.
saved.GetKindSettings(lumen).specialRules.protectRules.rules.Add(new ConditionProtectRule { condition = new BondCondition { has = true }, genderScope = GenderScope.Male });
saved.GetKindSettings(lumen).specialRules.forceCullRules.rules.Add(new ConditionCullRule { condition = new BondCondition(), ageScope = AgeScope.Adult, genderScope = GenderScope.Male });
// One of a kind with sexes that its condition does not take whatever the kind: a pregnancy is of adult females alone.
// The list's own pass fits it — without the kind — when the game runs that pass first.
saved.GetKindSettings(cow).specialRules.protectRules.rules.Add(new ConditionProtectRule { condition = new PregnancyCondition { has = true }, ageScope = AgeScope.Young, genderScope = GenderScope.Male });
var ofMain = (XmlElement)ScribeTree.Save(saved.ExposeData).CloneNode(true);

foreach (XmlNode node in ofMain.SelectNodes("//priorityAdultSexless | //priorityYoungSexless | //sexlessPref | //sexlessYoungPref | //globalSexlessPref | //globalSexlessYoungPref")!.Cast<XmlNode>().ToList())
{
    node.ParentNode!.RemoveChild(node);
}

const string BeforeKinds = "— the save was written before the kinds without sexes had directions of their own.";
const string BeforeLists = "— the save was written before a kind without sexes had lists of its own.";
const string BeforeDirectionOfKind = "— the save was written before a kind without sexes had directions of its own.";
const string FitsTheCondition = "— the ones its condition takes for the kind's animals.";

// The root settings' pass, in its order: the map's directions, then every kind's.
var rootLines = new[]
{
    $"The map's age direction of the ASM.Adults without a sex taken from the females' {BeforeKinds}",
    $"Lumen: 2 priority rules of the ASM.AdultFemales list are now the kind's own {BeforeLists}",
    $"Lumen: 1 priority rule of the ASM.YoungFemales list is now the kind's own {BeforeLists}",
    "Lumen: 1 priority rule of the ASM.AdultMales list dropped after loading — the kind has no sexes.",
    $"Lumen: the age direction of the ASM.Adults taken from the females' {BeforeDirectionOfKind}",
    "Lumen, Protect rule \"ASM.CondBondHas\": age group Both -> Both, sex Male -> Any " + FitsTheCondition,
    "Lumen, ForceCull rule \"ASM.CondBondHas\": age group Adult -> Adult, sex Male -> Any " + FitsTheCondition,
    "Cow, Protect rule \"ASM.CondPregnantHas\": age group Young -> Adult, sex Male -> Female " + FitsTheCondition,
};

// The cow's rule fitted by the list's own pass, which knows no kind.
const string KindsOwnLine = "The kind, Protect rule \"ASM.CondPregnantHas\": age group Young -> Adult, sex Male -> Female " + FitsTheCondition;

// The map's component reads the save, then the post-load passes run as the game runs them: every object Scribe read
// gets its own ExposeData in the PostLoadInit mode — the component (the root settings' pass) and each kind's settings
// among them, in an order the game does not keep.
List<string> ReadOn(Map map, XmlElement save, bool kindsFirst, out ASM_MapComp comp)
{
    comp = new ASM_MapComp(map);
    ScribeTree.Load(save, comp.ExposeData);
    var kinds = comp.settings.kindSettings.Values.ToList();
    int from = Log.Messages.Count;

    if (kindsFirst)
    {
        KindsPass();
    }

    ScribeTree.PostLoadInit(comp.ExposeData);

    if (!kindsFirst)
    {
        KindsPass();
    }

    return NewLines(from);

    void KindsPass()
    {
        foreach (var kind in kinds)
        {
            ScribeTree.PostLoadInit(kind.ExposeData);
        }
    }
}

foreach (var map in new[] { first, second })
{
    string the = map == first ? "the map" : "the home map";
    var byRoot = ReadOn(map, ofMain, false, out _);
    Check($"{the}, the root's pass first: the lines", Join(byRoot), Join(rootLines.Select(line => LogHelper.GetLine(map, line))));
    var byKinds = ReadOn(map, ofMain, true, out _);
    Check($"{the}, the kind's pass first: the list's own line comes first and names the map", byKinds[0], LogHelper.GetLine(map, KindsOwnLine));
    Check($"{the}, the kind's pass first: then the root's lines, the cow's rule already fitted and not named again", Join(byKinds.Skip(1)), Join(rootLines.Take(rootLines.Length - 1).Select(line => LogHelper.GetLine(map, line))));
}

var rootFirst = ReadOn(first, ofMain, false, out var readRootFirst);
var kindsFirst = ReadOn(first, ofMain, true, out var readKindsFirst);
var homeLines = ReadOn(second, ofMain, false, out _);
Check("the lines of two maps differ", Join(rootFirst) == Join(homeLines), false);
Check("by the map's name alone", Join(rootFirst.Select(line => AfterName(line, first))), Join(homeLines.Select(line => AfterName(line, second))));
Check("each of the two maps is named in every one of its lines", rootFirst.Count(line => AfterName(line, first) == "(not named)") + homeLines.Count(line => AfterName(line, second) == "(not named)"), 0);
Check("eight lines each", $"{rootFirst.Count}/{homeLines.Count}/{kindsFirst.Count}", "8/8/8");

// What the fit did is the same in both orders: the rules are of the kind's one sex, the cow's is of adult females.
string Scopes(ASM_MapComp comp) => string.Join(" ", comp.settings.GetKindSettings(lumen).specialRules.protectRules.rules.OfType<ConditionSpecialRule>().Select(r => $"{r.ageScope}/{r.genderScope}")
    .Concat(comp.settings.GetKindSettings(lumen).specialRules.forceCullRules.rules.OfType<ConditionSpecialRule>().Select(r => $"{r.ageScope}/{r.genderScope}"))
    .Concat(comp.settings.GetKindSettings(cow).specialRules.protectRules.rules.OfType<ConditionSpecialRule>().Select(r => $"{r.ageScope}/{r.genderScope}")));
Check("the fitted scopes | the root's pass first", Scopes(readRootFirst), "Both/Any Adult/Any Adult/Female");
Check("the fitted scopes | the kind's pass first", Scopes(readKindsFirst), "Both/Any Adult/Any Adult/Female");

logged = Log.Messages.Count;
ScribeTree.PostLoadInit(readRootFirst.ExposeData);
ScribeTree.PostLoadInit(readRootFirst.settings.GetKindSettings(lumen).ExposeData);
Check("a second pass writes nothing", NewLines(logged).Count, 0);

// A save without the list's node: the list comes empty whichever pass runs first.
var noList = (XmlElement)ofMain.CloneNode(true);

foreach (XmlNode node in noList.SelectNodes("//forceCullTraits")!.Cast<XmlNode>().ToList())
{
    node.ParentNode!.RemoveChild(node);
}

Log.Errors.Clear();
var withoutList = ReadOn(first, noList, true, out var readWithoutList);
Check("a save without the list's node, the kind's pass first: no fault", Log.Errors.Count, 0);
Check("the list is empty", readWithoutList.settings.GetKindSettings(lumen).specialRules.forceCullRules.rules.Count, 0);
Check("of the eight lines, the rule's is not written", withoutList.Count, 7);

Console.WriteLine("settings given no map: the lines go without a name");

var outside = new SlaughterSettings();
ScribeTree.Load(ofMain, outside.ExposeData);
logged = Log.Messages.Count;
ScribeTree.PostLoadInit(outside.ExposeData);
ScribeTree.PostLoadInit(outside.GetKindSettings(lumen).ExposeData);
Check("the same lines without the map's name", Join(NewLines(logged)), Join(rootLines.Select(line => "[ASM] " + line)));

// The third door, the whole map's preset, finds its kinds through DefDatabase, which misses for everything outside the game.
Console.WriteLine("the same line at a preset, through two of the three doors the windows use");

// A preset made for another kind: a rule of the males, applied to the kind without a sex.
ConditionCullRulePreset MaleRule() => new() { Condition = new BondConditionPreset { Has = true }, AgeScope = AgeScope.Adult, GenderScope = GenderScope.Male };
const string ScopeLine = "Lumen, ForceCull rule \"ASM.CondBondHas\": age group Adult -> Adult, sex Male -> Any " + FitsTheCondition;
var onMap = new SlaughterSettings { map = first };

logged = Log.Messages.Count;
onMap.GetKindSettings(lumen).FromPreset(new KindPreset { ForceCullRules = [MaleRule()] }, lumen);
Check("the kind's preset, on a map's settings", Join(NewLines(logged)), LogHelper.GetLine(first, ScopeLine));

logged = Log.Messages.Count;
onMap.GetKindSettings(lumen).specialRules.forceCullRules.FromPreset(new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = [MaleRule()] }, lumen);
Check("the list's preset, on a map's settings", Join(NewLines(logged)), LogHelper.GetLine(first, ScopeLine));

// The settings learn their map after they were made — as they do when the map is loaded.
var lateMap = new SlaughterSettings();
var madeBefore = lateMap.GetKindSettings(lumen);
lateMap.map = second;
lateMap.HandDownMap();
logged = Log.Messages.Count;
madeBefore.FromPreset(new KindPreset { ForceCullRules = [MaleRule()] }, lumen);
Check("the map handed down later: the kind's settings made before name it", Join(NewLines(logged)), LogHelper.GetLine(second, ScopeLine));

logged = Log.Messages.Count;
new SlaughterSettings().GetKindSettings(lumen).FromPreset(new KindPreset { ForceCullRules = [MaleRule()] }, lumen);
Check("no map: the line without a name", Join(NewLines(logged)), "[ASM] " + ScopeLine);

Console.WriteLine("a new map, and a map given after its save was read");

// A map generated in the game: no save to read, the component tells the settings their map once the map is loaded, and
// the kind's settings made after that get it too.
var fresh = new ASM_MapComp(second);
fresh.FinalizeInit();
logged = Log.Messages.Count;
fresh.settings.GetKindSettings(lumen).FromPreset(new KindPreset { ForceCullRules = [MaleRule()] }, lumen);
Check("a new map: a preset names it", Join(NewLines(logged)), LogHelper.GetLine(second, ScopeLine));

// The settings were read by someone who knows no map, and got it before the post-load pass.
var givenLater = new SlaughterSettings();
ScribeTree.Load(ofMain, givenLater.ExposeData);
givenLater.map = first;
logged = Log.Messages.Count;
ScribeTree.PostLoadInit(givenLater.ExposeData);
Check("the map given after the reading, before the post-load pass: the lines name it", Join(NewLines(logged)), Join(rootLines.Select(line => LogHelper.GetLine(first, line))));

Console.WriteLine("a save in which a kind's settings did not read: null for the kind until the post-load pass drops it");

// What a pass ended in: null when it ran through, the fault when it did not. The game catches the fault of one object's
// pass, logs it and goes on (ScribeExtractor around a component's reading, CrossRefHandler and PostLoadIniter around
// the later passes): the harness goes on the same way, and the fault is the fact of a check.
string? Fault(Action pass)
{
    try
    {
        pass();
        return null;
    }
    catch (Exception ex)
    {
        return $"{ex.GetType().Name}: {FirstLine(ex.Message)}";
    }
}

const string Clean = "clean";
string Run(string pass, Action action) => $"{pass}: {Fault(action) ?? Clean}";

// The pass between the reading one and the post-load ones (CrossRefHandler.ResolveAllCrossReferences): every object Scribe
// read gets its ExposeData again; no node is read in it.
void CrossReferences(Action expose)
{
    Scribe.mode = LoadSaveMode.ResolvingCrossRefs;

    try
    {
        expose();
    }
    finally
    {
        Scribe.mode = LoadSaveMode.Inactive;
    }
}

// The kind without a sex is the one that did not read: its value node carries what the saver writes for null (IsNull),
// and the game's extractor answers null to it — as it does when a value fails to read (a class nothing answers, a fault
// in its ExposeData). The dictionary holds that null from the reading pass on. The cow's rule keeps its line.
var withNull = (XmlElement)ofMain.CloneNode(true);
var unread = (XmlElement)withNull.SelectSingleNode("//kindSettings/li[key='Lumen']/value")!;
unread.RemoveAll();
unread.SetAttribute("IsNull", "True");

// The component reads the save and the passes run as the game runs them. A post-load pass of the kind's settings is given
// only to the settings that read: a value that did not read is never registered for one. Each pass is caught by itself.
(string passes, List<string> lines, ASM_MapComp comp) ReadUnread(Map map, bool kindsFirst)
{
    var c = new ASM_MapComp(map);
    var passes = new List<string> { Run("the reading", () => ScribeTree.Load(withNull, c.ExposeData)) };
    var kinds = c.settings.kindSettings.Values.Where(kind => kind is not null).ToList();
    int from = Log.Messages.Count;
    passes.Add(Run("cross-references", () => CrossReferences(c.ExposeData)));

    if (kindsFirst)
    {
        KindsPass();
    }

    passes.Add(Run("the root's", () => ScribeTree.PostLoadInit(c.ExposeData)));

    if (!kindsFirst)
    {
        KindsPass();
    }

    return (Join(passes), NewLines(from), c);

    void KindsPass() => passes.AddRange(kinds.Select(kind => Run("the kind's", () => ScribeTree.PostLoadInit(kind.ExposeData))));
}

// What the lines are without the kind that did not read: the map's direction, taken from the females', and the cow's
// rule — by the root's pass, or by the list's own pass when that comes first.
var mapDirection = rootLines[0];
var cowLine = rootLines[^1];
const string RootFirst = "the reading: clean | cross-references: clean | the root's: clean | the kind's: clean";
const string KindsFirst = "the reading: clean | cross-references: clean | the kind's: clean | the root's: clean";

foreach (var map in new[] { first, second })
{
    string the = map == first ? "the map" : "the home map";

    foreach (var kindsAhead in new[] { false, true })
    {
        string order = kindsAhead ? "the kind's pass first" : "the root's pass first";
        var (passes, lines, comp) = ReadUnread(map, kindsAhead);
        Check($"a kind that did not read, {the}, {order}: no pass ends in a fault", passes, kindsAhead ? KindsFirst : RootFirst);
        Check($"{the}, {order}: the kind is gone from the dictionary, the cow's settings stay", $"{comp.settings.kindSettings.ContainsKey(lumen)} {comp.settings.kindSettings.ContainsKey(cow)}", "False True");
        Check($"{the}, {order}: the map's direction and the cow's rule are written, each naming the map", Join(lines), Join((kindsAhead ? new[] { KindsOwnLine, mapDirection } : new[] { mapDirection, cowLine }).Select(line => LogHelper.GetLine(map, line))));

        // The kind asked for: fresh settings — with none of the rules the save had for it — that are the dictionary's own and
        // name the map in their lines.
        KindSettings? renewed = null;
        string asked = Run("asked for", () => renewed = comp.settings.GetKindSettings(lumen));
        string had = $"{renewed?.prioritySettings.HasRules} {renewed?.specialRules.Customized}";
        logged = Log.Messages.Count;
        string preset = Run("a preset", () => renewed!.FromPreset(new KindPreset { ForceCullRules = [MaleRule()] }, lumen));
        Check($"{the}, {order}: the kind asked for gets fresh settings whose line names the map", $"{asked} | {had} | the dictionary's own: {renewed != null && comp.settings.kindSettings.TryGetValue(lumen, out var own) && ReferenceEquals(own, renewed)} | {preset} | {Join(NewLines(logged))}", $"asked for: {Clean} | False False | the dictionary's own: True | a preset: {Clean} | {LogHelper.GetLine(map, ScopeLine)}");
    }
}

// Asked for while Scribe's null is still in the dictionary, before the post-load pass: fresh settings at once, with the
// map, and what comes after them — the map's loading, the post-load passes — runs through.
var early = new ASM_MapComp(first);
var earlyKinds = new List<KindSettings>();
string earlyRead = Run("the reading", () =>
{
    ScribeTree.Load(withNull, early.ExposeData);
    earlyKinds.AddRange(early.settings.kindSettings.Values.Where(kind => kind is not null));
});
KindSettings? earlyFresh = null;
string earlyAsked = Run("asked for", () => earlyFresh = early.settings.GetKindSettings(lumen));
string earlyHad = $"{earlyFresh?.prioritySettings.HasRules} {earlyFresh?.specialRules.Customized}";
logged = Log.Messages.Count;
string earlyPreset = Run("a preset", () => earlyFresh!.FromPreset(new KindPreset { ForceCullRules = [MaleRule()] }, lumen));
Check("asked for before the post-load pass: no fault, fresh settings with none of the unread rules, their line names the map", $"{earlyRead} | {earlyAsked} | {earlyHad} | {earlyPreset} | {Join(NewLines(logged))}", $"the reading: {Clean} | asked for: {Clean} | False False | a preset: {Clean} | {LogHelper.GetLine(first, ScopeLine)}");
string earlyAfter = Run("the map's loading", early.FinalizeInit) + " | " + Run("the root's", () => ScribeTree.PostLoadInit(early.ExposeData)) + " | " + Join(earlyKinds.Select(kind => Run("the kind's", () => ScribeTree.PostLoadInit(kind.ExposeData))));
Check("asked for before the post-load pass: the map's loading and the post-load passes after it run through", earlyAfter, $"the map's loading: {Clean} | the root's: {Clean} | the kind's: {Clean}");

Check("a kind that did not read: nothing in red", Log.Errors.Count, 0);

Check("what the game logs in red", Log.Errors.Count, 0);

Console.WriteLine("the red and yellow lines of the line helper");

Log.Errors.Clear();
LogHelper.Error(first, "text");
Check("the line helper | Error, a map: its name right after the tag", Log.Errors.ElementAtOrDefault(0), LogHelper.GetLine(first, "text"));
LogHelper.Error(null, "text");
Check("the line helper | Error, no map: the tag and the text", Log.Errors.ElementAtOrDefault(1), "[ASM] text");
LogHelper.Warning(second, "text");
Check("the line helper | Warning, the home map", Log.Errors.ElementAtOrDefault(2), LogHelper.GetLine(second, "text"));
LogHelper.Warning(null, "text");
Check("the line helper | Warning, no map", Log.Errors.ElementAtOrDefault(3), "[ASM] text");
LogHelper.ErrorOnce(first, "text", 1);
Check("the line helper | ErrorOnce, a map: the same line", Log.Errors.ElementAtOrDefault(4), LogHelper.GetLine(first, "text"));
LogHelper.ErrorOnce(null, "text", 2);
Check("the line helper | ErrorOnce, no map", Log.Errors.ElementAtOrDefault(5), "[ASM] text");
Check("the line helper | six lines, no more", Log.Errors.Count, 6);

Console.WriteLine("a rule of an old save that no reader knows: kept while the list is read, told of once its map is given");

// A save of main as far as the list's reading goes: the rule's element carries no class name, and no integration's reader is
// registered here — no reader knows it. While the list is read, its map is not given yet; the line waits for the list's own
// post-load pass, which writes one line about the element and forgets it.
var old = new SlaughterSettings();
old.GetKindSettings(lumen).specialRules.protectRules.rules.Add(new ConditionProtectRule { condition = new BondCondition { has = true }, genderScope = GenderScope.Male });
var oldSave = (XmlElement)ScribeTree.Save(old.ExposeData).CloneNode(true);
var oldRule = (XmlElement)oldSave.SelectSingleNode("//li[@Class='ASM.ConditionProtectRule']")!;
oldRule.RemoveAttribute("Class");
string GetOldRuleLine() => "A rule of an old save in the " + SpecialListKind.Protect + " list is not recognized: " + oldRule.OuterXml;

foreach (var map in new[] { first, second })
{
    string the = map == first ? "the map" : "the home map";

    foreach (var kindsAhead in new[] { false, true })
    {
        string order = kindsAhead ? "the kind's pass first" : "the root's pass first";
        Log.Errors.Clear();
        ReadOn(map, oldSave, kindsAhead, out var oldComp);
        Check($"{the}, {order}: one red line, it names the map", Join(Log.Errors), LogHelper.GetLine(map, GetOldRuleLine()));
        Check($"{the}, {order}: the rule is not in the list", oldComp.settings.GetKindSettings(lumen).specialRules.protectRules.rules.Count, 0);
        Log.Errors.Clear();
        ScribeTree.PostLoadInit(oldComp.ExposeData);
        ScribeTree.PostLoadInit(oldComp.settings.GetKindSettings(lumen).ExposeData);
        Check($"{the}, {order}: a second pass writes nothing", Log.Errors.Count, 0);
    }
}

Log.Errors.Clear();
ReadOn(first, oldSave, false, out _);
string oldOnFirst = Log.Errors.ElementAtOrDefault(0) ?? "";
Log.Errors.Clear();
ReadOn(second, oldSave, false, out _);
string oldOnSecond = Log.Errors.ElementAtOrDefault(0) ?? "";
Check("the lines of two maps differ by the map's name alone", $"{AfterName(oldOnFirst, first) == AfterName(oldOnSecond, second)} | {oldOnFirst == oldOnSecond}", "True | False");

Log.Errors.Clear();
var oldOutside = new SlaughterSettings();
ScribeTree.Load(oldSave, oldOutside.ExposeData);
ScribeTree.PostLoadInit(oldOutside.ExposeData);
ScribeTree.PostLoadInit(oldOutside.GetKindSettings(lumen).ExposeData);
Check("a rule of an old save that no reader knows, no map: the line without a name", Join(Log.Errors), "[ASM] " + GetOldRuleLine());

Console.WriteLine("the progress of a forming egg that does not read: one red line with the animal's map");

const string EggLine = "The progress of a forming egg reads as 0 — CompEggLayer.eggProgress is not found; pregnant egg-layers keep no \"closest to birth first\" order.";
var eggUtility = typeof(PregnancyAndEggUtility);

// The game's build has no field of the egg layer's progress: the utility's lookup, made once, found nothing. The field is
// static readonly — reflection's own SetValue refuses it once the type is initialized (FieldAccessException), a method
// written in IL does not.
var progressField = eggUtility.GetField("EggProgressField", BindingFlags.NonPublic | BindingFlags.Static)!;
var emptyLookup = new DynamicMethod("EmptyLookup", typeof(void), Type.EmptyTypes, eggUtility, true);
var il = emptyLookup.GetILGenerator();
il.Emit(OpCodes.Ldnull);
il.Emit(OpCodes.Stsfld, progressField);
il.Emit(OpCodes.Ret);
((Action)emptyLookup.CreateDelegate(typeof(Action)))();
void ForgetReport() => eggUtility.GetField("eggProgressReported", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, false);

// An egg-layer of the map carrying a fertilized egg: its progress cannot be read.
Pawn Layer(Map? map, string name)
{
    var pawn = Animal(cow, name, Gender.Female, true, 3f);
    pawn.Map = map;
    var layer = new CompEggLayer { parent = pawn };
    layer.Fertilize();
    pawn.comps.Add(layer);
    return pawn;
}

ForgetReport();
Log.Errors.Clear();
Check("the progress of a forming egg that does not read: 0, and one red line with the animal's map", $"{PregnancyAndEggUtility.GetPregnancyProgress(Layer(first, "A"))} | {Join(Log.Errors)}", $"0 | {LogHelper.GetLine(first, EggLine)}");
PregnancyAndEggUtility.GetPregnancyProgress(Layer(second, "B"));
Check("once per session: the second animal, of another map, writes nothing", Log.Errors.Count, 1);
ForgetReport();
PregnancyAndEggUtility.GetPregnancyProgress(Layer(null, "C"));
Check("an animal off the maps: the line without a name", Log.Errors.ElementAtOrDefault(1), "[ASM] " + EggLine);
Check("three animals, two lines, no more", Log.Errors.Count, 2);

Console.WriteLine("a signal source that fails on the animal: one red line, it names the animal's map");

// A source whose GetSignals throws: the builder answers 0 under the type's name, at the dimension Other — still one measurement of the signal — and
// tells of the failure with the animal's map, once per source type (the game's ErrorOnce; the stand-in writes every time, so
// the once is the game's own, outside the harness). An animal off the maps — the line without a name.
Log.Errors.Clear();
var getSourcePart = typeof(SlaughterListBuilder).GetMethod("GetSourcePart", BindingFlags.NonPublic | BindingFlags.Static)!;
Pawn SourceAnimal(Map? map, string name)
{
    var pawn = Animal(cow, name, Gender.Female, true, 3f);
    pawn.Map = map;
    return pawn;
}
string GetSourceLine(Type type, Pawn pawn, Exception fault) => $"The slaughter signal source {type.Name} failed on {pawn}: {fault}";

var failingPawn = SourceAnimal(first, "A");
var failing = ((float, string, SlaughterSignalDimension))getSourcePart.Invoke(null, [new FirstFailingSource(), failingPawn])!;
Check("a source that fails: 0 under the type's name, one red line with the animal's map", $"{failing.Item1} | {failing.Item2} | {Log.Errors.ElementAtOrDefault(0)}", $"0 | FirstFailingSource | {LogHelper.GetLine(first, GetSourceLine(typeof(FirstFailingSource), failingPawn, FailingSource.Fault))}");
var homeSourcePawn = SourceAnimal(second, "B");
getSourcePart.Invoke(null, [new AnotherFailingSource(), homeSourcePawn]);
Check("another source type: its own red line with the home map", Log.Errors.ElementAtOrDefault(1), LogHelper.GetLine(second, GetSourceLine(typeof(AnotherFailingSource), homeSourcePawn, FailingSource.Fault)));
var offMapsSourcePawn = SourceAnimal(null, "C");
getSourcePart.Invoke(null, [new FailingSourceOffMaps(), offMapsSourcePawn]);
Check("an animal off the maps: the line without a name", Log.Errors.ElementAtOrDefault(2), "[ASM] " + GetSourceLine(typeof(FailingSourceOffMaps), offMapsSourcePawn, FailingSource.Fault));
Check("three source failures, three lines, no more", Log.Errors.Count, 3);

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

// A signal source that fails on the animal: its GetSignals throws the same fault every time. The types differ — the key of
// the game's ErrorOnce is the source's type, so each type tells of itself once.
abstract class FailingSource : IPawnSlaughterSignals
{
    public static readonly Exception Fault = new InvalidOperationException("the source has no data");
    public string Name => "FailingSource";
    public SlaughterSignalDimension Dimension => SlaughterSignalDimension.Other;
    public float GetSignals(Pawn pawn) => throw Fault;
}

sealed class FirstFailingSource : FailingSource { }

sealed class AnotherFailingSource : FailingSource { }

sealed class FailingSourceOffMaps : FailingSource { }
