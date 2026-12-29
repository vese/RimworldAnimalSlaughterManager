// The rule of an Animal Genetics genetic trait on the real mod and integration assemblies outside the game: the add-rule
// menu, the row's answers (label, direction, threshold field, matching), loading without the mod, the save and
// the preset forms and the validation group — by the names of the rules of the specs.
// The process runs its part with Animal Genetics off, then starts itself with «ag-on»: the registration class
// runs its static constructor once per process, as it does in the game.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AgStub=...] [-- ag-on]
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using AnimalGenetics;
using AnimalGenetics.HarmonyPatches;
using ASM;
using RimWorld;
using Verse;

bool agOn = args.Contains("ag-on");

// The vanilla stats the mod makes genetic traits of; the mod's own stats exist with the mod alone.
StatDefOf.MoveSpeed = GenDefDatabase.Register(new StatDef { defName = "MoveSpeed", label = "move speed" });
StatDefOf.CarryingCapacity = GenDefDatabase.Register(new StatDef { defName = "CarryingCapacity", label = "carrying capacity" });
StatDefOf.MeatAmount = GenDefDatabase.Register(new StatDef { defName = "MeatAmount", label = "meat amount" });
StatDefOf.LeatherAmount = GenDefDatabase.Register(new StatDef { defName = "LeatherAmount", label = "leather amount" });
StatDefOf.Wildness = GenDefDatabase.Register(new StatDef { defName = "Wildness", label = "wildness" });

if (agOn)
{
    GenDefDatabase.Register(AnimalGenetics.AnimalGenetics.Health);
    GenDefDatabase.Register(AnimalGenetics.AnimalGenetics.Damage);
    GenDefDatabase.Register(AnimalGenetics.AnimalGenetics.GatherYield);

    Constants.Labels[AnimalGenetics.AnimalGenetics.Health] = "Health";
    Constants.Labels[AnimalGenetics.AnimalGenetics.Damage] = "Damage";
    Constants.Labels[StatDefOf.MoveSpeed] = "Speed";
    Constants.Labels[StatDefOf.CarryingCapacity] = "Capacity";
    Constants.Labels[StatDefOf.MeatAmount] = "Meat";
    Constants.Labels[StatDefOf.LeatherAmount] = "Leather";
    Constants.Labels[StatDefOf.Wildness] = "Wildness";
    Constants.Labels[AnimalGenetics.AnimalGenetics.GatherYield] = "Resource-yield";

    ModsConfig.Active.Add(AgApi.PackageId);
}

Constants.Rebuild();

// A kind the mod gathers from and one it does not: the yield genetic trait goes to the first alone.
var milkable = new ThingDef { defName = "MilkableKind" };
milkable.comps.Add(new CompProperties { compClass = typeof(MilkableStub) });
var plain = new ThingDef { defName = "PlainKind" };
AnimalGeneticsAssemblyLoader.GatherableTypes.AddRange([typeof(MilkableStub), typeof(ShearableStub)]);

var checks = 0;
var failures = 0;

void Check(string rule, string name, bool ok, string fact = "")
{
    checks++;

    if (!ok)
    {
        failures++;
    }

    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {rule}: {name}{(ok ? "" : " — " + fact)}");
}

GeneticTraitPriorityRule MakeBelow(StatDef geneticTrait, int percent = 100) => new() { geneticTrait = geneticTrait, threshold = percent / 100f };

GeneticTraitPriorityRule MakeAbove(StatDef geneticTrait, int percent = 100) => new() { geneticTrait = geneticTrait, above = true, threshold = percent / 100f };

Pawn PawnWith(params (StatDef geneticTrait, float value)[] geneticTraits)
{
    var pawn = new Pawn();

    foreach (var (geneticTrait, value) in geneticTraits)
    {
        Genes.SetGene(pawn, geneticTrait, value);
    }

    return pawn;
}

