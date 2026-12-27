// The scroll layout of a table in a scroll view (ASM.ScrollViewLayout.GetLayout — the helper of the slaughter
// table and of the trait table) on the real core assembly outside the game. GUI.BeginScrollView draws a scrollbar
// when the view is larger than the scroll view — inside the scroll view, over its own bottom or right strip,
// 16 px either way — clips the content to what is left and lets it scroll only as far as the view does. So where
// a bar will be, the view has to be longer by the strip, and the view is the area itself unless the last row needs
// scrolling. The tables are run twice: with the air of the slaughter table under its last row (2 px) and of the
// trait table (4 px). The game's, Unity's and ATS's assemblies are stand-ins.
// Then the limit column of the slaughter manager's table, of the same spec: the field takes digits only —
// ASM.DigitsOnlyTextHelper.GetDigitsOnly keeps the ten ASCII digits of a text and drops the rest, from the keyboard or
// pasted — and shows the typed number as the game's numeric field does: GetWithoutLeadingZeros of the same helper
// drops the zeros in front of the other digits. SlaughterTableRow.MaxCol, which draws the field and cannot be called
// here, passes what its field returned through the first step and the digits through the second, and stores into its
// buffer and parses only what the second returned — read from the built method's code, not from the source.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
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
float Air = 2f;   // the air under the last row: 2 px — the slaughter table, 4 px — the trait table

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

(Rect View, float DrawnWidth) Layout(Rect area, float tableWidth, float contentHeight) =>
    ScrollViewLayout.GetLayout(area, tableWidth, contentHeight, Air);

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

foreach (float air in new[] { 2f, 4f })
{
    Air = air;
    Console.WriteLine($"=== the air under the last row: {air} px");
    Run();
}

void Run()
{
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

}

Console.WriteLine("Лимит — ванильный: the limit field takes digits only — DigitsOnlyTextHelper.GetDigitsOnly");
var texts = new (string Name, string? Text, string Expected)[]
{
    ("digits only pass as they are", "0123456789", "0123456789"),
    ("digits only, with zeros in front, are returned as they are", "007", "007"),
    ("nothing", "", ""),
    ("null", null, ""),
    ("letters", "abcXYZ", ""),
    ("signs", "-+.,;:", ""),
    ("spaces, tabs and line breaks", " \t1 2\n", "12"),
    ("a pasted text with letters, signs and spaces keeps its digits", "12 abc, 3;5", "1235"),
    ("a minus before the number is dropped", "-7", "7"),
    ("the digits of other scripts are dropped: int.TryParse does not take them", "\u0661\u0662\u0663\u0967\u0968\uFF11\uFF12", ""),
};

foreach (var (name, text, expected) in texts)
{
    string got = DigitsOnlyTextHelper.GetDigitsOnly(text);
    Check($"Лимит — ванильный: {name}: «{got}»{(got == expected ? "" : $", expected «{expected}»")}", got == expected);
}

const string alphabet = "0123456789abcXYZ -+.,\t\u0661\u0967\uFF11\u0301\u200B";
var dice = new System.Random(20261221);
int mixed = 0;
int wrong = 0;

for (int i = 0; i < 2000; i++)
{
    var chars = new char[dice.Next(0, 13)];

    for (int k = 0; k < chars.Length; k++)
    {
        chars[k] = alphabet[dice.Next(alphabet.Length)];
    }

    string text = new string(chars);
    string kept = string.Concat(text.Where(c => c >= '0' && c <= '9'));

    if (kept.Length != text.Length)
    {
        mixed++;
    }

    if (DigitsOnlyTextHelper.GetDigitsOnly(text) != kept)
    {
        wrong++;
    }
}

Check($"Лимит — ванильный: 2000 random texts keep exactly their ten ASCII digits ({mixed} with other characters, {wrong} wrong)", wrong == 0 && mixed > 1000);

