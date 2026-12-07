// The save round trip of every rule, run on the real mod and integration assemblies outside the game: a rule is
// filled against its defaults, writes the save tree through its own ExposeData — the game's Scribe as the stand-in
// has it, a deep object by its class — and a fresh rule reads that tree back; every field must return.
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
    .Where(t => !t.IsAbstract && (t.IsSubclassOf(typeof(BasePriorityRule)) || (typeof(ISpecialRule).IsAssignableFrom(t) && typeof(IExposable).IsAssignableFrom(t))))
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

    // The condition of a condition rule: a hediff rule of its own def. The conditions of a composite: a list of one.
    if (type == typeof(BasePriorityRule))
    {
        return new HediffPriorityRule { has = false, hediff = GenDefDatabase.Register(new HediffDef { defName = "Def_" + field.Name }) };
    }

    if (type == typeof(List<BasePriorityRule>))
    {
        return new List<BasePriorityRule>
        {
            new HediffAnyPriorityRule { has = false, kind = HediffKind.Implant },
            new CompositePriorityRule { mode = CompositeMode.Any, conditions = [new HediffPriorityRule { has = false, hediff = GenDefDatabase.Register(new HediffDef { defName = "Def_" + field.Name }) }] }
        };
    }

    throw new NotSupportedException($"{field.DeclaringType?.Name}.{field.Name}: {type.Name}");
}

// Rules by their fields: two rules are the same when of one type and every field is the same, a condition and a
// list of conditions included.
bool Same(object? before, object? after)
{
    if (before is BasePriorityRule rule)
    {
        return after is BasePriorityRule other && rule.GetType() == other.GetType() && FieldsOf(rule.GetType()).All(f => Same(f.GetValue(rule), f.GetValue(other)));
    }

    if (before is List<BasePriorityRule> list)
    {
        return after is List<BasePriorityRule> otherList && list.Count == otherList.Count && list.Zip(otherList, Same).All(same => same);
    }

    return Equals(before, after);
}

string Show(object? value)
{
    if (value is BasePriorityRule rule)
    {
        return rule.GetType().Name + "{" + string.Join(", ", FieldsOf(rule.GetType()).Select(f => f.Name + "=" + Show(f.GetValue(rule)))) + "}";
    }

    if (value is List<BasePriorityRule> list)
    {
        return "[" + string.Join(", ", list.Select(Show)) + "]";
    }

    return value is Def def ? def.defName : value?.ToString() ?? "null";
}

Console.WriteLine($"{ruleTypes.Length} rule types");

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

Console.WriteLine($"{checks} fields, {failures} lost");
return failures;