// The rules — one bucket of a fresh list, top first — through the whole validation: how many rows carry a problem.
int CountProblems(params BasePriorityRule[] rules)
{
    var settings = new KindPrioritySettings();

    foreach (var rule in rules)
    {
        settings.Add(RuleBucket.AdultMale, rule);
    }

    return settings.Validate(RuleBucket.AdultMale).Count(problems => problems is not null);
}

void Set(string rule, string name, int expected, params BasePriorityRule[] rules) =>
    Check(rule, name, CountProblems(rules) == expected, $"{CountProblems(rules)} problem(s), expected {expected}");

if (!agOn)
{
    Console.WriteLine("--- Animal Genetics off");

    // Specs/integrations.md, «Спека 4»
    var offSettings = new KindPrioritySettings();
    offSettings.FromPreset([
        new PriorityGeneticTraitRulePreset { GeneticTrait = "Health" },
        new PriorityGeneticTraitRulePreset { GeneticTrait = "GatherYield" },
        new PriorityGeneticTraitRulePreset { GeneticTrait = "MoveSpeed" },
        new PriorityGeneticTraitRulePreset { GeneticTrait = "Wildness" },
    ], RuleBucket.AdultMale);
    var kept = offSettings.Get(RuleBucket.AdultMale);
    const string off = "Правила по генетическим чертам без Animal Genetics";
    Check(off, "a preset leaves out the rules by the mod's own stats, the ones by vanilla stats stay",
        kept.Count == 2 && kept.All(rule => rule is GeneticTraitPriorityRule { geneticTrait: not null }), $"{kept.Count} rule(s)");
    Check(off, "a rule by a stat of the mod does not resolve without it", new GeneticTraitPriorityRule(new PriorityGeneticTraitRulePreset { GeneticTrait = "Health" }).HasNullDef);

    var animal = PawnWith((StatDefOf.MoveSpeed, 0.5f), (StatDefOf.Wildness, 0.1f));
    Check(off, "a rule by a vanilla stat matches no animal without the mod",
        kept.All(rule => !rule.Matches(animal) && !rule.Matches(PawnWith()) && !rule.Matches(null)));
    Check("Генетическая черта без данных", "the row of a rule without genetic trait data carries the notice", kept.All(rule => rule.GetKindWarning(null) != null));

    // Specs/integrations.md, «Регистрация»: the game runs the static constructor of the registration class.
    RuntimeHelpers.RunClassConstructor(typeof(AnimalGeneticsRegistration).TypeHandle);
    Check("Выключенный мод", "the converter of the file form registers without the mod, the options source does not",
        RuleConverters.FileTypes().Contains(typeof(V2PriorityGeneticTraitRulePreset)) && !ServiceRegistry.GetServices<IRuleOptionsSource>().OfType<GeneticTraitRuleOptionsSource>().Any());

    var offOptions = new List<FloatMenuOption>();
    new GeneticTraitRuleOptionsSource().AddRuleOptions(offOptions, RuleBucket.AdultMale, milkable, _ => { });
    Check("Пункт «Генетическая черта...» меню добавления", "without the mod the source offers no «Genetic trait...» item", offOptions.Count == 0);

    // The mod's part runs in a fresh process: the static constructor runs once.
    using var child = Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { Arguments = "ag-on", UseShellExecute = false })!;
    child.WaitForExit();
    return failures + child.ExitCode;
}

Console.WriteLine("--- Animal Genetics on");

// Specs/integrations.md, «Регистрация»
RuntimeHelpers.RunClassConstructor(typeof(AnimalGeneticsRegistration).TypeHandle);
Check("Регистрация", "with the mod active the options source of the genetic trait rule is registered",
    ServiceRegistry.GetServices<IRuleOptionsSource>().OfType<GeneticTraitRuleOptionsSource>().Count() == 1);

// Specs/kind-settings.md, «Пункт «Генетическая черта...» меню добавления»
const string menu = "Пункт «Генетическая черта...» меню добавления";
var geneticTraits = Constants.AffectedStats;
Check("Def'ы интеграции", "the genetic traits are the mod's list, in its order — the yield genetic trait last",
    AgApi.GetGeneticTraits().SequenceEqual(geneticTraits) && geneticTraits[^1] == AnimalGenetics.AnimalGenetics.GatherYield && geneticTraits.Count == 8,
    $"{string.Join(", ", geneticTraits.Select(g => g.defName))}");