Console.WriteLine("Лимит — ванильный: the limit field shows the typed number without the zeros in front — DigitsOnlyTextHelper.GetWithoutLeadingZeros");
var numbers = new (string Name, string Text, string Expected)[]
{
    ("a zero in front of another digit is dropped", "05", "5"),
    ("zeros in front of other digits are dropped", "007", "7"),
    ("two zeros give one zero", "00", "0"),
    ("three zeros give one zero", "000", "0"),
    ("zero alone is the threshold of zero", "0", "0"),
    ("nothing stays nothing", "", ""),
    ("a number without a zero in front stays as it is", "10", "10"),
    ("zeros not in front stay", "100", "100"),
};

foreach (var (name, text, expected) in numbers)
{
    string got = DigitsOnlyTextHelper.GetWithoutLeadingZeros(text);
    Check($"Лимит — ванильный: {name}: «{text}» gives «{got}»{(got == expected ? "" : $", expected «{expected}»")}", got == expected);
}

// The two steps one after the other, as MaxCol applies them: what the field returned — typed or pasted — is digits
// only, then without the zeros in front.
string GetLimitText(string? text) => DigitsOnlyTextHelper.GetWithoutLeadingZeros(DigitsOnlyTextHelper.GetDigitsOnly(text));
var shown = new (string Name, string? Text, string Expected)[]
{
    ("a typed «05»", "05", "5"),
    ("a typed «0»", "0", "0"),
    ("an emptied field", "", ""),
    ("a pasted «a0b12»", "a0b12", "12"),
    ("a pasted «0a07»", "0a07", "7"),
};

foreach (var (name, text, expected) in shown)
{
    string got = GetLimitText(text);
    Check($"Лимит — ванильный: the field shows «{got}» for {name}{(got == expected ? "" : $", expected «{expected}»")}", got == expected);
}

Console.WriteLine("Лимит — ванильный: SlaughterTableRow.MaxCol passes what its field returned through both steps of the helper and stores and parses only what the second returned — read from the built method: it draws a window and is not called");
var byCode = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (OpCode)(f.GetValue(null) ?? default(OpCode))).ToDictionary(op => unchecked((ushort)op.Value));
using var pe = new PEReader(File.OpenRead(typeof(ScrollViewLayout).Assembly.Location));
var metadata = pe.GetMetadataReader();

// The member a call's token names: «Type.Method».
string GetMemberName(int token)
{
    var handle = MetadataTokens.EntityHandle(token);

    if (handle.Kind == HandleKind.MethodSpecification)
    {
        handle = metadata.GetMethodSpecification((MethodSpecificationHandle)handle).Method;
    }

    if (handle.Kind == HandleKind.MethodDefinition)
    {
        var definition = metadata.GetMethodDefinition((MethodDefinitionHandle)handle);

        return $"{metadata.GetString(metadata.GetTypeDefinition(definition.GetDeclaringType()).Name)}.{metadata.GetString(definition.Name)}";
    }

    if (handle.Kind == HandleKind.MemberReference)
    {
        var reference = metadata.GetMemberReference((MemberReferenceHandle)handle);
        var parent = reference.Parent;
        string owner = parent.Kind == HandleKind.TypeReference ? metadata.GetString(metadata.GetTypeReference((TypeReferenceHandle)parent).Name)
            : parent.Kind == HandleKind.TypeDefinition ? metadata.GetString(metadata.GetTypeDefinition((TypeDefinitionHandle)parent).Name)
            : "?";

        return $"{owner}.{metadata.GetString(reference.Name)}";
    }

    return "?";
}

