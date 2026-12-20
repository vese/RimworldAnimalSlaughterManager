// The scroll layout of the trait table (ASM.Dialog_TraitTable.GetScrollLayout) on the real integration assembly
// outside the game. GUI.BeginScrollView draws a scrollbar when the view is larger than the scroll view — inside the
// scroll view, over its own bottom or right strip, 16 px either way — clips the content to what is left and lets it
// scroll only as far as the view does. So where a bar will be, the view has to be longer by the strip: then the last
// row and the last column stop at the bars, not under them. And the view is the area itself unless the last row needs
// scrolling: a bar that would move the air under the last row alone is no use.
// The game's, Unity's and ATS's assemblies are stand-ins.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Reflection;
using System.Runtime.Loader;
using ASM;
using UnityEngine;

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
const float Bar = UIConstants.ScrollbarWidth;
const float Air = 4f;   // Dialog_TraitTable.BottomPad, the air under the last row

void Check(string name, bool ok)
{
    checks++;

    if (!ok)
    {
        failures++;
    }

    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}");
}

void Same(string name, float actual, float expected)
{
    Check($"{name}: {actual}{(actual == expected ? "" : $", expected {expected}")}", actual == expected);
}

var type = typeof(AtsApi).Assembly.GetType("ASM.Dialog_TraitTable", throwOnError: true)
    ?? throw new InvalidOperationException("ASM.Dialog_TraitTable is not found");

var layout = type.GetMethod("GetScrollLayout", BindingFlags.NonPublic | BindingFlags.Static)
    ?? throw new InvalidOperationException("Dialog_TraitTable.GetScrollLayout is not found");

(Rect View, float DrawnWidth) Layout(Rect area, float tableWidth, float contentHeight) =>
    ((Rect, float))layout.Invoke(null, [area, tableWidth, contentHeight])!;

(Rect ScrollView, Rect View, float DrawnWidth) WithArea(Rect area, (Rect View, float DrawnWidth) layoutOf) =>
    (area, layoutOf.View, layoutOf.DrawnWidth);

// The layout before the fix: the scroll view was the whole area, the view never smaller than it and never longer.
(Rect ScrollView, Rect View, float DrawnWidth) Before(Rect area, float tableWidth, float contentHeight) =>
    (area, new Rect(area.x, area.y, Mathf.Max(tableWidth, area.width), Mathf.Max(contentHeight, area.height)), Mathf.Max(tableWidth, area.width));

// The first attempt at the fix: the strip was taken from the scroll view instead of being added to the view, so the
// bar moved up together with the content.
(Rect ScrollView, Rect View, float DrawnWidth) FirstAttempt(Rect area, float tableWidth, float contentHeight)
{
    bool horizontal = tableWidth > area.width;
    bool vertical = contentHeight > area.height - (horizontal ? Bar : 0f);
    horizontal |= vertical && tableWidth > area.width - Bar;
    var scrollView = new Rect(area.x, area.y, area.width, area.height - (horizontal ? Bar : 0f));
    float drawnWidth = Mathf.Max(tableWidth, area.width);

    return (scrollView, new Rect(area.x, area.y, drawnWidth + (horizontal && vertical ? Bar : 0f), Mathf.Max(contentHeight, scrollView.height)), drawnWidth);
}

// The second attempt at the fix: the bars were added to the view, but the view was never lower than the content, so
// the air under the last row got a scrollbar of its own where the row itself kept clear of the bar.
(Rect ScrollView, Rect View, float DrawnWidth) SecondAttempt(Rect area, float tableWidth, float contentHeight)
{
    bool horizontal = tableWidth > area.width;
    bool vertical = contentHeight > area.height - (horizontal ? Bar : 0f);
    horizontal |= vertical && tableWidth > area.width - Bar;
    float drawnWidth = Mathf.Max(tableWidth, area.width);

    return (area, new Rect(area.x, area.y, drawnWidth + (horizontal && vertical ? Bar : 0f), Mathf.Max(contentHeight + (horizontal ? Bar : 0f), area.height)), drawnWidth);
}

// What GUI.BeginScrollView shows: a scrollbar for every axis in which the view is larger than the scroll view.
(bool Horizontal, bool Vertical) Bars(Rect scrollView, Rect view) => (view.width > scrollView.width, view.height > scrollView.height);