Check(menu, "a genetic trait is named as the mod names it", AgApi.GetGeneticTraitLabel(StatDefOf.MeatAmount) == "Meat", AgApi.GetGeneticTraitLabel(StatDefOf.MeatAmount));

var settings = new KindPrioritySettings();
settings.OpenAddRuleMenu(RuleBucket.AdultMale, milkable);
var addMenu = Find.WindowStack.Windows.OfType<FloatMenu>().Last();
Check(menu, "the add-rule menu of a list has the «Genetic trait...» item", addMenu.Options.Any(option => option.Label == ASMKeys.CondAddGeneticTrait));

var options = new List<FloatMenuOption>();
var added = new List<BasePriorityRule>();
new GeneticTraitRuleOptionsSource().AddRuleOptions(options, RuleBucket.AdultMale, milkable, added.Add);
options.Single().action();
var geneticTraitMenu = Find.WindowStack.Windows.OfType<FloatMenu>().Last();
Check(menu, "the submenu offers every genetic trait of the mod, in its order, each named as the mod names it — without the direction and the threshold",
    geneticTraitMenu.Options.Select(option => option.Label).SequenceEqual(geneticTraits.Select(geneticTrait => AgApi.GetGeneticTraitLabel(geneticTrait))), $"{geneticTraitMenu.Options.Count} option(s)");
geneticTraitMenu.Options[5].action();
Check(menu, "a chosen genetic trait adds the rule «below 100 %» of that genetic trait",
    added.Count == 1 && added[0] is GeneticTraitPriorityRule { above: false, geneticTrait: not null } && ReferenceEquals(((GeneticTraitPriorityRule)added[0]).geneticTrait, geneticTraits[5]) && ((GeneticTraitPriorityRule)added[0]).threshold == 1f);

options = new List<FloatMenuOption>();
new GeneticTraitRuleOptionsSource().AddRuleOptions(options, RuleBucket.AdultMale, plain, added.Add);
options.Single().action();
var plainMenu = Find.WindowStack.Windows.OfType<FloatMenu>().Last();
Check(menu, "a kind with nothing to gather is not offered the yield genetic trait",
    plainMenu.Options.Count == geneticTraits.Count - 1 && plainMenu.Options.All(option => option.Label != AgApi.GetGeneticTraitLabel(AnimalGenetics.AnimalGenetics.GatherYield)),
    $"{plainMenu.Options.Count} option(s)");
options.Clear();
new GeneticTraitRuleOptionsSource().AddRuleOptions(options, RuleBucket.AdultMale, null, added.Add);
options.Single().action();
Check(menu, "without a kind every genetic trait is offered", Find.WindowStack.Windows.OfType<FloatMenu>().Last().Options.Count == geneticTraits.Count);

// Specs/kind-settings.md, «Строка правила по генетической черте»
const string row = "Строка правила по генетической черте";
var rule = MakeBelow(StatDefOf.MeatAmount);
Check(row, "a new rule is «below 100 %»", !rule.above && rule.threshold == 1f && rule.Label == ASMKeys.CondGeneticTraitBelow + "[Meat, 100]", rule.Label);
rule.ChangeVariant();
Check(row, "a click on the label switches the direction", rule.above && rule.Label == ASMKeys.CondGeneticTraitAbove + "[Meat, 100]", rule.Label);
rule.ChangeVariant();
var low = PawnWith((StatDefOf.MeatAmount, 0.99f));
var high = PawnWith((StatDefOf.MeatAmount, 1.01f));
var norm = PawnWith();
Check(row, "«below 100 %» takes the animal under the norm and only it",
    rule.Matches(low) && !rule.Matches(high) && !rule.Matches(norm) && !rule.Matches(null));
