// The condition of a special rule, run on the real mod and integration assemblies outside the game. Two rules of
// Specs/special-rules.md. «Подходящая область правила»: which age groups and sexes a rule's menus offer for a
// pregnancy and for another condition, and that a rule's scope is one its condition takes — the widest it takes — in
// a new rule, on a replaced condition, from a save, from a list preset, from a kind preset. «Условие — отдельное
// правило особых списков»: a condition is a rule of the special lists' own, independent of the rules of the priority
// lists — every kind keeps itself through a copy, its preset model, a save and the V2 file form, tests, names and
// switches by its own code, and neither the special rules nor the priority rules name the other's types. «Цвет подписи
// условия»: the color a condition hands its row for the label — a trait's is the trait's own, every other is white.
// «Цвет подписи правила» of Specs/kind-settings.md (ASM-0076): the same for a rule of the priority lists — a trait
// rule's is the trait's own, every other is white; written out apart from the conditions' expectations, as the two
// families keep their own property.
// The game's assembly is a stand-in with the Scribe members the rules reach (asm-stub/ScribeTree.cs). The expectations
// are written out here: no rule of the priority lists is asked for what a condition should do.
// Not here: the row's drawing and the add menus — they are the engine's.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml;
using UnityEngine;
using ASM;
using RimWorld;
using Verse;

var failures = 0;
var checks = 0;

void Check(string name, object actual, object expected)
{
    checks++;
    var same = Equals(actual, expected);

    if (!same)
    {
        failures++;
    }

    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: {actual}{(same ? "" : $", expected [{expected}]")}");
}

string T(string key) => key.Translate().Resolve();

string ShowAgeGroups(IEnumerable<AgeScope> groups) => string.Join(",", groups);

string ShowSexes(IEnumerable<GenderScope> sexes) => string.Join(",", sexes);

string ShowScope(ConditionSpecialRule rule) => $"{rule.ageScope}/{rule.genderScope}";

// A condition by its kind and fields: the same text for equal conditions.
string Show(SpecialListCondition? condition) => condition switch
{
    null => "null",
    BondCondition bond => $"bond:{(bond.has ? "has" : "no")}",
    PregnancyCondition pregnancy => $"pregnancy:{(pregnancy.has ? "has" : "no")}",
    DiseaseCondition disease => $"disease:{(disease.has ? "has" : "no")}:{disease.disease?.defName}",
    DiseaseAnyCondition any => $"anyDisease:{(any.has ? "has" : "no")}",
    TrainingCondition training => $"training:{(training.has ? "has" : "no")}:{training.trainable?.defName}",
    TrainingGeneralCondition level => $"trainingLevel:{level.type}",
    UnconditionalCondition => "unconditional",
    TraitCondition trait => $"trait:{(trait.has ? "has" : "no")}:{trait.trait?.defName}",
    TraitGeneralCondition set => $"traitSet:{(set.has ? "has" : "no")}:{set.type}/{set.inheritability}",
    _ => "OTHER:" + condition.GetType().Name,
};

string NameOf(ISpecialRule rule)
{
    var condition = ((ConditionSpecialRule)rule).condition;

    return condition is PregnancyCondition { has: true } ? "Pregnant" : condition is PregnancyCondition ? "Not pregnant" : condition is UnconditionalCondition ? T(ASMKeys.CondGeneralUnconditional) : "bond";
}

string Rules(IEnumerable<ISpecialRule> rules, string list) => string.Join(", ", rules.Select(rule => $"{list} {NameOf(rule)} {ShowScope((ConditionSpecialRule)rule)}"
    + (rule is ConditionProtectRule protect ? $" keep={protect.keepCount}" : "")));

string RulesOf(SpecialRulesSettings settings) => Rules(settings.protectRules.rules, "protect") + " || " + Rules(settings.forceCullRules.rules, "cull");

SpecialRulesSettings Load(string xml)
{
    var document = new XmlDocument();
    document.LoadXml("<save>" + xml + "</save>");
    var settings = new SpecialRulesSettings();
    ScribeTree.Load(document.DocumentElement!, settings.ExposeData);
    ScribeTree.PostLoadInit(settings.ExposeData);

    return settings;
}

// The registrations the game runs from the static constructors: the mod's conditions by their own class, the
// integration's by hand.
RuntimeHelpers.RunClassConstructor(typeof(PresetsRegistration).TypeHandle);
RuntimeHelpers.RunClassConstructor(typeof(SpecialSettingsRegistration).TypeHandle);
RuleConverters.Add<IV2ConditionConverter>(new V2TraitConditionConverter());
RuleConverters.Add<IV2ConditionConverter>(new V2TraitGeneralConditionConverter());

var nuzzle = GenDefDatabase.Register(new HediffDef { defName = "Nuzzle", label = "nuzzle" });
var flu = GenDefDatabase.Register(new HediffDef { defName = "Flu", label = "flu", makesSickThought = true });
var rescue = GenDefDatabase.Register(new TrainableDef { defName = "Rescue", label = "rescue" });

// The kinds the scopes follow: a sexed kind and one without sexes — KindSexHelper.IsSexless — whose every animal the game
// generates as Gender.None, so a sexed scope matches none of them.
var sexedKind = GenDefDatabase.Register(new ThingDef { defName = "Cow", label = "cow", race = new RaceProperties { hasGenders = true } });
var sexlessKind = GenDefDatabase.Register(new ThingDef { defName = "Lumen", label = "lumen", race = new RaceProperties { hasGenders = false } });
// A kind whose animals can get pregnant by the game's rules (KindSexHelper.CanGetPregnant): sexes and one reproductive life
// stage, as the kind special-conditions-check gets its pregnancy entry for. The two stand kinds have no life stages, so the
// pregnancy source brings them nothing — a source is asked for this kind.
var reproductiveKind = GenDefDatabase.Register(new ThingDef { defName = "Heifer", label = "heifer", race = new RaceProperties { hasGenders = true, lifeStageAges = [new LifeStageAge { def = new RimWorld.LifeStageDef { reproductive = true } }] } });

var pregnancy = new PregnancyCondition();
var notPregnant = new PregnancyCondition { has = false };
var ages = (AgeScope[])[AgeScope.Both, AgeScope.Adult, AgeScope.Young];
var sexes = (GenderScope[])[GenderScope.Any, GenderScope.Male, GenderScope.Female];

