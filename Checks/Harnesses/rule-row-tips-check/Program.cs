// The tooltips of a rule row of the priorities tab — the rules «Подсветка», «Названия правил о черте и о болезни»
// and «Подсказка правила» of Specs/kind-settings.md (the last two for the special lists too — Specs/special-rules.md) —
// run on the real mod assembly outside the game; the game's and Unity's assemblies are stand-ins. One message about the
// rule's validation problems wherever the mouse is: over the row and over its warning icon alike. The label's tip is
// the line about the click and what the rule tells about itself. The tips are counted by the row's own static methods
// (KindSlaughterPrioritiesTab, ConditionSpecialRulesSource), taken by name like the window classes.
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

// What a rule tells is built with StringBuilder.AppendLine — the platform's line break; the expected text is written with LF.
string OneTip(string? text) => text?.Replace("\r\n", "\n") ?? "";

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

Console.WriteLine("the label's tip — the rules «Названия правил о черте и о болезни» and «Подсказка правила»");
var labelTip = tab.GetMethod("GetLabelTip", BindingFlags.NonPublic | BindingFlags.Static);
var source = mod.GetType("ASM.ConditionSpecialRulesSource", true)!;
var conditionTip = source.GetMethod("GetConditionTip", BindingFlags.NonPublic | BindingFlags.Static);

Check("Подсказка правила: подсказку подписи считают статические методы — KindSlaughterPrioritiesTab.GetLabelTip, ConditionSpecialRulesSource.GetConditionTip",
    (labelTip != null, conditionTip != null), (true, true));

if (labelTip == null || conditionTip == null)
{
    // Nothing else can run: in this build the rows do not count the label's tips themselves.
    Console.WriteLine($"{checks} checks, {failures} failures");
    return failures;
}

string LabelTipOf(ASM.BasePriorityRule rule) => (string)labelTip.Invoke(null, [rule])!;

string ConditionTipOf(ASM.ConditionSpecialRule rule) => (string)conditionTip.Invoke(null, [rule])!;

// No language data outside the game: a key is its own text, and the line about the click is its key.
var click = "ASM.CondToggleTip";
var speed = new RimWorld.StatDef { defName = "MoveSpeed", label = "move speed" };
var shooting = new RimWorld.StatDef { defName = "Shooting", label = "shooting" };
var consciousness = new Verse.PawnCapacityDef { defName = "Consciousness", label = "consciousness" };
var nuzzle = new Verse.HediffDef
{
    defName = "Nuzzle",
    label = "nuzzle",
    description = "The animal nuzzles people.",
    stages =
    [
        new Verse.HediffStage
        {
            statOffsets = [new RimWorld.StatModifier { stat = speed, value = 0.2f }],
            statFactors = [new RimWorld.StatModifier { stat = shooting, value = 1.05f }],
            capMods = [new Verse.PawnCapacityModifier { capacity = consciousness, offset = 0.1f }]
        }
    ]
};
var bare = new Verse.HediffDef { defName = "Bare", label = "bare" };
var flu = new Verse.HediffDef { defName = "Flu", label = "flu", makesSickThought = true, description = "A viral disease." };
var plague = new Verse.HediffDef { defName = "Plague", label = "plague", makesSickThought = true };
var cut = new Verse.HediffDef { defName = "Cut", label = "cut", description = "A cut." };

Console.WriteLine("the names of the rules about one trait and about one disease");
Check("Названия: правило об одной черте названо «Есть черта»", new ASM.TraitPriorityRule { trait = nuzzle }.Label, "ASM.CondHasTrait[Nuzzle]");
Check("Названия: его вариант «нет» — «Нет черты»", new ASM.TraitPriorityRule { trait = nuzzle, has = false }.Label, "ASM.CondNoTrait[Nuzzle]");
Check("Названия: условие особого списка об одной черте названо так же",
    $"{new ASM.TraitCondition { trait = nuzzle }.Label} | {new ASM.TraitCondition { trait = nuzzle, has = false }.Label}", "ASM.CondHasTrait[Nuzzle] | ASM.CondNoTrait[Nuzzle]");