Check(row, "«above 100 %» takes the animal over the norm and only it",
    MakeAbove(StatDefOf.MeatAmount).Matches(high) && !MakeAbove(StatDefOf.MeatAmount).Matches(low) && !MakeAbove(StatDefOf.MeatAmount).Matches(norm));
var just = PawnWith((StatDefOf.MeatAmount, 0.95f));
Check(row, "a value exactly at the threshold is neither below nor above it",
    !MakeBelow(StatDefOf.MeatAmount, 95).Matches(just) && !MakeAbove(StatDefOf.MeatAmount, 95).Matches(just));
Check(row, "the threshold of the field: a whole number of percents within 0–200 is taken",
    rule.ApplyThresholdText("150") && !rule.above && rule.threshold == 1.5f && rule.GetThresholdPercent() == 150 && rule.Label == ASMKeys.CondGeneticTraitBelow + "[Meat, 150]"
    && rule.ApplyThresholdText("0") && rule.threshold == 0f && rule.ApplyThresholdText("200") && rule.threshold == 2f);
Check(row, "a number beyond the bounds of the field is the nearest bound, at once: «25» is not touched, «201» and «2000» give 200",
    rule.ApplyThresholdText("25") && rule.threshold == 0.25f && rule.ApplyThresholdText("201") && rule.threshold == 2f
    && rule.ApplyThresholdText("25") && rule.ApplyThresholdText("2000") && rule.threshold == 2f);
Check(row, "an emptied field is 0 at once — the label names 0 %",
    rule.ApplyThresholdText("") && rule.threshold == 0f && rule.GetThresholdPercent() == 0 && rule.Label == ASMKeys.CondGeneticTraitBelow + "[Meat, 0]");
Check(row, "the zeros in front count for nothing: «05» is 5, «00» is 0, «00000000005» is 5",
    rule.ApplyThresholdText("05") && rule.threshold == 0.05f && rule.ApplyThresholdText("00") && rule.threshold == 0f
    && rule.ApplyThresholdText("00000000005") && rule.threshold == 0.05f);
Check(row, "a sign, a letter and a space are not taken — the threshold stays",
    !rule.ApplyThresholdText("-5") && !rule.ApplyThresholdText("abc") && !rule.ApplyThresholdText(" 50") && !rule.ApplyThresholdText("5 ") && rule.threshold == 0.05f);
Check(row, "the current value is not a change — «200» at 200 and an emptied field at 0 included",
    rule.ApplyThresholdText("200") && !rule.ApplyThresholdText("200") && rule.ApplyThresholdText("") && !rule.ApplyThresholdText("") && rule.threshold == 0f);
Check(row, "a number too long for the field is beyond it: «99999999999» gives 200",
    rule.ApplyThresholdText("99999999999") && rule.threshold == 2f);
Check(row, "the arrows and keys of the field: one step up from 100 gives 101, one step down gives 99",
    rule.ApplyThresholdText("100") && rule.ApplyThresholdStep(1) && rule.GetThresholdPercent() == 101 && rule.threshold == 1.01f && rule.Label == ASMKeys.CondGeneticTraitBelow + "[Meat, 101]"
    && rule.ApplyThresholdStep(-1) && rule.GetThresholdPercent() == 100 && rule.ApplyThresholdStep(-1) && rule.GetThresholdPercent() == 99 && rule.Label == ASMKeys.CondGeneticTraitBelow + "[Meat, 99]");
Check(row, "at the bounds the step changes nothing and crosses no bound: «up» at 200 and «down» at 0 are no change — the label names the bound",
    rule.ApplyThresholdText("200") && !rule.ApplyThresholdStep(1) && rule.GetThresholdPercent() == 200 && rule.threshold == 2f && rule.Label == ASMKeys.CondGeneticTraitBelow + "[Meat, 200]"
    && rule.ApplyThresholdText("0") && !rule.ApplyThresholdStep(-1) && rule.GetThresholdPercent() == 0 && rule.threshold == 0f && rule.Label == ASMKeys.CondGeneticTraitBelow + "[Meat, 0]");