// Rule: Условие — отдельное правило особых списков
Console.WriteLine("a condition is a rule of the special lists' own, independent of the rules of the priority lists");
Check("classes | the condition of a special rule is a rule of the special lists", typeof(ConditionSpecialRule).GetField("condition")!.FieldType, typeof(SpecialListCondition));
Check("classes | the special rules' preset models hold the condition's own preset model", (typeof(ConditionProtectRulePreset).GetField("Condition")!.FieldType, typeof(ConditionCullRulePreset).GetField("Condition")!.FieldType), (typeof(SpecialListConditionPreset), typeof(SpecialListConditionPreset)));
Check("classes | the special rules' file models hold the condition's own file model", (typeof(V2ConditionProtectRulePreset).GetField("Condition")!.FieldType, typeof(V2ConditionCullRulePreset).GetField("Condition")!.FieldType), (typeof(V2ConditionPreset), typeof(V2ConditionPreset)));
Check("classes | the priority rule has no condition's scope", $"{typeof(BasePriorityRule).GetProperty("AgeScopes") is null} {typeof(BasePriorityRule).GetProperty("GenderScopes") is null}", "True True");
Check("classes | the priority rule and its model implement nothing of the special lists", typeof(BasePriorityRule).GetInterfaces().Concat(typeof(BasePriorityRulePreset).GetInterfaces()).Any(type => type.Name.StartsWith("ISpecialRule") || type.Name.StartsWith("ICondition")), false);
Check("classes | the priority rule stays a saveable object of the game", typeof(IExposable).IsAssignableFrom(typeof(BasePriorityRule)), true);

// Neither family names a type of the other: the types a class holds, takes and returns, and its base. The families are
// told by what a class is — a condition, a rule, their models and sources — wherever it lives.
bool IsPriority(Type? type) => type != null && (typeof(BasePriorityRule).IsAssignableFrom(type) || typeof(BasePriorityRulePreset).IsAssignableFrom(type)
    || typeof(IRuleOptionsSource).IsAssignableFrom(type) || typeof(IRuleGroup).IsAssignableFrom(type)
    || typeof(V2RulePreset).IsAssignableFrom(type) || typeof(IV2PriorityRuleConverter).IsAssignableFrom(type));

bool IsSpecial(Type? type) => type != null && (typeof(SpecialListCondition).IsAssignableFrom(type) || typeof(SpecialListConditionPreset).IsAssignableFrom(type)
    || typeof(ISpecialRule).IsAssignableFrom(type) || typeof(BaseSpecialRulePreset).IsAssignableFrom(type) || typeof(ISpecialRulesSource).IsAssignableFrom(type)
    || typeof(IConditionOptionsSource).IsAssignableFrom(type) || typeof(V2ConditionPreset).IsAssignableFrom(type)
    || typeof(V2SpecialRulePreset).IsAssignableFrom(type) || typeof(IV2ConditionConverter).IsAssignableFrom(type) || typeof(IV2SpecialRuleConverter).IsAssignableFrom(type));

IEnumerable<Type> Leaves(Type type)
{
    if (type.IsArray)
    {
        foreach (var leaf in Leaves(type.GetElementType()!))
        {
            yield return leaf;
        }
    }
    else if (type.IsGenericType)
    {
        foreach (var argument in type.GetGenericArguments())
        {
            foreach (var leaf in Leaves(argument))
            {
                yield return leaf;
            }
        }
    }
    else
    {
        yield return type;
    }
}

IEnumerable<Type> Mentioned(Type type)
{
    const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    return type.GetFields(flags).Select(field => field.FieldType)
        .Concat(type.GetProperties(flags).Select(property => property.PropertyType))
        .Concat(type.GetConstructors(flags).SelectMany(ctor => ctor.GetParameters()).Select(parameter => parameter.ParameterType))
        .Concat(type.GetMethods(flags).SelectMany(method => method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType)))
        .Append(type.BaseType)
        .Where(named => named != null && named != typeof(object) && named != typeof(ValueType))
        .SelectMany(Leaves);
}

var ofTheMod = new[] { typeof(ConditionSpecialRule).Assembly, typeof(TraitCondition).Assembly }
    .SelectMany(assembly =>
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(type => type != null).Select(type => type!);
        }
    })
    .Where(type => type.IsClass && type.Namespace == "ASM")
    .ToArray();
Check("classes | no type of the special lists' rules names a type of the priority rules", string.Join(", ", ofTheMod.Where(IsSpecial).Where(type => Mentioned(type).Any(IsPriority)).Select(type => type.Name)), "");
Check("classes | no type of the priority rules names a type of the special lists' rules", string.Join(", ", ofTheMod.Where(IsPriority).Where(type => Mentioned(type).Any(IsSpecial)).Select(type => type.Name)), "");

var conditionSources = ServiceRegistry.GetServices<IConditionOptionsSource>().Select(source => source.GetType().Name).ToArray();
var withoutHediffs = conditionSources.Where(name => name != "HediffConditionOptionsSource").ToArray();
Check("menu | the add menu's conditions: the condition without a trait first, then as the priority lists' rules do — pregnancy, bond, disease, training", string.Join(", ", withoutHediffs), "UnconditionalConditionOptionsSource, PregnancyConditionOptionsSource, BondConditionOptionsSource, DiseaseConditionOptionsSource, TrainingConditionOptionsSource, HybridQualityConditionOptionsSource");
Check("menu | the hediff conditions' source (PR #58 and later), where this branch has it, stands right after the diseases", conditionSources.SequenceEqual(withoutHediffs) || string.Join(", ", conditionSources) == "UnconditionalConditionOptionsSource, PregnancyConditionOptionsSource, BondConditionOptionsSource, DiseaseConditionOptionsSource, HediffConditionOptionsSource, TrainingConditionOptionsSource, HybridQualityConditionOptionsSource", true);
// The mark of a source (IProtectOnlyConditionSource) and the flag of the conditions it brings (SpecialListCondition.IsProtectOnly)
// must agree: the add menus filter by the mark, a list that is read — by the flag. Every source is asked for the kind that can
// get pregnant, and every entry's action is run, as the menu runs it. A source that brought nothing fails as well: an empty
// list agrees with any mark, so the count is part of the check.
foreach (var source in ServiceRegistry.GetServices<IConditionOptionsSource>())
{
    var brought = new List<SpecialListCondition>();
    var options = new List<FloatMenuOption>();
    // The hybrid quality is for a hybrid of Vanilla Genetics Expanded alone (ASM-0149): its source is asked for such a kind.
    var hybridKind = new ThingDef { defName = "GR_Wolfbear", comps = [new CompProperties { compClass = typeof(GeneticRim.CompHybrid) }] };
    source.AddConditionOptions(options, source is HybridQualityConditionOptionsSource ? hybridKind : reproductiveKind, brought.Add);
    foreach (var option in options)
    {
        option.action?.Invoke();
    }
    var marked = source is IProtectOnlyConditionSource;
    var off = brought.Count(condition => condition.IsProtectOnly != marked);
    Check($"menu | {source.GetType().Name}: {(marked ? "a marked source brings conditions" : "a source without the mark brings conditions")} ({brought.Count}), {(marked ? "all" : "none")} IsProtectOnly — {off} off", brought.Count > 0 && off == 0, true);
}

