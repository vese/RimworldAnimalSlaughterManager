// The tooltips of a rule row of the priorities tab — the rule «Подсветка» of Specs/kind-settings.md — run on the
// real mod assembly outside the game; the game's and Unity's assemblies are stand-ins. One message about the
// rule's validation problems wherever the mouse is: over the row and over its warning icon alike. The tips are
// counted by the tab's own static methods (KindSlaughterPrioritiesTab), taken by name like the window classes.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...] [-p:UnityStub=...]
using System.Reflection;
using UnityEngine;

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

    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {Text(actual)}{(same ? "" : $", expected {Text(expected)}")}");
}

string Text(object? value) => value switch
{
    null => "null",
    string s => "\"" + s.Replace("\n", "\\n") + "\"",
    _ => value.ToString() ?? "",
};

string Show(Rect rect) => $"({rect.x}, {rect.y}, {rect.width}, {rect.height})";

var mod = typeof(ASM.ASMKeys).Assembly;
var tab = mod.GetType("ASM.KindSlaughterPrioritiesTab", true)!;
var tips = new[] { "GetRowTip", "GetIconTip", "GetRowTipAreas" }
    .ToDictionary(name => name, name => tab.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static));

Console.WriteLine("where the tips are counted");
var missing = tips.Where(pair => pair.Value == null).Select(pair => pair.Key).ToList();
Check("Подсветка: подсказки строки считают статические методы вкладки — GetRowTip, GetIconTip, GetRowTipAreas",
    missing.Count == 0 ? "на месте" : "нет: " + string.Join(", ", missing), "на месте");

if (missing.Count > 0)
{
    // Nothing else can run: in this build the tab does not count the tips itself.
    Console.WriteLine($"{checks} checks, {failures} failures");
    return failures;
}

var rowTip = tips["GetRowTip"]!;
var iconTip = tips["GetIconTip"]!;
var rowTipAreas = tips["GetRowTipAreas"]!;

string? RowTipOf(string[]? problems) => (string?)rowTip.Invoke(null, [problems]);

string? IconTipOf(string[]? problems, string? notice) => (string?)iconTip.Invoke(null, [problems, notice]);

(Rect Before, Rect After) Areas(Rect row, Rect icon) => ((Rect, Rect))rowTipAreas.Invoke(null, [row, icon])!;

var two = new[] { "Дубликат правила 2", "Избыточное правило: правилами 1" };
var one = new[] { "Дубликат правила 2" };
var notice = "У животных этого вида такой черты не бывает";

Console.WriteLine("the row's tip");
Check("Подсветка: подсказка строки — проблемы, по одной в строке", RowTipOf(two), "Дубликат правила 2\nИзбыточное правило: правилами 1");
Check("Подсветка: одна проблема — одна строка", RowTipOf(one), "Дубликат правила 2");
Check("Подсветка: без проблем подсказки строки нет", RowTipOf([]), null);
Check("Подсветка: без списка проблем подсказки строки нет", RowTipOf(null), null);

Console.WriteLine("the icon's tip");
Check("Подсветка: подсказка значка — те же проблемы одним сообщением", IconTipOf(two, null), RowTipOf(two));
Check("Подсветка: подсказка значка с уведомлением о виде — проблемы, пустая строка, уведомление", IconTipOf(two, notice),
    "Дубликат правила 2\nИзбыточное правило: правилами 1\n\n" + notice);
Check("Подсветка: без проблем значок говорит только уведомлением о виде", IconTipOf(null, notice), notice);
Check("Подсветка: без проблем и без уведомления значка нет", IconTipOf(null, null), null);
Check("Подсветка: пустой список проблем — всё равно что нет проблем", IconTipOf([], notice), notice);
Check("Подсветка: у строки с проблемами значок есть при любом уведомлении о виде — подсказку строки всегда режут по его квадрату",
    (IconTipOf(one, null) != null, IconTipOf(one, notice) != null), (true, true));

var keys = typeof(ASM.ASMKeys).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => field.GetRawConstantValue()).ToList();
Check("Подсветка: общего сообщения о конфликте нет — ключа ASM.CondProblemTip в ASMKeys нет", keys.Contains("ASM.CondProblemTip"), false);

Console.WriteLine("the parts of the row under the row's tip");
Check("Подсветка: части строки считают по квадрату значка — параметр не обнуляемый, строки с проблемами без значка не бывает",
    rowTipAreas.GetParameters()[1].ParameterType, typeof(Rect));

var row = new Rect(10f, 20f, 300f, 30f);
var icon = new Rect(250f, 25f, 20f, 20f);
var (before, after) = Areas(row, icon);
Check("Подсветка: под значком подсказка строки не показывается — часть до значка", Show(before), Show(new Rect(10f, 20f, 240f, 30f)));
Check("Подсветка: под значком подсказка строки не показывается — часть после значка", Show(after), Show(new Rect(270f, 20f, 40f, 30f)));
Check("Подсветка: обе части во всю высоту строки", (before.height, after.height), (row.height, row.height));
Check("Подсветка: части строки и значок вместе — вся строка", before.width + icon.width + after.width, row.width);

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;