Check(row, "the rule of the threshold is asked of the animal: «above 200 %» takes none of the norm",
    !MakeAbove(StatDefOf.MeatAmount, 200).Matches(high) && !MakeAbove(StatDefOf.MeatAmount, 200).Matches(PawnWith((StatDefOf.MeatAmount, 2f))) && MakeBelow(StatDefOf.MeatAmount, 0).Matches(PawnWith((StatDefOf.MeatAmount, float.MinValue))));
Check(row, "a value that is not a number matches no rule", !rule.Matches(PawnWith((StatDefOf.MeatAmount, float.NaN))) && !MakeBelow(StatDefOf.MeatAmount, 0).Matches(PawnWith((StatDefOf.MeatAmount, float.NaN))));
Check(row, "an infinite value of a foreign save matches no rule either, in neither direction",
    !MakeAbove(StatDefOf.MeatAmount, 0).Matches(PawnWith((StatDefOf.MeatAmount, float.PositiveInfinity))) && !MakeBelow(StatDefOf.MeatAmount, 200).Matches(PawnWith((StatDefOf.MeatAmount, float.NegativeInfinity)))
    && !MakeBelow(StatDefOf.MeatAmount, 100).Matches(PawnWith((StatDefOf.MeatAmount, float.PositiveInfinity))) && !MakeAbove(StatDefOf.MeatAmount, 100).Matches(PawnWith((StatDefOf.MeatAmount, float.NegativeInfinity))));

// Specs/kind-settings.md, «Генетическая черта без данных»
const string noData = "Генетическая черта без данных";
var wildAnimal = PawnWith((StatDefOf.Wildness, 0.5f));
var wildRule = MakeBelow(StatDefOf.Wildness);
Check(noData, "the wildness with the mod's setting on is a genetic trait like the others", wildRule.Matches(wildAnimal) && wildRule.GetKindWarning(null) == null);
Constants.WildnessMode = false;
Constants.Rebuild();
Check(noData, "with the mod's wildness setting off the genetic trait is not counted: the rule stays and matches no animal",
    wildRule.Matches(wildAnimal) == false && wildRule.Matches(null) == false && MakeAbove(StatDefOf.Wildness, 0).Matches(wildAnimal) == false);
Check(noData, "the row of such a rule carries the notice, the other genetic traits do not", wildRule.GetKindWarning(null) != null && rule.GetKindWarning(null) == null);
Check(menu, "the wildness out of the mod's genetic traits is out of the submenu too", !AgApi.GetGeneticTraits().Contains(StatDefOf.Wildness) && AgApi.GetGeneticTraits().Count == 7);
Constants.WildnessMode = true;
Constants.Rebuild();

var yieldRule = MakeBelow(AnimalGenetics.AnimalGenetics.GatherYield);
Check(noData, "the yield genetic trait of a kind with nothing to gather: the row carries the notice, of a gatherable kind it does not",
    yieldRule.GetKindWarning(plain) != null && yieldRule.GetKindWarning(milkable) == null);

// Specs/kind-settings.md, «Копирование списка»
var copy = MakeAbove(StatDefOf.MeatAmount, 150).Clone();
Check("Копирование списка", "a copy of a genetic trait rule keeps its genetic trait, direction and threshold and is another rule",
    copy is GeneticTraitPriorityRule { above: true, geneticTrait: not null } && ((GeneticTraitPriorityRule)copy).threshold == 1.5f);
settings = new KindPrioritySettings();
settings.Paste(RuleBucket.AdultMale, [MakeAbove(StatDefOf.MeatAmount, 150)], plain);
Check("Копирование списка", "a paste into a list of a plain kind brings the copy whole",
    settings.Get(RuleBucket.AdultMale) is [GeneticTraitPriorityRule { above: true, geneticTrait: not null, threshold: 1.5f }]);