// The instructions of one method of the mod's assembly: where each starts, its opcode and its operand — a call's
// token, a local's number. A switch has no place in these methods and is not read.
List<(int Offset, OpCode Op, int Operand)> GetMethodCode(string type, string method)
{
    foreach (var handle in metadata.MethodDefinitions)
    {
        var definition = metadata.GetMethodDefinition(handle);

        if (definition.RelativeVirtualAddress == 0
            || metadata.GetString(metadata.GetTypeDefinition(definition.GetDeclaringType()).Name) != type
            || metadata.GetString(definition.Name) != method)
        {
            continue;
        }

        byte[] il = pe.GetMethodBody(definition.RelativeVirtualAddress).GetILBytes()!;
        var code = new List<(int Offset, OpCode Op, int Operand)>();

        for (int i = 0; i < il.Length;)
        {
            int offset = i;
            ushort value = il[i++];

            if (value == 0xFE)
            {
                value = (ushort)(0xFE00 | il[i++]);
            }

            var op = byCode[value];
            int operand = 0;

            switch (op.OperandType)
            {
                case OperandType.InlineNone:
                    break;
                case OperandType.ShortInlineBrTarget:
                    operand = i + 1 + (sbyte)il[i];
                    i += 1;
                    break;
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar:
                    operand = il[i];
                    i += 1;
                    break;
                case OperandType.InlineVar:
                    operand = BitConverter.ToUInt16(il, i);
                    i += 2;
                    break;
                case OperandType.InlineBrTarget:
                    operand = i + 4 + BitConverter.ToInt32(il, i);
                    i += 4;
                    break;
                case OperandType.InlineI:
                case OperandType.ShortInlineR:
                    i += 4;
                    break;
                case OperandType.InlineI8:
                case OperandType.InlineR:
                    i += 8;
                    break;
                default:
                    operand = BitConverter.ToInt32(il, i);
                    i += 4;
                    break;
            }

            code.Add((offset, op, operand));
        }

        return code;
    }

    return [];
}

// The local an instruction stores to or loads; -1 when it is neither.
int GetLocalNumber((int Offset, OpCode Op, int Operand) instruction)
{
    var op = instruction.Op;

    if (op == OpCodes.Stloc_0 || op == OpCodes.Ldloc_0)
    {
        return 0;
    }

    if (op == OpCodes.Stloc_1 || op == OpCodes.Ldloc_1)
    {
        return 1;
    }

    if (op == OpCodes.Stloc_2 || op == OpCodes.Ldloc_2)
    {
        return 2;
    }

    if (op == OpCodes.Stloc_3 || op == OpCodes.Ldloc_3)
    {
        return 3;
    }

    return op == OpCodes.Stloc || op == OpCodes.Stloc_S || op == OpCodes.Ldloc || op == OpCodes.Ldloc_S || op == OpCodes.Ldloca || op == OpCodes.Ldloca_S ? instruction.Operand : -1;
}

bool IsStore(OpCode op) => op == OpCodes.Stloc || op == OpCodes.Stloc_S || op == OpCodes.Stloc_0 || op == OpCodes.Stloc_1 || op == OpCodes.Stloc_2 || op == OpCodes.Stloc_3;
bool IsAddressOfLocal(OpCode op) => op == OpCodes.Ldloca || op == OpCodes.Ldloca_S;

var maxCol = GetMethodCode("SlaughterTableRow", "MaxCol");
var calls = maxCol.Select((instruction, index) => (Index: index, instruction))
    .Where(c => c.instruction.Op == OpCodes.Call || c.instruction.Op == OpCodes.Callvirt)
    .Select(c => (c.Index, c.instruction.Op, Name: GetMemberName(c.instruction.Operand))).ToList();
int GetCallCount(string name) => calls.Count(c => c.Name == name);
int GetCallIndex(string name) => calls.FindIndex(c => c.Name == name);