var samples = new (string Kind, SpecialListCondition Condition, string Text, string FileType)[]
{
    ("bond", new BondCondition(), "bond:has", "BondCondition"),
    ("bond", new BondCondition { has = false }, "bond:no", "BondCondition"),
    ("pregnancy", new PregnancyCondition { has = false }, "pregnancy:no", "PregnancyCondition"),
    ("disease", new DiseaseCondition { disease = flu }, "disease:has:Flu", "DiseaseCondition"),
    ("any disease", new DiseaseAnyCondition { has = false }, "anyDisease:no", "DiseaseAnyCondition"),
    ("training", new TrainingCondition { trainable = rescue }, "training:has:Rescue", "TrainingCondition"),
    ("training level", new TrainingGeneralCondition { type = TrainingGeneralType.Full }, "trainingLevel:Full", "TrainingGeneralCondition"),
    ("unconditional", new UnconditionalCondition(), "unconditional", "UnconditionalCondition"),
    ("trait", new TraitCondition { trait = nuzzle }, "trait:has:Nuzzle", "TraitCondition"),
    ("trait set", new TraitGeneralCondition { has = false, type = TraitType.Negative, inheritability = TraitInheritability.Inheritable }, "traitSet:no:Negative/Inheritable", "TraitGeneralCondition"),
};

Check("classes | every condition kind is a class of the special lists", samples.All(sample => sample.Condition.GetType().BaseType == typeof(SpecialListCondition)), true);

foreach (var (kindName, sample, sampleText, fileType) in samples)
{
    Check($"kind {kindName} | a copy is the same condition of its own", $"{Show(sample.Clone())} | another object {!ReferenceEquals(sample.Clone(), sample)}", $"{sampleText} | another object True");
    Check($"kind {kindName} | the preset model and back is the same condition", Show(sample.ToPreset().ToCondition()), sampleText);

    var saved = new SpecialRulesSettings();
    // A force-cull rule of the condition without a trait is left out when a list is read (SpecialRulesSet.RemoveProtectOnlyRules): that sample's round goes through the protection list.
    if (sample is UnconditionalCondition)
    {
        saved.protectRules.Add([new ConditionProtectRule { condition = sample }]);
    }
    else
    {
        saved.forceCullRules.Add([new ConditionCullRule { condition = sample }]);
    }
    var xml = ScribeTree.Save(saved.ExposeData).OuterXml;
    var back = sample is UnconditionalCondition
        ? ((ConditionSpecialRule)Load(xml["<save>".Length..^"</save>".Length]).protectRules.rules.Single()).condition
        : ((ConditionSpecialRule)Load(xml["<save>".Length..^"</save>".Length]).forceCullRules.rules.Single()).condition;
    Check($"kind {kindName} | the save and back is the same condition, by its own class", $"{Show(back)} | names a priority rule: {xml.Contains("PriorityRule")}", $"{sampleText} | names a priority rule: False");

    var converter = new V2ConditionProtectRuleConverter();
    var file = (V2ConditionProtectRulePreset)converter.ToFile(new ConditionProtectRulePreset { Condition = sample.ToPreset(), KeepCount = 2 })!;
    var fileXml = PresetSerializer.SerializeContent(file);
    Check($"kind {kindName} | the V2 file form and back is the same condition, by its own file type", $"{Show(((ConditionProtectRulePreset)converter.ToModel(file)!).Condition!.ToCondition())} | {file.Condition!.GetType().Name} | {fileXml.Contains($"xsi:type=\"{fileType}\"")}", $"{sampleText} | V2{fileType}Preset | True");
}

// Every kind by its own code: the label and the animals matched at each variant of a full round. What a stand-in
// pawn is: its sex, whether it is adult, the hediffs it carries, what it can learn and what it has learned. No one is
// pregnant, and no one is bonded (the stand-in has no bonds to count: the bond is checked by its labels alone).
Console.WriteLine("a condition tests, names and switches by its own code");
Pawn PawnOf(Gender gender, bool adult, TrainabilityDef? trainability, TrainableDef[] learned, params HediffDef[] hediffs)
{
    var pawn = new Pawn
    {
        def = new ThingDef { race = new RaceProperties { trainability = trainability } },
        gender = gender,
        ageTracker = new() { CurLifeStage = new() { reproductive = adult } },
        health = new() { hediffSet = new() { hediffs = [.. hediffs.Select(def => new Hediff { def = def })] } }
    };

    if (learned.Length > 0)
    {
        pawn.training = new Pawn_TrainingTracker { pawn = pawn, Learned = [.. learned] };
    }

    return pawn;
}

// Two skills the game offers an animal of the middle trainability — default ones: the game's rule for an animal counts
// only those, and since ASM-0078 «fully trained» of the level condition asks the game about the animal itself, as the
// rule of the priority lists does. The stand-in's list of them is what the rules count.
var haul = GenDefDatabase.Register(new TrainableDef { defName = "Haul", label = "haul", requiredTrainability = TrainabilityDefOf.Intermediate, defaultTrainable = true });
rescue.requiredTrainability = TrainabilityDefOf.Intermediate;
rescue.defaultTrainable = true;
TrainableUtility.TrainableDefsInListOrder.Clear();
TrainableUtility.TrainableDefsInListOrder.AddRange([rescue, haul]);

// 0 — the first skill learned; 1 — both; 2 — none, though the animal could; 3 and 4 — animals that cannot learn at all.
var animals = new[]
{
    PawnOf(Gender.Male, true, TrainabilityDefOf.Intermediate, [rescue], nuzzle),
    PawnOf(Gender.Female, true, TrainabilityDefOf.Intermediate, [rescue, haul], nuzzle),
    PawnOf(Gender.Female, true, TrainabilityDefOf.Intermediate, []),
    PawnOf(Gender.Male, true, TrainabilityDefOf.None, [], flu),
    PawnOf(Gender.Female, false, TrainabilityDefOf.None, []),
};

string Matched(SpecialListCondition condition, Pawn[] pawns)
{
    var matched = new List<int>();

    for (var i = 0; i < pawns.Length; i++)
    {
        if (condition.Matches(pawns[i]))
        {
            matched.Add(i);
        }
    }

    return string.Join(",", matched);
}

void Cycle(string kind, SpecialListCondition condition, Pawn[] pawns, params (string Label, string Matched)[] expected)
{
    var first = $"{condition.Label} | {Matched(condition, pawns)}";

    for (var i = 0; i < expected.Length; i++)
    {
        Check($"{kind} | variant {i + 1}: its label and the animals it matches", $"{condition.Label} | {Matched(condition, pawns)}", $"{expected[i].Label} | {expected[i].Matched}");
        condition.ChangeVariant();
    }

    Check($"{kind} | the variants come full circle", $"{condition.Label} | {Matched(condition, pawns)}", first);
}