settings.Paste(RuleBucket.AdultMale, [MakeBelow(AnimalGenetics.AnimalGenetics.GatherYield), MakeBelow(StatDefOf.MeatAmount)], plain);
Check("Копирование списка", "a paste leaves out the yield rule for a kind with nothing to gather and keeps the rest",
    settings.Get(RuleBucket.AdultMale).Count == 1 && settings.Get(RuleBucket.AdultMale)[0].Matches(PawnWith((StatDefOf.MeatAmount, 0.5f))));

// Specs/integrations.md, «Поле правила в строке»
Check("Поле правила в строке", "a genetic trait rule asks for a field of its own, a rule of another kind does not",
    rule.GetRowFieldWidth() > 0f && new PregnancyPriorityRule().GetRowFieldWidth() == 0f);
Check("Поле правила в строке", "the shared field helper within other bounds: an empty text and «0» are the lowest bound, «11» the top one, a sign is not taken",
    NumericFieldHelper.TryTakeText("", 5, 10, out var v) && v == 5 && NumericFieldHelper.TryTakeText("0", 5, 10, out v) && v == 5
    && NumericFieldHelper.TryTakeText("11", 5, 10, out v) && v == 10 && !NumericFieldHelper.TryTakeText("-1", 5, 10, out _));
Check("Поле правила в строке", "the rule asks for the width of the text and both arrows — 40 and two 16 px arrows with 4 px gaps, 80 in all",
    rule.GetRowFieldWidth() == GeneticTraitPriorityRule.RowFieldWidth && GeneticTraitPriorityRule.RowFieldWidth == 40f + NumericFieldHelper.ArrowGap + NumericFieldHelper.ArrowSize + NumericFieldHelper.ArrowGap + NumericFieldHelper.ArrowSize
    && GeneticTraitPriorityRule.RowFieldWidth == 80f && NumericFieldHelper.ArrowSize == 16f && NumericFieldHelper.ArrowGap == 4f, GeneticTraitPriorityRule.RowFieldWidth.ToString());
Check("Поле правила в строке", "the shared field's step within other bounds (5–10): a step inside is taken, a step beyond a bound is the bound, a value out of the bounds is brought to the nearest one",
    NumericFieldHelper.Step(10, 1, 5, 10) == 10 && NumericFieldHelper.Step(11, 1, 5, 10) == 10 && NumericFieldHelper.Step(5, -1, 5, 10) == 5 && NumericFieldHelper.Step(4, -1, 5, 10) == 5
    && NumericFieldHelper.Step(7, 1, 5, 10) == 8 && NumericFieldHelper.Step(7, -1, 5, 10) == 6);

// Specs/presets.md, «Правило по генетической черте в пресете»
const string preset = "Правило по генетической черте в пресете";
var converter = new V2PriorityGeneticTraitRuleConverter();
var file = (V2PriorityGeneticTraitRulePreset)converter.ToFile(new PriorityGeneticTraitRulePreset { Above = true, Threshold = 1.5f, GeneticTrait = "MeatAmount" });
var dto = (PriorityGeneticTraitRulePreset)converter.ToModel(file);
Check(preset, "the converter takes the rule to the file model and back: genetic trait, direction, threshold",
    file.Above && file.Threshold == 1.5f && file.GeneticTrait == "MeatAmount" && dto.Above && dto.Threshold == 1.5f && dto.GeneticTrait == "MeatAmount");
Check(preset, "the file type of the rule is «GeneticTrait»",
    ((XmlTypeAttribute?)Attribute.GetCustomAttribute(typeof(V2PriorityGeneticTraitRulePreset), typeof(XmlTypeAttribute)))?.TypeName == "GeneticTrait");
var fileText = PresetSerializer.SerializeContent(new V2PriorityListPreset { Rules = [file] });
Check(preset, "the written file names the genetic trait by its own names — the file type and the element — and carries none of the former name «gene»",
    fileText.Contains("GeneticTrait") && !HasGeneName(fileText), fileText);
