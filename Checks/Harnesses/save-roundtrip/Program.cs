// The save round trip of every rule and every condition, run on the real mod and integration assemblies outside the
// game: one is filled against its defaults, writes the save tree through its own ExposeData — the game's Scribe as the
// stand-in has it, a deep object by its class — and a fresh one reads that tree back; every field must return.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Reflection;
using System.Xml;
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

Console.WriteLine("the attribute has of the genetic disease rule and condition (ASM-0150)");
// A save without the element is read into a fresh rule and condition: the stand-in's reader leaves a value whose label is absent to
// the field's own start - «has», the same default the game's Scribe hands over (Scribe_Values.Look(ref has, "has", true)); with the
// element - as written.
var gdNoRule = new XmlDocument();
gdNoRule.LoadXml("<li Class=\"ASM.GeneticDiseasePriorityRule\" />");
var gdRule = new GeneticDiseasePriorityRule();
ScribeTree.Load(gdNoRule.DocumentElement!, () => gdRule.ExposeData());
checks++;
Console.WriteLine($"{(gdRule.has ? "ok  " : "FAIL")} GeneticDiseasePriorityRule.has: a fresh rule of a save without the element - has {gdRule.has}, expected True");
if (!gdRule.has) failures++;
var gdYesRule = new XmlDocument();
gdYesRule.LoadXml("<li Class=\"ASM.GeneticDiseasePriorityRule\"><has>False</has></li>");
var gdRule2 = new GeneticDiseasePriorityRule();
ScribeTree.Load(gdYesRule.DocumentElement!, () => gdRule2.ExposeData());
checks++;
Console.WriteLine($"{(!gdRule2.has ? "ok  " : "FAIL")} GeneticDiseasePriorityRule.has: a save with the element - has {gdRule2.has}, expected False");
if (gdRule2.has) failures++;
var gdNoCondition = new XmlDocument();
gdNoCondition.LoadXml("<condition Class=\"ASM.GeneticDiseaseCondition\" />");
var gdCondition = new GeneticDiseaseCondition();
ScribeTree.Load(gdNoCondition.DocumentElement!, () => gdCondition.ExposeData());
checks++;
Console.WriteLine($"{(gdCondition.has ? "ok  " : "FAIL")} GeneticDiseaseCondition.has: a fresh condition of a save without the element - has {gdCondition.has}, expected True");
if (!gdCondition.has) failures++;
var gdYesCondition = new XmlDocument();
gdYesCondition.LoadXml("<condition Class=\"ASM.GeneticDiseaseCondition\"><has>False</has></condition>");
var gdCondition2 = new GeneticDiseaseCondition();
ScribeTree.Load(gdYesCondition.DocumentElement!, () => gdCondition2.ExposeData());
checks++;
Console.WriteLine($"{(!gdCondition2.has ? "ok  " : "FAIL")} GeneticDiseaseCondition.has: a save with the element - has {gdCondition2.has}, expected False");
if (gdCondition2.has) failures++;

Console.WriteLine($"{checks} fields, {failures} lost");
return failures;