Cycle("bond", new BondCondition(), [], (T(ASMKeys.CondBondHas), ""), (T(ASMKeys.CondBondMissing), ""));
Cycle("pregnancy", new PregnancyCondition(), animals, (T(ASMKeys.CondPregnantHas), ""), (T(ASMKeys.CondPregnantMissing), "0,1,2,3,4"));
Cycle("disease", new DiseaseCondition { disease = flu }, animals, ($"{T(ASMKeys.CondHasDisease)}[Flu]", "3"), ($"{T(ASMKeys.CondNoDisease)}[Flu]", "0,1,2,4"));
Cycle("any disease", new DiseaseAnyCondition(), animals, (T(ASMKeys.CondDiseaseAnyHas), "3"), (T(ASMKeys.CondDiseaseAnyMissing), "0,1,2,4"));
Cycle("training", new TrainingCondition { trainable = rescue }, animals, ($"{T(ASMKeys.CondTrainingLearned)}[Rescue]", "0,1"), ($"{T(ASMKeys.CondTrainingNot)}[Rescue]", "2,3,4"));
Cycle("training level", new TrainingGeneralCondition(), animals, (T(ASMKeys.CondTrainingPartialOrFull), "0,1"), (T(ASMKeys.CondTrainingFull), "1"), (T(ASMKeys.CondTrainingNone), "2,3,4"), (T(ASMKeys.CondTrainingPartial), "0"));
Cycle("trait", new TraitCondition { trait = nuzzle }, animals, ($"{T(ASMKeys.CondHasTrait)}[Nuzzle]", "0,1"), ($"{T(ASMKeys.CondNoTrait)}[Nuzzle]", "2,3,4"));

// «Условие без черты»: met by every animal, by no one that is not there; no variant — the label's tip of its row has no
// line about the click. The click itself is guarded in the window (ConditionSpecialRulesSource.DrawCondition), not here:
// ChangeVariant of a condition without a variant is empty whatever HasVariant says, so a check of the click cannot fail.
var unconditional = new UnconditionalCondition();
Check("unconditional | met by every animal of the kind", Matched(unconditional, animals), "0,1,2,3,4");
Check("unconditional | no pawn is no match", unconditional.Matches(null), false);
Check("unconditional | it has no variant", unconditional.HasVariant, false);
Check("unconditional | the other conditions have one", $"{new BondCondition().HasVariant}/{new PregnancyCondition().HasVariant}/{new TraitCondition().HasVariant}", "True/True/True");
// HasVariant and the tip go together: the tip of the row (GetConditionTip) leaves out the line about the click when the
// condition says it has no variant — a condition that claims one gets the line, and has nothing to switch.
var unconditionalTip = typeof(ConditionSpecialRulesSource).GetMethod("GetConditionTip", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [new ConditionProtectRule { condition = new UnconditionalCondition() }]);
Check("unconditional | no variant, and the label's tip has no line about the click — together", $"{unconditional.HasVariant} | {unconditionalTip}", $"False | {T(ASMKeys.CondUnconditionalTip)}");

// The trait set: two known ATS traits, a good and a bad one, and an animal carrying each. ATS is not active in the
// stand-in, so no trait counts as inheritable: the «inheritable» filter names none, the rest — as their polarity says.
var known = new[] { GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_Good", label = "good" }), GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_Bad", label = "bad", isBad = true }) };
DefDatabase<HediffDef>.AllDefsListForReading.AddRange(known);
var carriers = new[] { PawnOf(Gender.Female, true, TrainabilityDefOf.None, [], known[0]), PawnOf(Gender.Female, true, TrainabilityDefOf.None, [], known[1]), PawnOf(Gender.Female, true, TrainabilityDefOf.None, []) };

string SetLabel(bool has, TraitType type, TraitInheritability inheritability)
{
    var (hasKey, missingKey) = (type, inheritability) switch
    {
        (TraitType.Both, TraitInheritability.Both) => (ASMKeys.CondTraitHas, ASMKeys.CondTraitMissing),
        (TraitType.Both, TraitInheritability.Inheritable) => (ASMKeys.CondInheritableTraitHas, ASMKeys.CondInheritableTraitMissing),
        (TraitType.Both, TraitInheritability.NonInheritable) => (ASMKeys.CondNonInheritableTraitHas, ASMKeys.CondNonInheritableTraitMissing),
        (TraitType.Positive, TraitInheritability.Both) => (ASMKeys.CondPositiveHas, ASMKeys.CondPositiveMissing),
        (TraitType.Positive, TraitInheritability.Inheritable) => (ASMKeys.CondInheritablePositiveHas, ASMKeys.CondInheritablePositiveMissing),
        (TraitType.Positive, TraitInheritability.NonInheritable) => (ASMKeys.CondNonInheritablePositiveHas, ASMKeys.CondNonInheritablePositiveMissing),
        (TraitType.Negative, TraitInheritability.Both) => (ASMKeys.CondNegativeHas, ASMKeys.CondNegativeMissing),
        (TraitType.Negative, TraitInheritability.Inheritable) => (ASMKeys.CondInheritableNegativeHas, ASMKeys.CondInheritableNegativeMissing),
        _ => (ASMKeys.CondNonInheritableNegativeHas, ASMKeys.CondNonInheritableNegativeMissing),
    };

    return T(has ? hasKey : missingKey);
}

bool SetHas(Pawn pawn, TraitType type, TraitInheritability inheritability) => inheritability != TraitInheritability.Inheritable
    && known.Any(trait => pawn.HasTrait(trait) && (type == TraitType.Both || trait.isBad == (type == TraitType.Negative)));

string SetMatched(bool has, TraitType type, TraitInheritability inheritability) => string.Join(",", carriers.Where(pawn => SetHas(pawn, type, inheritability) == has).Select(pawn => Array.IndexOf(carriers, pawn)));

var set = new TraitGeneralCondition();
var setApart = new List<string>();
var walk = new List<string>();

for (var click = 0; click < 18; click++)
{
    var expectedLabel = SetLabel(set.has, set.type, set.inheritability);
    var expectedMatched = SetMatched(set.has, set.type, set.inheritability);

    if (set.Label != expectedLabel || Matched(set, carriers) != expectedMatched)
    {
        setApart.Add($"{(set.has ? "has" : "no")}:{set.type}:{set.inheritability} gives {set.Label} | {Matched(set, carriers)}, not {expectedLabel} | {expectedMatched}");
    }

    walk.Add($"{(set.has ? "has" : "no")}:{set.type}:{set.inheritability}");
    set.ChangeVariant();
}

Check("trait set | eighteen variants: each its own label and the animals it matches", string.Join("; ", setApart), "");
Check("trait set | the click walks «has / missing», then the trait type, then the inheritability", string.Join(" ", walk),
    "has:Both:Both no:Both:Both has:Positive:Both no:Positive:Both has:Negative:Both no:Negative:Both has:Both:Inheritable no:Both:Inheritable has:Positive:Inheritable no:Positive:Inheritable has:Negative:Inheritable no:Negative:Inheritable has:Both:NonInheritable no:Both:NonInheritable has:Positive:NonInheritable no:Positive:NonInheritable has:Negative:NonInheritable no:Negative:NonInheritable");
