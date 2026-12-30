// The save round trip of every rule and every condition, run on the real mod and integration assemblies outside the
// game: one is filled against its defaults, writes the save tree through its own ExposeData — the game's Scribe as the
// stand-in has it, a deep object by its class — and a fresh one reads that tree back; every field must return.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Reflection;
using ASM;
using Verse;

var failures = 0;
var checks = 0;

// The windows and the map component need game types the stand-in has no trace of: they do not load, the rules do.
Type[] Loadable(Assembly assembly)
{
    try
    {
        return assembly.GetTypes();
    }
    catch (ReflectionTypeLoadException e)
    {
        return e.Types.Where(t => t is not null).ToArray()!;
    }
}

var assemblies = new[] { typeof(BasePriorityRule).Assembly, typeof(TraitPriorityRule).Assembly };
var ruleTypes = assemblies.SelectMany(Loadable)
    .Where(t => !t.IsAbstract && (t.IsSubclassOf(typeof(BasePriorityRule)) || t.IsSubclassOf(typeof(SpecialListCondition)) || (typeof(ISpecialRule).IsAssignableFrom(t) && typeof(IExposable).IsAssignableFrom(t))))
    .OrderBy(t => t.FullName)
    .ToArray();

FieldInfo[] FieldsOf(Type type) => type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

// What makes a lost field visible: the saved value differs from what a fresh rule starts with.
object AgainstDefault(FieldInfo field, object? current)
{
    var type = field.FieldType;

    if (type == typeof(bool))
    {
        return !(bool)current!;
    }

    if (type.IsEnum)
    {
        return Enum.GetValues(type).Cast<object>().First(value => !value.Equals(current));
    }

    if (type == typeof(int))
    {
        return (int)current! + 3;
    }

    if (typeof(Def).IsAssignableFrom(type))
    {
        var def = (Def)Activator.CreateInstance(type)!;
        def.defName = "Def_" + field.Name;
        return GenDefDatabase.RegisterDef(def);
    }

    // The condition of a rule by condition: a hediff condition of its own def.
    if (type == typeof(SpecialListCondition))
    {
        return new HediffCondition { has = false, hediff = GenDefDatabase.Register(new HediffDef { defName = "Def_" + field.Name }) };
    }

    // The conditions of a composite: one by a hediff and an empty group beside it. The composite exists from its own
    // level of the chain only, so it is made by name and the list holds the hediff condition alone below that level.
    if (type == typeof(List<SpecialListCondition>))
    {
        var conditions = new List<SpecialListCondition>
        {
            new HediffCondition { has = false, hediff = GenDefDatabase.Register(new HediffDef { defName = "Def_" + field.Name }) }
        };
        var compositeType = typeof(SpecialListCondition).Assembly.GetType("ASM.CompositeCondition");

        if (compositeType != null)
        {
            var composite = (SpecialListCondition)System.Activator.CreateInstance(compositeType)!;
            var mode = compositeType.GetField("mode")!;
            mode.SetValue(composite, Enum.Parse(mode.FieldType, "Any"));
            conditions.Add(composite);
        }

        return conditions;
    }

    throw new NotSupportedException($"{field.DeclaringType?.Name}.{field.Name}: {type.Name}");
}

// Rules by their fields: two rules are the same when of one type and every field is the same — a condition of the
// special lists and a list of conditions included.
bool Same(object? before, object? after)
{
    if (before is SpecialListCondition condition)
    {
        return after is SpecialListCondition other && condition.GetType() == other.GetType() && FieldsOf(condition.GetType()).All(f => Same(f.GetValue(condition), f.GetValue(other)));
    }

    if (before is BasePriorityRule rule)
    {
        return after is BasePriorityRule other && rule.GetType() == other.GetType() && FieldsOf(rule.GetType()).All(f => Same(f.GetValue(rule), f.GetValue(other)));
    }

    if (before is List<SpecialListCondition> list)
    {
        return after is List<SpecialListCondition> otherList && list.Count == otherList.Count && list.Zip(otherList, Same).All(same => same);
    }

    return Equals(before, after);
}

string Show(object? value)
{
    if (value is SpecialListCondition condition)
    {
        return condition.GetType().Name + "{" + string.Join(", ", FieldsOf(condition.GetType()).Select(f => f.Name + "=" + Show(f.GetValue(condition)))) + "}";
    }

    if (value is BasePriorityRule rule)
    {
        return rule.GetType().Name + "{" + string.Join(", ", FieldsOf(rule.GetType()).Select(f => f.Name + "=" + Show(f.GetValue(rule)))) + "}";
    }

    if (value is List<SpecialListCondition> list)
    {
        return "[" + string.Join(", ", list.Select(Show)) + "]";
    }

    return value is Def def ? def.defName : value?.ToString() ?? "null";
}