// What a player would see wrong: the last row under the horizontal bar or the last column under the vertical one when
// scrolled to the end, a bar without a need, or a header of the wrong width. The air under the last row may stay under
// a bar: it is the row that has to be seen whole.
string? Problem(Rect area, (Rect ScrollView, Rect View, float DrawnWidth) layoutOf, float tableWidth, float contentHeight)
{
    var (scrollView, view, drawnWidth) = layoutOf;
    var (horizontal, vertical) = Bars(scrollView, view);
    float visibleBottom = scrollView.height - (horizontal ? Bar : 0f);

    // The content stops with the view: at the end of the scroll the last row ends this far from the scroll view's top.
    float lastRowBottom = contentHeight - Air - (view.height - scrollView.height);

    if (lastRowBottom > visibleBottom)
    {
        return $"the last row ends at {lastRowBottom}, the visible area at {visibleBottom}";
    }

    float lastColumnRight = tableWidth - (view.width - scrollView.width);

    if (lastColumnRight > scrollView.width - (vertical ? Bar : 0f))
    {
        return $"the last column ends at {lastColumnRight}, the visible area at {scrollView.width - (vertical ? Bar : 0f)}";
    }

    if (scrollView != area)
    {
        return "the scroll view is not the whole area";
    }

    if (horizontal && tableWidth <= area.width - (vertical ? Bar : 0f))
    {
        return "a horizontal scrollbar for a table that keeps clear of it";
    }

    if (vertical && contentHeight - Air <= area.height - (horizontal ? Bar : 0f))
    {
        return "a vertical scrollbar for content that keeps clear of it";
    }

    if (drawnWidth != Mathf.Max(tableWidth, area.width))
    {
        return $"the header and the rows are {drawnWidth} wide";
    }

    return null;
}

bool SpendsBarOnAir(string? problem) => problem?.StartsWith("a vertical scrollbar", StringComparison.Ordinal) == true;

var area = new Rect(10f, 50f, 1000f, 400f);
float fortyRows = 46f + 40f * 28f + Air;
var cases = new (string Name, float TableW, float ContentH)[]
{
    ("fits", 800f, 300f),
    ("the table is wider, the content keeps clear of the bar", 1400f, 300f),
    ("taller, the table keeps clear of the vertical bar", 900f, 900f),
    ("both scrollbars", 1400f, 900f),
    ("taller, the table ends under the vertical bar", 990f, 900f),
    ("wider, the content ends exactly at the bar", 1400f, area.height - Bar),
    ("wider, only the air ends under the bar", 1400f, area.height - Bar + Air),
    ("wider, the last row ends under the bar by a pixel", 1400f, area.height - Bar + Air + 1f),
    ("the table ends exactly at the area's edge", 1000f, 900f),
    ("one pixel to spare under the vertical bar", area.width - Bar, 900f),
    ("two pixels of air end under the area's edge", 800f, area.height + 2f),
    ("forty rows, the table wider than the window", 1500f, fortyRows),
};

Console.WriteLine("fixed cases: what the scroll bars show");
var shown = 0;

foreach (var (name, tableW, contentH) in cases)
{
    var (view, drawn) = Layout(area, tableW, contentH);
    var (horizontal, vertical) = Bars(area, view);
    shown++;
    Console.WriteLine($"     {name}: {(horizontal ? "horizontal" : "no horizontal")}, {(vertical ? "vertical" : "no vertical")}; view {view.width} × {view.height}; drawn {drawn} wide");
}

Check("all the fixed cases ran", shown == cases.Length);
var fits = Layout(area, 800f, 300f);
Check("fits: the view is the whole area", fits.View == area && fits.DrawnWidth == area.width);

var wide = Layout(area, 1400f, 300f);
Same("the table is wider: the view is as wide as the table", wide.View.width, 1400f);
Same("the table is wider: the view is as high as the area", wide.View.height, area.height);
Same("the table is wider: the header and the rows are as wide as the table", wide.DrawnWidth, 1400f);

var tall = Layout(area, 900f, 900f);
Same("taller: the view is as wide as the area", tall.View.width, area.width);
Same("taller: the view is as high as the content", tall.View.height, 900f);

var both = Layout(area, 1400f, 900f);
Same("both: the view is wider than the table by the vertical bar", both.View.width, 1400f + Bar);
Same("both: the view is higher than the content by the horizontal bar", both.View.height, 900f + Bar);
Same("both: the last row keeps its air above the bar at the end of the scroll", 900f - Air - (both.View.height - area.height), area.height - Bar - Air);
Same("both: the last column ends at the end of the scroll", 1400f - (both.View.width - area.width), area.width - Bar);
Same("both: the header and the rows are as wide as the table", both.DrawnWidth, 1400f);

var rows = Layout(area, 1500f, fortyRows);
Same("forty rows: the last row keeps its air above the bar at the end of the scroll", fortyRows - Air - (rows.View.height - area.height), area.height - Bar - Air);