Check("trait set | the variants come full circle", $"{set.has} {set.type} {set.inheritability}", "True Both Both");

// Rule: Цвет подписи условия. The color a condition hands its row for its label: a trait's is the trait's own — green
// for a beneficial trait, red for a detrimental one, by the game's HediffDef.isBad — in both of its variants; every
// other condition hands white, the row's own color: the mod's conditions, the trait set (it names no one trait) and a
// trait whose def did not load. The rule hands its condition's color on, and white without a condition. How the row
// draws the label with it is the engine's — it is looked at in the game.
Console.WriteLine("a condition hands its row the color of its label");
string ShowColor(Color color) => string.Join(",", new[] { color.r, color.g, color.b, color.a }.Select(part => part.ToString("0.##", CultureInfo.InvariantCulture)));

Check("label color | a beneficial trait is green, a detrimental one is red", $"{ShowColor(new TraitCondition { trait = known[0] }.LabelColor)} {ShowColor(new TraitCondition { trait = known[1] }.LabelColor)}", "0.7,1,0.7,1 1,0.7,0.7,1");
Check("label color | the trait's own color, the one the trait table names the trait in", $"{ShowColor(new TraitCondition { trait = known[0] }.LabelColor) == ShowColor(TraitDisplay.GetColor(known[0]))} {ShowColor(new TraitCondition { trait = known[1] }.LabelColor) == ShowColor(TraitDisplay.GetColor(known[1]))}", "True True");
Check("label color | the same in «missing»", $"{ShowColor(new TraitCondition { trait = known[0], has = false }.LabelColor)} {ShowColor(new TraitCondition { trait = known[1], has = false }.LabelColor)}", "0.7,1,0.7,1 1,0.7,0.7,1");
Check("label color | a trait whose def did not load is white", ShowColor(new TraitCondition().LabelColor), "1,1,1,1");
Check("label color | the trait set is white of every polarity", string.Join(" ", new[] { TraitType.Both, TraitType.Positive, TraitType.Negative }.Select(type => ShowColor(new TraitGeneralCondition { type = type }.LabelColor))), "1,1,1,1 1,1,1,1 1,1,1,1");
Check("label color | the mod's conditions are white", string.Join(", ", samples.Where(sample => sample.Condition.GetType().Assembly == typeof(ConditionSpecialRule).Assembly).Select(sample => sample.Condition).Where(condition => ShowColor(condition.LabelColor) != "1,1,1,1").Select(Show)), "");
Check("label color | the rule hands its condition's color on, in both lists", $"{ShowColor(new ConditionProtectRule { condition = new TraitCondition { trait = known[0] } }.LabelColor)} {ShowColor(new ConditionCullRule { condition = new TraitCondition { trait = known[1] } }.LabelColor)}", "0.7,1,0.7,1 1,0.7,0.7,1");
Check("label color | a rule without a condition is white", ShowColor(new ConditionProtectRule().LabelColor), "1,1,1,1");

// Rule: Цвет подписи правила (Specs/kind-settings.md). The color a rule of the priority lists hands its row for the
// label: a trait rule's is the trait's own — green for a beneficial trait, red for a detrimental one — in both of its
// variants; every other rule hands white, the row's own color: the mod's rules, the general trait rule (it names no
// one trait) and a trait whose def did not load. The property is the priority lists' own, as the conditions' is theirs:
// the base rule declares it, the trait rule alone overrides it, and no rule is a condition. The expectations are
// written out here, apart from the conditions' above. How the row draws the label with it is the engine's — it is
// looked at in the game.
Console.WriteLine("a rule of the priority lists hands its row the color of its label");
var ruleKinds = ofTheMod
    .Where(type => type.IsClass && !type.IsAbstract && type.IsSubclassOf(typeof(BasePriorityRule)))
    .Select(type => (BasePriorityRule)Activator.CreateInstance(type)!)
    .ToList();
foreach (var traitRule in ruleKinds.OfType<TraitPriorityRule>())
{
    traitRule.trait = known[0]; // with its trait: the one rule kind that is not white
}
var generalVariants = new[] { TraitType.Both, TraitType.Positive, TraitType.Negative }
    .SelectMany(type => new[] { TraitInheritability.Both, TraitInheritability.Inheritable, TraitInheritability.NonInheritable }
        .SelectMany(inheritability => new[] { true, false }.Select(has => new TraitGeneralPriorityRule { type = type, inheritability = inheritability, has = has })))
    .ToList();
string DeclaredBy(Type rule) => rule.GetProperty(nameof(BasePriorityRule.LabelColor))!.DeclaringType?.Name ?? "";

Check("rule label color | a beneficial trait is green, a detrimental one is red", $"{ShowColor(new TraitPriorityRule { trait = known[0] }.LabelColor)} {ShowColor(new TraitPriorityRule { trait = known[1] }.LabelColor)}", "0.7,1,0.7,1 1,0.7,0.7,1");
Check("rule label color | the trait's own color, the one the trait table names the trait in", $"{ShowColor(new TraitPriorityRule { trait = known[0] }.LabelColor) == ShowColor(TraitDisplay.GetColor(known[0]))} {ShowColor(new TraitPriorityRule { trait = known[1] }.LabelColor) == ShowColor(TraitDisplay.GetColor(known[1]))}", "True True");
Check("rule label color | the same in «missing»", $"{ShowColor(new TraitPriorityRule { trait = known[0], has = false }.LabelColor)} {ShowColor(new TraitPriorityRule { trait = known[1], has = false }.LabelColor)}", "0.7,1,0.7,1 1,0.7,0.7,1");
Check("rule label color | a trait whose def did not load is white", ShowColor(new TraitPriorityRule().LabelColor), "1,1,1,1");
Check("rule label color | the general trait rule is white of every variant", string.Join(" ", generalVariants.Select(rule => ShowColor(rule.LabelColor))), string.Join(" ", Enumerable.Repeat("1,1,1,1", generalVariants.Count)));
Check("rule label color | every rule kind of both assemblies is asked, and the trait rule alone is not white", $"{ruleKinds.Count} kinds: {string.Join(", ", ruleKinds.Where(rule => ShowColor(rule.LabelColor) != "1,1,1,1").Select(rule => rule.GetType().Name))}", "11 kinds: TraitPriorityRule");
Check("rule label color | the color is the priority lists' own property: the base rule declares it, the trait rule alone overrides it, and no rule is a condition", $"{DeclaredBy(typeof(BasePriorityRule))} {DeclaredBy(typeof(TraitPriorityRule))} {DeclaredBy(typeof(TraitGeneralPriorityRule))} {DeclaredBy(typeof(BondPriorityRule))} {typeof(SpecialListCondition).IsAssignableFrom(typeof(BasePriorityRule))} {typeof(BasePriorityRule).IsAssignableFrom(typeof(SpecialListCondition))}", "BasePriorityRule TraitPriorityRule BasePriorityRule BasePriorityRule False False");