Check("Названия: правило об одной болезни названо «Есть болезнь» и «Нет болезни»",
    $"{new ASM.DiseasePriorityRule { disease = flu }.Label} | {new ASM.DiseasePriorityRule { disease = flu, has = false }.Label}", "ASM.CondHasDisease[Flu] | ASM.CondNoDisease[Flu]");
Check("Названия: условие особого списка об одной болезни названо так же",
    $"{new ASM.DiseaseCondition { disease = flu }.Label} | {new ASM.DiseaseCondition { disease = flu, has = false }.Label}", "ASM.CondHasDisease[Flu] | ASM.CondNoDisease[Flu]");
Check("Названия: правило о травме, импланте и эффекте названо как прежде",
    $"{new ASM.HediffPriorityRule { hediff = cut }.Label} | {new ASM.HediffCondition { hediff = cut, has = false }.Label}", "ASM.CondHas[Cut] | ASM.CondMissing[Cut]");
Check("Названия: общие правила по чертам названы как прежде",
    $"{new ASM.TraitGeneralPriorityRule().Label} | {new ASM.TraitGeneralCondition().Label}", "ASM.CondTraitHas | ASM.CondTraitHas");
Check("Названия: без def'а правило названо так же, с местозаполнителем",
    $"{new ASM.TraitPriorityRule().Label} | {new ASM.TraitCondition().Label} | {new ASM.DiseasePriorityRule().Label} | {new ASM.DiseaseCondition().Label}",
    "ASM.CondHasTrait[?] | ASM.CondHasTrait[?] | ASM.CondHasDisease[?] | ASM.CondHasDisease[?]");
// A list with the same disease rule twice: its validation messages name the rule as its label does.
var twice = new ASM.KindPrioritySettings();
twice.Add(true, true, new ASM.DiseasePriorityRule { disease = flu });
twice.Add(true, true, new ASM.DiseasePriorityRule { disease = flu });
var messages = string.Join(" | ", twice.Validate(true, true).Select(problems => string.Join(",", problems.Distinct())));
Check("Названия: в сообщении проверки списка правило названо так же — «Дубликат правила» называет вторую строку новым названием",
    messages.Contains("ASM.ValidationRuleRef[ASM.CondHasDisease[Flu], 2]"), true);

Console.WriteLine("what a rule tells about itself — GetInfoTip");
// The trait's text, a blank line, then what it gives: stat offsets, stat factors, capacity offsets.
var traitInfo = "The animal nuzzles people.\n\nMove speed: +0.2\nShooting: +5%\nConsciousness: +10%";
Check("Подсказка правила: правило об одной черте рассказывает о ней — её текст, прибавки и множители характеристик, прибавки способностей",
    OneTip(new ASM.TraitPriorityRule { trait = nuzzle }.GetInfoTip()), traitInfo);
Check("Подсказка правила: рассказ тот же, что таблица выбора черт показывает над именем черты — TraitDisplay.GetTip",
    new ASM.TraitPriorityRule { trait = nuzzle }.GetInfoTip(), ASM.TraitDisplay.GetTip(nuzzle));
Check("Подсказка правила: условие особого списка об одной черте рассказывает то же", OneTip(new ASM.TraitCondition { trait = nuzzle }.GetInfoTip()), traitInfo);
Check("Подсказка правила: рассказ не зависит от варианта правила", OneTip(new ASM.TraitPriorityRule { trait = nuzzle, has = false }.GetInfoTip()), traitInfo);
Check("Подсказка правила: черта без текста и без модификаторов не рассказывает ничего", new ASM.TraitPriorityRule { trait = bare }.GetInfoTip() is { Length: > 0 }, false);
Check("Подсказка правила: def, который не загрузился, — рассказа нет", (new ASM.TraitPriorityRule().GetInfoTip(), new ASM.TraitCondition().GetInfoTip()), ((string?)null, (string?)null));
Check("Подсказка правила: правило об одной болезни рассказывает описание из игры",
    $"{new ASM.DiseasePriorityRule { disease = flu }.GetInfoTip()} | {new ASM.DiseaseCondition { disease = flu }.GetInfoTip()}", "A viral disease. | A viral disease.");
Check("Подсказка правила: правило о травме, импланте и эффекте — описание из игры",
    $"{new ASM.HediffPriorityRule { hediff = cut }.GetInfoTip()} | {new ASM.HediffCondition { hediff = cut }.GetInfoTip()}", "A cut. | A cut.");