var hidden = Layout(area, 990f, 900f);
Check("taller, the table ends under the vertical bar: both scrollbars", Bars(area, hidden.View) == (true, true));
Same("…the view is wider than the area by the vertical bar", hidden.View.width, area.width + Bar);
Same("…the view is higher than the content by the horizontal bar", hidden.View.height, 900f + Bar);
Same("…the header and the rows are as wide as the area", hidden.DrawnWidth, area.width);

var airOnly = Layout(area, 1400f, area.height - Bar + Air);
Check("wider, only the air ends under the bar: no vertical scrollbar", Bars(area, airOnly.View) == (true, false));
Same("…the view is as high as the area", airOnly.View.height, area.height);

var rowUnder = Layout(area, 1400f, area.height - Bar + Air + 1f);
Check("wider, the last row ends under the bar by a pixel: both scrollbars", Bars(area, rowUnder.View) == (true, true));
Same("…the view is higher than the area by the pixel under the bar and the air", rowUnder.View.height, area.height + Air + 1f);

var airBelow = Layout(area, 800f, area.height + 2f);
Check("two pixels of air end under the area's edge: no scrollbars", Bars(area, airBelow.View) == (false, false));
Same("…the view is the whole area", airBelow.View.height, area.height);

Console.WriteLine("fixed cases: what a player would see");
var brokenBefore = 0;
var brokenAtFirst = 0;
var brokenAtSecond = 0;
var secondLost = 0;
string? beforeBoth = null;
string? firstBoth = null;
string? nowBoth = null;

foreach (var (name, tableW, contentH) in cases)
{
    var before = Problem(area, Before(area, tableW, contentH), tableW, contentH);
    var first = Problem(area, FirstAttempt(area, tableW, contentH), tableW, contentH);
    var second = Problem(area, SecondAttempt(area, tableW, contentH), tableW, contentH);
    var now = Problem(area, WithArea(area, Layout(area, tableW, contentH)), tableW, contentH);

    if (before != null)
    {
        brokenBefore++;
    }

    if (first != null)
    {
        brokenAtFirst++;
    }

    if (second != null)
    {
        brokenAtSecond++;

        if (!SpendsBarOnAir(second))
        {
            secondLost++;
        }
    }

    if (name == "both scrollbars")
    {
        beforeBoth = before;
        firstBoth = first;
        nowBoth = now;
    }

    Check($"{name}: {now ?? "nothing wrong"} (before the fix: {before ?? "nothing"}; the first attempt: {first ?? "nothing"}; the second attempt: {second ?? "nothing"})", now == null);
}

Check($"the layout before the fix lost content in {brokenBefore} of {cases.Length} cases", brokenBefore >= 4);
Check($"the first attempt still lost content in {brokenAtFirst} of {cases.Length} cases", brokenAtFirst >= 4);
Check($"the second attempt lost content in none, a scrollbar on the air alone in {brokenAtSecond} of {cases.Length}", brokenAtSecond >= 2 && secondLost == 0);
Check("both scrollbars: wrong before the fix and in the first attempt, right in the second and now", beforeBoth != null && firstBoth != null && nowBoth == null);

Console.WriteLine("3000 random tables");
var random = new System.Random(20261205);
var wrongBefore = 0;
var wrongAtFirst = 0;
var wrongAtSecond = 0;
var wrongAfter = 0;
var secondOther = 0;
var bothBars = 0;

for (int i = 0; i < 3000; i++)
{
    float tableW = 100f + random.Next(0, 2300);
    float contentH = 100f + random.Next(0, 2300);

    if (Problem(area, Before(area, tableW, contentH), tableW, contentH) != null)
    {
        wrongBefore++;
    }

    if (Problem(area, FirstAttempt(area, tableW, contentH), tableW, contentH) != null)
    {
        wrongAtFirst++;
    }

    var second = Problem(area, SecondAttempt(area, tableW, contentH), tableW, contentH);

    if (second != null)
    {
        wrongAtSecond++;

        if (!SpendsBarOnAir(second))
        {
            secondOther++;
        }
    }

    var now = WithArea(area, Layout(area, tableW, contentH));

    if (Bars(area, now.View) == (true, true))
    {
        bothBars++;
    }

    if (Problem(area, now, tableW, contentH) != null)
    {
        wrongAfter++;
    }
}

Console.WriteLine($"     before the fix {wrongBefore} of 3000 wrong; the first attempt {wrongAtFirst}; the second attempt {wrongAtSecond}; both scrollbars in {bothBars}");
Check("every random table is laid out right", wrongAfter == 0);
Check("the first attempt is wrong at least in every random table with both scrollbars", wrongAtFirst >= bothBars);
Check($"the second attempt is wrong only where it spends a scrollbar on the air alone ({secondOther} others)", secondOther == 0);

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;