dto = (PriorityGeneticTraitRulePreset)converter.ToModel(new V2PriorityGeneticTraitRulePreset { GeneticTrait = "MeatAmount" });
Check(preset, "a file without the threshold gives the norm", dto.Threshold == 1f && ((GeneticTraitPriorityRule)dto.ToSetting()).threshold == 1f);
Check(preset, "a threshold beyond the bounds of the field is brought to the nearest one, one that is not a number — to the norm",
    new GeneticTraitPriorityRule(new PriorityGeneticTraitRulePreset { Threshold = 5f, GeneticTrait = "MeatAmount" }).threshold == 2f
    && new GeneticTraitPriorityRule(new PriorityGeneticTraitRulePreset { Threshold = float.NaN, GeneticTrait = "MeatAmount" }).threshold == 1f);

// Specs/presets.md, «Отсутствующие def'ы», «Правило, которого виду не бывает»: KindPrioritySettings.FromPreset
List<string> GetPresetGenes(ThingDef? kind)
{
    var target = new KindPrioritySettings();
    target.FromPreset([
        new PriorityGeneticTraitRulePreset { GeneticTrait = "Health" },
        new PriorityGeneticTraitRulePreset { GeneticTrait = "NoSuchStat" },
        new PriorityGeneticTraitRulePreset { GeneticTrait = "GatherYield" },
        new PriorityGeneticTraitRulePreset { GeneticTrait = "MeatAmount", Threshold = 9f },
    ], RuleBucket.AdultMale, kind);

    return [.. target.Get(RuleBucket.AdultMale).Select(entry => ((GeneticTraitPriorityRule)entry).geneticTrait!.defName)];
}

Check("Отсутствующие def'ы", "a preset leaves out the rule whose stat nothing answers and keeps the order of the rest",
    GetPresetGenes(plain).SequenceEqual(["Health", "MeatAmount"]), string.Join(", ", GetPresetGenes(plain)));
Check("Правило, которого виду не бывает", "the yield rule comes to a gatherable kind and to a list without a kind, not to a kind with nothing to gather",
    GetPresetGenes(milkable).SequenceEqual(["Health", "GatherYield", "MeatAmount"]) && GetPresetGenes(null).Count == 3,
    string.Join(", ", GetPresetGenes(milkable)));

// Specs/save-compatibility.md, «Правило по генетической черте»
const string save = "Правило по генетической черте";
var toSave = MakeAbove(StatDefOf.MeatAmount, 200);
var saved = Scribe_Values.Save(() => toSave.ExposeData());
var savedGeneticTrait = saved["geneticTrait"] is string name ? name : (saved["geneticTrait"] as Def)?.defName;
Check(save, "the rule is written with its direction, threshold and genetic trait",
    Equals(saved["above"], true) && Equals(saved["threshold"], 2f) && savedGeneticTrait == "MeatAmount", $"{savedGeneticTrait}");
Check(save, "the written rule names the genetic trait by its own field label and carries none of the former name «gene»",
    saved.ContainsKey("geneticTrait") && !saved.Keys.Any(HasGeneName), string.Join(", ", saved.Keys));

// The former name of the genetic trait — «gene» — in a written save or file: alone as a word (the file type, the element,
// the field label) or at the head of a class name (ASM.GenePriorityRule).
static bool HasGeneName(string text) => System.Text.RegularExpressions.Regex.IsMatch(text, @"(?<![A-Za-z0-9_])[Gg]ene(?![A-Za-z0-9_])|\bGene[A-Z]");
var back = new GeneticTraitPriorityRule();
Scribe_Values.Load(saved, () => back.ExposeData());
Check(save, "the rule is read back the same", back.above && back.threshold == 2f && back.geneticTrait == StatDefOf.MeatAmount);
back = new GeneticTraitPriorityRule();
Scribe_Values.Load(new Dictionary<string, object?> { ["above"] = true, ["threshold"] = 5f, ["geneticTrait"] = "MeatAmount" }, () => back.ExposeData());
Scribe.mode = LoadSaveMode.PostLoadInit;
back.ExposeData();
Scribe.mode = LoadSaveMode.Inactive;
Check(save, "a threshold beyond the bounds of the field is brought to the nearest one after reading", back.above && back.threshold == 2f);
back = new GeneticTraitPriorityRule();
Scribe_Values.Load(new Dictionary<string, object?> { ["geneticTrait"] = "MeatAmount" }, () => back.ExposeData());
Check(save, "a save without the direction and the threshold gives «below 100 %»", !back.above && back.threshold == 1f);
back = new GeneticTraitPriorityRule();
Scribe_Values.Load(new Dictionary<string, object?> { ["geneticTrait"] = "NoSuchStat" }, () => back.ExposeData());
Check(save, "a save by a stat nothing answers gives a rule to prune", back.HasNullDef);