// The rule is its condition narrowed to an age group and a sex. Of the animals 0 and 3 are adult males, 1 and 2 adult
// females, 4 a young female.
Console.WriteLine("a rule is its condition narrowed to an age group and a sex");
string RuleMatched(ISpecialRule rule, Pawn[] pawns) => string.Join(",", pawns.Where(pawn => rule.Matches(pawn)).Select(pawn => Array.IndexOf(pawns, pawn)));

Check("rule | the rule matches what its condition matches", RuleMatched(new ConditionProtectRule { condition = notPregnant }, animals), "0,1,2,3,4");
Check("rule | narrowed to an age group", RuleMatched(new ConditionProtectRule { condition = notPregnant, ageScope = AgeScope.Young }, animals), "4");
Check("rule | narrowed to a sex", RuleMatched(new ConditionProtectRule { condition = notPregnant, genderScope = GenderScope.Male }, animals), "0,3");
Check("rule | narrowed to both", RuleMatched(new ConditionProtectRule { condition = notPregnant, ageScope = AgeScope.Adult, genderScope = GenderScope.Female }, animals), "1,2");
Check("rule | a rule without a condition matches nothing", RuleMatched(new ConditionProtectRule(), animals), "");

// Rule: Подходящая область правила
Console.WriteLine("the age groups and the sexes the rule's menus offer");
Check("scopes | Pregnant: age", ShowAgeGroups(pregnancy.AgeScopes), "Adult");
Check("scopes | Pregnant: sex", ShowSexes(pregnancy.GenderScopes), "Female");
Check("scopes | Not pregnant: age", ShowAgeGroups(notPregnant.AgeScopes), "Adult");
Check("scopes | Not pregnant: sex", ShowSexes(notPregnant.GenderScopes), "Female");
Check("scopes | another condition: age", ShowAgeGroups(new BondCondition().AgeScopes), "Both,Adult,Young");
Check("scopes | another condition: sex", ShowSexes(new BondCondition().GenderScopes), "Any,Male,Female");
Check("scopes | the rule follows its condition: age", ShowAgeGroups(new ConditionProtectRule { condition = pregnancy }.AgeScopes), "Adult");
Check("scopes | the rule follows its condition: sex", ShowSexes(new ConditionProtectRule { condition = pregnancy }.GenderScopes), "Female");
Check("scopes | the other list's rule too: age", ShowAgeGroups(new ConditionCullRule { condition = notPregnant }.AgeScopes), "Adult");
Check("scopes | the other list's rule too: sex", ShowSexes(new ConditionCullRule { condition = notPregnant }.GenderScopes), "Female");
Check("scopes | a rule of another condition: age", ShowAgeGroups(new ConditionProtectRule { condition = new BondCondition() }.AgeScopes), "Both,Adult,Young");
Check("scopes | a rule of another condition: sex", ShowSexes(new ConditionProtectRule { condition = new BondCondition() }.GenderScopes), "Any,Male,Female");
Check("scopes | a rule without a condition: age", ShowAgeGroups(new ConditionProtectRule().AgeScopes), "Both,Adult,Young");
Check("scopes | a rule without a condition: sex", ShowSexes(new ConditionProtectRule().GenderScopes), "Any,Male,Female");
Check("scopes | the condition without a trait: every age group", ShowAgeGroups(new UnconditionalCondition().AgeScopes), "Both,Adult,Young");
Check("scopes | the condition without a trait: every sex, Any first", ShowSexes(new UnconditionalCondition().GenderScopes), "Any,Male,Female");
Check("scopes | the rule follows the condition without a trait", $"{ShowAgeGroups(new ConditionProtectRule { condition = new UnconditionalCondition() }.AgeScopes)} | {ShowSexes(new ConditionProtectRule { condition = new UnconditionalCondition() }.GenderScopes)}", "Both,Adult,Young | Any,Male,Female");

// Specs/special-rules.md, «Условие по качеству гибрида» (ASM-0149): the hybrid quality does not depend on the animal's age or sex —
// the condition takes every age group and both sexes, and the rules of both lists follow it.
Check("scopes | the hybrid quality condition: every age group", ShowAgeGroups(new HybridQualityCondition().AgeScopes), "Both,Adult,Young");
Check("scopes | the hybrid quality condition: every sex", ShowSexes(new HybridQualityCondition().GenderScopes), "Any,Male,Female");
Check("scopes | the rule follows the hybrid quality condition: age", ShowAgeGroups(new ConditionProtectRule { condition = new HybridQualityCondition() }.AgeScopes), "Both,Adult,Young");
Check("scopes | the rule follows the hybrid quality condition: sex", ShowSexes(new ConditionProtectRule { condition = new HybridQualityCondition() }.GenderScopes), "Any,Male,Female");
Check("scopes | the force-cull rule follows it too: age and sex", $"{ShowAgeGroups(new ConditionCullRule { condition = new HybridQualityCondition() }.AgeScopes)} | {ShowSexes(new ConditionCullRule { condition = new HybridQualityCondition() }.GenderScopes)}", "Both,Adult,Young | Any,Male,Female");
Check("scopes | the rule of the priority lists takes every bucket: the question of the bucket is not narrowed", new HybridQualityPriorityRule().IsSuitableFor(RuleBucket.AdultSexless) && new HybridQualityPriorityRule().IsSuitableFor(RuleBucket.YoungFemale) ? "every bucket" : "narrowed", "every bucket");

// A condition that takes no age group and no sex at all is as one that takes every: the menus are not empty and
// nothing is out of range.
Console.WriteLine("a condition that takes no age group and no sex");
var noScope = new NoScope();
Check("no scope | the rule's menus get every group and sex", $"{ShowAgeGroups(new ConditionProtectRule { condition = noScope }.AgeScopes)} | {ShowSexes(new ConditionProtectRule { condition = noScope }.GenderScopes)}", "Both,Adult,Young | Any,Male,Female");
Check("no scope | a new rule is fitted without a fault", Rules([ConditionSpecialRule.For(SpecialListKind.Protect, noScope)], "protect"), "protect bond Both/Any keep=1");
var noScopeCull = new ConditionCullRule { condition = noScope, ageScope = AgeScope.Young, genderScope = GenderScope.Male };
Check("no scope | a rule of it keeps any scope it was given", $"{noScopeCull.FitScope()}: {ShowScope(noScopeCull)}", "False: Young/Male");

// The condition says why its rule has a single age group and a single sex: the tooltip of the greyed buttons.
Check("scope tip | the pregnancy condition says why", $"{pregnancy.ScopeTip == T(ASMKeys.CondPregnantScopeTip)} {new ConditionProtectRule { condition = pregnancy }.ScopeTip == T(ASMKeys.CondPregnantScopeTip)}", "True True");
Check("scope tip | another condition, or no condition, says nothing", $"{new BondCondition().ScopeTip}<{new ConditionCullRule { condition = new BondCondition() }.ScopeTip}>{new ConditionProtectRule().ScopeTip}<", "<><");