Console.WriteLine($"{ruleTypes.Length} rule and condition types");

foreach (var type in ruleTypes)
{
    var saved = Activator.CreateInstance(type)!;
    var fields = FieldsOf(type);

    foreach (var field in fields)
    {
        field.SetValue(saved, AgainstDefault(field, field.GetValue(saved)));
    }

    var tree = ScribeTree.Save(() => ((IExposable)saved).ExposeData());
    var loaded = Activator.CreateInstance(type)!;
    ScribeTree.Load(tree, () => ((IExposable)loaded).ExposeData());

    foreach (var field in fields)
    {
        checks++;
        var before = field.GetValue(saved);
        var after = field.GetValue(loaded);
        var same = Same(before, after);

        if (!same)
        {
            failures++;
        }

        var neverWritten = !tree.OuterXml.Contains($"<{field.Name}");

        Console.WriteLine($"{(same ? "ok  " : "FAIL")} {type.Name}.{field.Name}: saved {Show(before)}, loaded {Show(after)}{(!same && neverWritten ? " (never written to the save tree)" : "")}");
    }
}


// Rule: Общий список приоритетов (save-compatibility.md) — the kind's general priority list in the save tree and back.
Console.WriteLine("the general priority list of a kind");
string TellOrder(KindPrioritySettings settings) => string.Join(",", settings.general.GetDisplayOrder(settings, null).Select(e => $"{e.bucket}:{e.rule.GetType().Name}"));

var ordered = new KindPrioritySettings();
var orderedRules = new List<BasePriorityRule>();

foreach (var type in ruleTypes.Where(t => t.IsSubclassOf(typeof(BasePriorityRule))))
{
    var rule = (BasePriorityRule)Activator.CreateInstance(type)!;

    foreach (var field in FieldsOf(type))
    {
        field.SetValue(rule, AgainstDefault(field, field.GetValue(rule)));
    }

    ordered.Add(type.Name.StartsWith("Pregnancy", StringComparison.Ordinal) ? RuleBucket.AdultFemale : RuleBucket.AdultMale, rule);
    orderedRules.Add(rule);
}

ordered.general.Move(orderedRules.Count - 1, 0, ordered, null);
var orderedTree = ScribeTree.Save(ordered.ExposeData);
var savedOrder = TellOrder(ordered);
checks++;
var written = orderedTree.OuterXml.Contains("<generalCustomized>") && orderedTree.OuterXml.Contains("<generalPriority>");
Console.WriteLine($"{(written ? "ok  " : "FAIL")} Общий список приоритетов: the set order is written — generalCustomized and generalPriority");
failures += written ? 0 : 1;
var readBack = new KindPrioritySettings();
ScribeTree.Load(orderedTree, readBack.ExposeData);
ScribeTree.PostLoadInit(readBack.ExposeData);
checks++;
var orderSame = readBack.HasGeneralOrder && TellOrder(readBack) == savedOrder;
Console.WriteLine($"{(orderSame ? "ok  " : "FAIL")} Общий список приоритетов: read back — the orderSame order and the flag, {orderedRules.Count} rules of {orderedRules.Count} types");
Console.WriteLine($"      saved {savedOrder}");
Console.WriteLine($"      readBack {TellOrder(readBack)}");
failures += orderSame ? 0 : 1;
// A rule that did not come through the load — its row goes, the rest keep the order.
var gone = readBack.general.GetDisplayOrder(readBack, null)[1].rule;
readBack.ruleSets.Values.First(set => set.rules.Contains(gone)).rules.Remove(gone);
var rest = TellOrder(readBack);
checks++;
var kept = rest == string.Join(",", savedOrder.Split(',').Where(part => !part.EndsWith(":" + gone.GetType().Name, StringComparison.Ordinal))) && readBack.HasGeneralOrder;
Console.WriteLine($"{(kept ? "ok  " : "FAIL")} Общий список приоритетов: a rule gone after the load takes its row along, the others keep the order");
failures += kept ? 0 : 1;
// A tree without the nodes — a save from savedOrder the list: no order set.
var plain = new KindPrioritySettings();
plain.Add(RuleBucket.AdultMale, new BondPriorityRule());
var plainTree = ScribeTree.Save(plain.ExposeData);
var freshRead = new KindPrioritySettings();
ScribeTree.Load(plainTree, freshRead.ExposeData);
ScribeTree.PostLoadInit(freshRead.ExposeData);
checks++;
var unset = !freshRead.HasGeneralOrder && !plainTree.OuterXml.Contains("generalCustomized") && !plainTree.OuterXml.Contains("generalPriority");
Console.WriteLine($"{(unset ? "ok  " : "FAIL")} Общий список приоритетов: a tree without the nodes writes none and reads as no order set");
failures += unset ? 0 : 1;
Console.WriteLine($"{checks} fields, {failures} lost");
return failures;