Check("Подсказка правила: хедифф без описания не рассказывает ничего",
    (new ASM.DiseasePriorityRule { disease = plague }.GetInfoTip(), new ASM.HediffCondition { hediff = bare }.GetInfoTip()), ((string?)null, (string?)null));

var nothing = new object[]
{
    new ASM.BondPriorityRule(), new ASM.PregnancyPriorityRule(), new ASM.TrainingGeneralPriorityRule(), new ASM.DiseaseAnyPriorityRule(),
    new ASM.TraitGeneralPriorityRule(), new ASM.BondCondition(), new ASM.DiseaseAnyCondition(), new ASM.TraitGeneralCondition()
};
Check("Подсказка правила: правила без рассказа — о привязанности, беременности, об умении, общие — рассказа не имеют",
    nothing.Select(rule => rule is ASM.BasePriorityRule priority ? priority.GetInfoTip() : ((ASM.SpecialListCondition)rule).GetInfoTip()).All(tip => tip == null), true);

Console.WriteLine("the label's tip");
Check("Подсказка правила: в списке приоритетов — строка о клике, пустая строка, рассказ правила", LabelTipOf(new ASM.TraitPriorityRule { trait = nuzzle }), click + "\n\n" + traitInfo);
Check("Подсказка правила: о болезни — строка о клике и описание", LabelTipOf(new ASM.DiseasePriorityRule { disease = flu }), click + "\n\nA viral disease.");
Check("Подсказка правила: без рассказа — одна строка о клике",
    $"{LabelTipOf(new ASM.BondPriorityRule())} | {LabelTipOf(new ASM.TrainingGeneralPriorityRule())} | {LabelTipOf(new ASM.DiseasePriorityRule { disease = plague })} | {LabelTipOf(new ASM.TraitPriorityRule { trait = bare })}",
    $"{click} | {click} | {click} | {click}");
Check("Подсказка правила: без def'а — одна строка о клике", LabelTipOf(new ASM.TraitPriorityRule()), click);
Check("Подсказка правила: в особом списке — строка о клике, пустая строка, рассказ условия",
    $"{ConditionTipOf(new ASM.ConditionCullRule { condition = new ASM.TraitCondition { trait = nuzzle } })} | {ConditionTipOf(new ASM.ConditionProtectRule { condition = new ASM.DiseaseCondition { disease = flu } })}",
    $"{click}\n\n{traitInfo} | {click}\n\nA viral disease.");
Check("Подсказка правила: в особом списке без рассказа — одна строка о клике",
    $"{ConditionTipOf(new ASM.ConditionCullRule { condition = new ASM.BondCondition() })} | {ConditionTipOf(new ASM.ConditionCullRule())}", $"{click} | {click}");

// «Строка правила по порогу возраста» / «Условие по порогу возраста» (ASM-0145): the label's tip is the line about the click — the rule tells nothing more; the row hands the field its width.
Console.WriteLine("the age threshold");
Check("Подсказка правила: порог возраста — одна строка о клике у правила и у условия в обоих списках",
    $"{LabelTipOf(new ASM.AgeThresholdPriorityRule())} | {ConditionTipOf(new ASM.ConditionProtectRule { condition = new ASM.AgeThresholdCondition() })} | {ConditionTipOf(new ASM.ConditionCullRule { condition = new ASM.AgeThresholdCondition { atLeast = false, years = 3 } })}", $"{click} | {click} | {click}");
Check("Поле порога возраста: ширина поля строки — 72 у правила и у условия с ним; у правила без условия поля нет",
    $"{new ASM.AgeThresholdPriorityRule().GetRowFieldWidth()} | {new ASM.AgeThresholdCondition().GetRowFieldWidth()} | {new ASM.ConditionProtectRule { condition = new ASM.AgeThresholdCondition() }.GetRowFieldWidth()} | {new ASM.ConditionCullRule { condition = new ASM.AgeThresholdCondition() }.GetRowFieldWidth()} | {new ASM.ConditionCullRule { condition = new ASM.BondCondition() }.GetRowFieldWidth()} | {new ASM.ConditionCullRule().GetRowFieldWidth()}",
    "72 | 72 | 72 | 72 | 0 | 0");

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;