Console.WriteLine("a new rule takes the widest age group and sex its condition takes");
Check("new rule | Pregnant, protection", Rules([ConditionSpecialRule.For(SpecialListKind.Protect, pregnancy)], "protect"), "protect Pregnant Adult/Female keep=1");
Check("new rule | Not pregnant, force cull", Rules([ConditionSpecialRule.For(SpecialListKind.ForceCull, notPregnant)], "cull"), "cull Not pregnant Adult/Female");
Check("new rule | another condition takes the widest there are", Rules([ConditionSpecialRule.For(SpecialListKind.Protect, new BondCondition())], "protect"), "protect bond Both/Any keep=1");
Check("new rule | the condition without a trait: any age, Any — the first of its sexes", Rules([ConditionSpecialRule.For(SpecialListKind.Protect, new UnconditionalCondition())], "protect"), $"protect {T(ASMKeys.CondGeneralUnconditional)} Both/Any keep=1");
var anyUnconditional = new ConditionProtectRule { condition = new UnconditionalCondition(), genderScope = GenderScope.Any };
Check("fit scope | the condition without a trait: a rule that came with Any keeps it", $"{anyUnconditional.FitScope()}: {ShowScope(anyUnconditional)}", "False: Both/Any");
var maleUnconditional = new ConditionProtectRule { condition = new UnconditionalCondition(), genderScope = GenderScope.Male };
Check("fit scope | the condition without a trait: the males fit", $"{maleUnconditional.FitScope()}: {ShowScope(maleUnconditional)}", "False: Both/Male");

Console.WriteLine("a rule that got a scope its condition does not take takes the widest one it does");
foreach (var condition in new SpecialListCondition[] { pregnancy, notPregnant })
{
    foreach (var age in ages)
    {
        foreach (var sex in sexes)
        {
            var rule = new ConditionProtectRule { condition = condition, ageScope = age, genderScope = sex };
            var changed = rule.FitScope();

            Check($"fit scope | {NameOf(rule)} × {age} × {sex}", $"{ShowScope(rule)} | changed {changed}", $"Adult/Female | changed {(age != AgeScope.Adult || sex != GenderScope.Female)}");
        }
    }
}

var cull = new ConditionCullRule { condition = pregnancy, ageScope = AgeScope.Both, genderScope = GenderScope.Any };
Check("fit scope | the other list's rule", $"{cull.FitScope()} then {cull.FitScope()}: {ShowScope(cull)}", "True then False: Adult/Female");
var bonded = new ConditionCullRule { condition = new BondCondition(), ageScope = AgeScope.Young, genderScope = GenderScope.Male };
Check("fit scope | another condition keeps any scope", $"{bonded.FitScope()}: {ShowScope(bonded)}", "False: Young/Male");

Console.WriteLine("the scopes a kind without a sex leaves its rules");
Check("scopes | a sexless kind: a condition that takes Any is offered Any alone", ShowSexes(new ConditionProtectRule { condition = new BondCondition() }.GenderScopesFor(sexlessKind)), "Any");
Check("scopes | a sexless kind: a condition that takes no Any keeps its own list", ShowSexes(new ConditionProtectRule { condition = pregnancy }.GenderScopesFor(sexlessKind)), "Female");
Check("scopes | a sexed kind keeps the condition's every sex", ShowSexes(new ConditionProtectRule { condition = new BondCondition() }.GenderScopesFor(sexedKind)), "Any,Male,Female");
Check("scopes | no kind keeps them too", ShowSexes(new ConditionProtectRule { condition = new BondCondition() }.GenderScopesFor(null)), "Any,Male,Female");
Check("scope tip | the pregnancy keeps the tip of its own single sex", new ConditionProtectRule { condition = pregnancy }.ScopeTip == T(ASMKeys.CondPregnantScopeTip), true);
// A kind without a sex has no sex button, so no tip of a disabled one: asked of the source that lays the rows out.
var hasSexControl = typeof(ConditionProtectRule).Assembly.GetType("ASM.ConditionSpecialRulesSource")!.GetMethod("HasSexControl", BindingFlags.NonPublic | BindingFlags.Static)!;
Check("scope tip | a kind without a sex has no sex button to tip — a sexed kind has one", $"{hasSexControl.Invoke(null, [sexlessKind])} {hasSexControl.Invoke(null, [sexedKind])}", "False True");
var maleSexless = new ConditionProtectRule { condition = new BondCondition(), genderScope = GenderScope.Male };
Check("fit scope | a sexless kind: a male rule takes Any", $"{maleSexless.FitScope(sexlessKind)}: {ShowScope(maleSexless)}", "True: Both/Any");
var malePregnant = new ConditionProtectRule { condition = pregnancy, genderScope = GenderScope.Male };
Check("fit scope | a sexless kind: the pregnancy keeps its female sex", $"{malePregnant.FitScope(sexlessKind)}: {ShowScope(malePregnant)}", "True: Adult/Female");

Console.WriteLine("a replaced condition");
var replaced = new ConditionProtectRule { condition = new BondCondition(), ageScope = AgeScope.Young, genderScope = GenderScope.Male, keepCount = 2 };
var taken = replaced.WithConditions([pregnancy]).ToList();
Check("replace | the pregnancy condition takes the only scope it allows", $"{taken.Count} {Rules(taken, "protect")}", "1 protect Pregnant Adult/Female keep=2");
Check("replace | the rule itself is left as it was", Rules([replaced], "protect"), "protect bond Young/Male keep=2");

var split = new ConditionCullRule { condition = new BondCondition(), ageScope = AgeScope.Young, genderScope = GenderScope.Male };
Check("replace | several conditions: each keeps the rule's scope, fitted to its own", Rules(split.WithConditions([pregnancy, new BondCondition(), notPregnant]), "protect"), "protect Pregnant Adult/Female, protect bond Young/Male, protect Not pregnant Adult/Female");
var replacedSexless = new ConditionProtectRule { condition = new BondCondition(), ageScope = AgeScope.Young, genderScope = GenderScope.Male, keepCount = 2 };
var takenSexless = replacedSexless.WithConditions([new BondCondition(), pregnancy], sexlessKind).ToList();
Check("replace | for a sexless kind the copy takes Any where its condition can", Rules(takenSexless, "protect"), "protect bond Young/Any keep=2, protect Pregnant Adult/Female keep=2");
Check("replace | the sexless rule itself is left as it was", Rules([replacedSexless], "protect"), "protect bond Young/Male keep=2");