int field = GetCallIndex("Widgets.TextField");
int digits = GetCallIndex("DigitsOnlyTextHelper.GetDigitsOnly");
int zeros = GetCallIndex("DigitsOnlyTextHelper.GetWithoutLeadingZeros");
int parse = GetCallIndex("Int32.TryParse");
// The local an instruction stores to right after a call; -1 when the call is not found or the next instruction is no store.
int GetLocalStoredAfter(int call) => call >= 0 && call + 1 < maxCol.Count && IsStore(maxCol[call + 1].Op) ? GetLocalNumber(maxCol[call + 1]) : -1;
// What a step gets is what the call before it returned: on the stack right after that call, or through a local stored
// right after it and loaded right before the step's call — and not written again in between. What the second step
// returned goes to a local right after its call, and that local is what the buffer and int.TryParse get.
int digitsLocal = digits >= 0 ? GetLocalStoredAfter(calls[digits].Index) : -1;
int stored = zeros >= 0 ? GetLocalStoredAfter(calls[zeros].Index) : -1;
int fieldLocal = field >= 0 ? GetLocalStoredAfter(calls[field].Index) : -1;
// Whether the local is written again in the instructions between two calls, after the store that follows the first of them.
bool IsRewrittenBetween(int first, int last, int local) => local >= 0 && maxCol.Skip(first + 2).Take(Math.Max(0, last - first - 2)).Any(i => IsStore(i.Op) && GetLocalNumber(i) == local);
bool fieldFedOk = digits > field && field >= 0 && (calls[digits].Index - 1 == calls[field].Index
    || (fieldLocal >= 0 && GetLocalNumber(maxCol[calls[digits].Index - 1]) == fieldLocal && !IsRewrittenBetween(calls[field].Index, calls[digits].Index, fieldLocal)));
bool fedOk = zeros > digits && digits >= 0 && (calls[zeros].Index - 1 == calls[digits].Index
    || (digitsLocal >= 0 && GetLocalNumber(maxCol[calls[zeros].Index - 1]) == digitsLocal && !IsRewrittenBetween(calls[digits].Index, calls[zeros].Index, digitsLocal)));
var bufferWrites = Enumerable.Range(0, maxCol.Count).Where(i => maxCol[i].Op == OpCodes.Stind_Ref).ToList();
// The buffer is written null when the limit is lifted and the result of the second step otherwise — never the text of the field.
bool bufferOk = stored >= 0 && bufferWrites.All(i => i > 0 && (maxCol[i - 1].Op == OpCodes.Ldnull || GetLocalNumber(maxCol[i - 1]) == stored)) && bufferWrites.Any(i => GetLocalNumber(maxCol[i - 1]) == stored);
int beforeParse = parse >= 0 ? calls[parse].Index : -1;
bool parseOk = stored >= 0 && GetCallCount("Int32.TryParse") == 1 && beforeParse >= 2 && GetLocalNumber(maxCol[beforeParse - 2]) == stored && IsAddressOfLocal(maxCol[beforeParse - 1].Op);

Check($"Лимит — ванильный: MaxCol reads its field once ({GetCallCount("Widgets.TextField")} Verse.Widgets.TextField)", field >= 0 && GetCallCount("Widgets.TextField") == 1);
Check($"Лимит — ванильный: MaxCol passes what Widgets.TextField returned through DigitsOnlyTextHelper.GetDigitsOnly once, right after it ({GetCallCount("DigitsOnlyTextHelper.GetDigitsOnly")})", fieldFedOk && GetCallCount("DigitsOnlyTextHelper.GetDigitsOnly") == 1);
Check($"Лимит — ванильный: MaxCol passes what GetDigitsOnly returned through DigitsOnlyTextHelper.GetWithoutLeadingZeros once, right after it ({GetCallCount("DigitsOnlyTextHelper.GetWithoutLeadingZeros")})", zeros == digits + 1 && digits >= 0 && GetCallCount("DigitsOnlyTextHelper.GetWithoutLeadingZeros") == 1 && fedOk);
Check("Лимит — ванильный: MaxCol stores what GetWithoutLeadingZeros returned", stored >= 0);
Check($"Лимит — ванильный: MaxCol writes into its buffer only what GetWithoutLeadingZeros returned ({bufferWrites.Count} writes)", bufferOk);
Check($"Лимит — ванильный: MaxCol parses only what GetWithoutLeadingZeros returned ({GetCallCount("Int32.TryParse")} Int32.TryParse)", parseOk);

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;