// Specs/validation-rules.md, «Спека 11»
Console.WriteLine("--- the validation group of the genetic traits");
var meat = StatDefOf.MeatAmount;
var speed = StatDefOf.MoveSpeed;
Set("Дубликат", "the same genetic trait, direction and threshold twice: both are duplicates", 2, MakeBelow(meat, 90), MakeBelow(meat, 90));
Set("Дубликат", "another threshold or the other direction is no duplicate", 0, MakeBelow(meat, 80), MakeAbove(meat, 90), MakeBelow(meat, 85));
Set("Избыточность по порогу", "«below 80 %» above «below 90 %»: the lower one takes 80–90 % itself — not redundant", 0, MakeBelow(meat, 80), MakeBelow(meat, 90));
Set("Избыточность по порогу", "«below 90 %» above «below 80 %»: the lower one is redundant", 1, MakeBelow(meat, 90), MakeBelow(meat, 80));
Set("Избыточность по порогу", "«above 120 %» above «above 110 %»: the lower one takes 110–120 % itself — not redundant", 0, MakeAbove(meat, 120), MakeAbove(meat, 110));
Set("Избыточность по порогу", "«above 110 %» above «above 120 %»: the lower one is redundant", 1, MakeAbove(meat, 110), MakeAbove(meat, 120));
Set("Избыточность по порогу", "the other direction above: nothing is redundant", 0, MakeBelow(meat, 100), MakeAbove(meat, 100));
Set("Исчерпание генетической черты", "«below 100 %» and «above 99 %»: the second exhausts the genetic trait", 1, MakeBelow(meat, 100), MakeAbove(meat, 99));
Set("Исчерпание генетической черты", "«above 99 %» and «below 100 %»: the second exhausts the genetic trait", 1, MakeAbove(meat, 99), MakeBelow(meat, 100));
Set("Исчерпание генетической черты", "«below 99 %» and «above 100 %»: a value between them is taken by neither", 0, MakeBelow(meat, 99), MakeAbove(meat, 100));
Set("Исчерпание генетической черты", "the same threshold both ways: the value at it is taken by neither", 0, MakeBelow(meat, 100), MakeAbove(meat, 100));
Set("Исчерпание генетической черты", "every rule after the exhausted genetic trait is redundant", 2, MakeBelow(meat, 100), MakeAbove(meat, 99), MakeBelow(meat, 95));
Set("Пер-групповость", "a rule of another group in the list changes nothing", 1, new PregnancyPriorityRule { has = true }, MakeBelow(meat, 100), MakeAbove(meat, 99));
Set("Пер-групповость", "a rule of another genetic trait is not touched by the exhausted one", 1, MakeBelow(meat, 100), MakeAbove(meat, 99), MakeBelow(speed, 100));
Set("Правила разных генетических черт", "the thresholds of another genetic trait close nothing", 0, MakeBelow(meat, 80), MakeBelow(speed, 90));
Set("Правила разных генетических черт", "each genetic trait closes by its own rules", 2, MakeBelow(meat, 100), MakeAbove(meat, 99), MakeBelow(speed, 95), MakeBelow(speed, 90));

Console.WriteLine($"{checks} checks, {failures} failures");
return failures;

// The comps the table's gatherable kind is made of: the stand-in of the mod gathers from them.
class MilkableStub
{
}

class ShearableStub
{
}