Console.WriteLine("a save");
var current = "<keepTraits><li Class=\"ASM.ConditionProtectRule\"><condition Class=\"ASM.PregnancyCondition\"><has>False</has></condition><ageScope>Young</ageScope><genderScope>Male</genderScope><keepCount>3</keepCount></li><li Class=\"ASM.ConditionProtectRule\"><condition Class=\"ASM.PregnancyCondition\"><has>True</has></condition><ageScope>Both</ageScope><genderScope>Any</genderScope><keepCount>5</keepCount></li><li Class=\"ASM.ConditionProtectRule\"><condition Class=\"ASM.BondCondition\"><has>True</has></condition><ageScope>Young</ageScope><genderScope>Male</genderScope><keepCount>1</keepCount></li></keepTraits><forceCullTraits><li Class=\"ASM.ConditionCullRule\"><condition Class=\"ASM.PregnancyCondition\"><has>True</has></condition><ageScope>Young</ageScope><genderScope>Female</genderScope></li></forceCullTraits>";
const string expected = "protect Not pregnant Adult/Female keep=3, protect Pregnant Adult/Female keep=5, protect bond Young/Male keep=1 || cull Pregnant Adult/Female";
Check("save | a rule read with a scope its condition does not take; another keeps its", RulesOf(Load(current)), expected);

// A save of another build names a condition by a class this one does not have as a condition: such a rule is dropped
// with an error in the log, the rules around it stay.
Console.WriteLine("a save of another build");
var oneUnknown = current.Replace("ASM.BondCondition", "ASM.BondPriorityRule");
Log.Errors.Clear();
Check("another build | the rule whose condition did not read is dropped, the rest stay", RulesOf(Load(oneUnknown)), "protect Not pregnant Adult/Female keep=3, protect Pregnant Adult/Female keep=5 || cull Pregnant Adult/Female");
Check("another build | an error is in the log", Log.Errors.Count > 0, true);
Log.Errors.Clear();
Check("another build | written back, nothing names the other build's class", ScribeTree.Save(Load(oneUnknown).ExposeData).OuterXml.Contains("PriorityRule"), false);
Check("another build | when no condition reads, no rule stays", RulesOf(Load(current.Replace("ASM.PregnancyCondition", "ASM.PregnancyPriorityRule").Replace("ASM.BondCondition", "ASM.BondPriorityRule"))), " || ");
Log.Errors.Clear();

// A save of a game that had a def this one does not — a mod switched off — leaves its condition without the def: the
// rule is dropped the same way.
var noDef = current.Replace("<condition Class=\"ASM.BondCondition\"><has>True</has></condition>", "<condition Class=\"ASM.DiseaseCondition\"><has>True</has><disease>Gone</disease></condition>");
Check("a def that is gone | the rule whose condition lost its def is dropped, the rest stay", RulesOf(Load(noDef)), "protect Not pregnant Adult/Female keep=3, protect Pregnant Adult/Female keep=5 || cull Pregnant Adult/Female");

Console.WriteLine("presets");
var setOfList = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
setOfList.FromPreset(new SpecialListPreset
{
    List = SpecialListKind.Protect,
    Rules = [new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = true }, AgeScope = AgeScope.Both, GenderScope = GenderScope.Male, KeepCount = 4 }],
});
Check("list preset | a rule with a scope its condition does not take", Rules(setOfList.rules, "protect"), "protect Pregnant Adult/Female keep=4");

var kind = new KindSettings();
kind.FromPreset(new KindPreset
{
    ProtectRules = [new ConditionProtectRulePreset { Condition = new PregnancyConditionPreset { Has = false }, AgeScope = AgeScope.Young, GenderScope = GenderScope.Any, KeepCount = 2 }],
    ForceCullRules = [new ConditionCullRulePreset { Condition = new PregnancyConditionPreset { Has = true }, AgeScope = AgeScope.Adult, GenderScope = GenderScope.Male }],
});
Check("kind preset | both lists", RulesOf(kind.specialRules), "protect Not pregnant Adult/Female keep=2 || cull Pregnant Adult/Female");

var setSexless = new SpecialRulesSet<IProtectRule>(SpecialListKind.Protect);
setSexless.FromPreset(new SpecialListPreset
{
    List = SpecialListKind.Protect,
    Rules = [new ConditionProtectRulePreset { Condition = new BondConditionPreset { Has = true }, AgeScope = AgeScope.Both, GenderScope = GenderScope.Female, KeepCount = 1 }],
}, sexlessKind);
Check("list preset | a sexless kind fits the rule to Any", Rules(setSexless.rules, "protect"), "protect bond Both/Any keep=1");

var kindSexless = new KindSettings();
kindSexless.FromPreset(new KindPreset
{
    ProtectRules = [new ConditionProtectRulePreset { Condition = new BondConditionPreset { Has = true }, AgeScope = AgeScope.Both, GenderScope = GenderScope.Male, KeepCount = 2 }],
}, sexlessKind);
Check("kind preset | a sexless kind fits the rule to Any", RulesOf(kindSexless.specialRules), "protect bond Both/Any keep=2 || ");

// A rule whose scope changed is named in the log (SpecialRulesSet<T>.FitScopes): from here on it may take animals it did not.
Log.Messages.Clear();
var setLogged = new SpecialRulesSet<ISpecialRule>(SpecialListKind.ForceCull);
var cullMale = new ConditionCullRule { condition = new BondCondition(), ageScope = AgeScope.Adult, genderScope = GenderScope.Male };
var cullKept = new ConditionCullRule { condition = new BondCondition(), ageScope = AgeScope.Adult, genderScope = GenderScope.Any };
setLogged.rules.AddRange([cullMale, cullKept]);
setLogged.FitScopes(sexlessKind);
Check("the log | a rule that changed its scope is named once — with the kind, the list and both scopes", Log.Messages.Count, 1);
Check("the log | the line", Log.Messages[0], "[ASM] Lumen, ForceCull rule \"ASM.CondBondHas\": age group Adult -> Adult, sex Male -> Any — the ones its condition takes for the kind's animals.");
setLogged.FitScopes(sexlessKind);
Check("the log | a rule that keeps its scope is silent", Log.Messages.Count, 1);

Console.WriteLine($"{checks} checks, {failures} failures");

if (failures > 0)
{
    return 1;
}

return 0;

// A condition of the harness alone: it takes no age group and no sex at all.
sealed class NoScope : SpecialListCondition
{
    public override string Label => "no scope";

    public override IReadOnlyList<AgeScope> AgeScopes => [];

    public override IReadOnlyList<GenderScope> GenderScopes => [];

    public override bool Matches(Pawn? pawn) => true;

    public override SpecialListCondition Clone() => new NoScope();

    public override SpecialListConditionPreset ToPreset() => throw new NotSupportedException();

    public override void ExposeData()
    {
    }
}

// The mod's comp by its full name: the reader of the hybrid quality tells a comp by GeneticRim.CompHybrid alone, so this class
// of the harness stands in for the mod's one on a kind of the harness.
namespace GeneticRim
{
    public class CompHybrid : Verse.ThingComp
    {
        public RimWorld.QualityCategory quality;
    }
}
