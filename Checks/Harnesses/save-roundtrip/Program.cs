// The save round trip of every rule and every condition, run on the real mod and integration assemblies outside the
// game: one is filled against its defaults, writes the save tree through its own ExposeData — the game's Scribe as the
// stand-in has it, a deep object by its class — and a fresh one reads that tree back; every field must return.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using RimWorld;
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


// Specs/save-compatibility.md, «Правило и условие по качеству гибрида» (ASM-0149): the keys of the save, the defaults without them,
// and the grade outside the list in the post-load pass — the same ScribeTree the walk above uses.
void Hq(string name, bool ok, string fact = "")
{
    checks++;
    if (!ok)
    {
        failures++;
    }
    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}{(ok ? "" : " — " + fact)}");
}

const string hq = "Правило и условие по качеству гибрида";
var hqTree = ScribeTree.Save(() => new HybridQualityPriorityRule { above = false, quality = QualityCategory.Masterwork }.ExposeData());
var hqBack = new HybridQualityPriorityRule();
ScribeTree.Load(hqTree, () => hqBack.ExposeData());
Hq($"{hq}: the rule is written under «above» and «quality» and reads back", hqTree.OuterXml.Contains("<above>") && hqTree.OuterXml.Contains("<quality>") && !hqBack.above && hqBack.quality == QualityCategory.Masterwork, hqTree.OuterXml);
var hqFresh = new HybridQualityPriorityRule();
ScribeTree.Load(ScribeTree.Save(() => new UnconditionalCondition().ExposeData()), () => hqFresh.ExposeData());
Hq($"{hq}: a save without the keys gives «not below normal»", hqFresh.above && hqFresh.quality == QualityCategory.Normal, $"{hqFresh.above}:{hqFresh.quality}");
var hqAwful = new HybridQualityPriorityRule();
ScribeTree.Load(ScribeTree.Save(() => new HybridQualityPriorityRule { quality = QualityCategory.Awful }.ExposeData()), () => hqAwful.ExposeData());
Scribe.mode = LoadSaveMode.PostLoadInit;
hqAwful.ExposeData();
Scribe.mode = LoadSaveMode.Inactive;
Hq($"{hq}: Awful from a save comes to Poor in the rule's post-load pass", hqAwful.quality == QualityCategory.Poor, $"{hqAwful.quality}");
var hqConditionBack = new HybridQualityCondition();
ScribeTree.Load(ScribeTree.Save(() => new HybridQualityCondition { above = false, quality = QualityCategory.Good }.ExposeData()), () => hqConditionBack.ExposeData());
Hq($"{hq}: the condition is written under the same two keys and reads back", !hqConditionBack.above && hqConditionBack.quality == QualityCategory.Good, $"{hqConditionBack.above}:{hqConditionBack.quality}");
var hqConditionAwful = new HybridQualityCondition();
ScribeTree.Load(ScribeTree.Save(() => new HybridQualityCondition { quality = QualityCategory.Awful }.ExposeData()), () => hqConditionAwful.ExposeData());
Scribe.mode = LoadSaveMode.PostLoadInit;
hqConditionAwful.ExposeData();
Scribe.mode = LoadSaveMode.Inactive;
Hq($"{hq}: and in the condition's", hqConditionAwful.quality == QualityCategory.Poor, $"{hqConditionAwful.quality}");
Console.WriteLine($"{checks} fields, {failures} lost");
return failures;
