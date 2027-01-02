// The answers of ASM.TraitApplicabilityMarks on the real integration assembly outside the game: the rule lists ask
// whether a trait applies to the kind on every redraw of a row, so an answer is kept for a second and asked of ATS
// again after it; the answer is kept by the trait set — the polarity and the inheritability — not by the rule that
// asks. The game's and ATS's assemblies are stand-ins; the trait defs count the asks of ATS's side of the
// question (the core reads the trait's extension on every ask that gets past the exclusions).
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Text;
using AnimalTraitExtension;
using ASM;
using Verse;
using TraitExtension = AnimalTraitExtension.AnimalTraitExtension;

var failures = 0;
var checks = 0;

void Check(string name, bool actual, bool expected)
{
    checks++;

    if (actual != expected)
    {
        failures++;
    }

    Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: {(actual ? "yes" : "no")}{(actual == expected ? "" : $", expected {(expected ? "yes" : "no")}")}");
}

void Count(string name, int actual, int expected)
{
    checks++;

    if (actual != expected)
    {
        failures++;
    }

    Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: asked {actual} time(s){(actual == expected ? "" : $", expected {expected}")}");
}

// The answers outlive their second: the next ask is the first one after it.
void WaitOut() => Thread.Sleep(1200);

// The stand-in's log prints to the console: its error lines are counted on the way out.
var log = new ErrorCounter(Console.Out);
Console.SetOut(log);

LoadedModManager.Mods.Add(new ModContentPack { PackageId = "luved.animaltraits" });
AnimalTraitsModInitializer.Settings = new AnimalTraitsSettings();

// herdLeader is a good trait limited to muffalos; nasty is a bad one with no limit.
var herdLeader = new CountedDef
{
    defName = "AnimalTrait_Leader",
    isBad = false,
    modExtensions = [new TraitExtension { occurOnlyInAnimals = ["Muffalo"] }],
};
var nasty = new CountedDef { defName = "AnimalTrait_Nasty", isBad = true, modExtensions = [new TraitExtension()] };
var cow = new ThingDef { defName = "Cow" };
var muffalo = new ThingDef { defName = "Muffalo" };
DefDatabase<HediffDef>.AllDefsListForReading.AddRange([herdLeader, nasty]);
var leaderKinds = (TraitExtension)herdLeader.modExtensions![0];
var asked = 0;
var badAsked = 0;

Console.WriteLine("the rule's variant changes on the same rule: asked at once");
var cycling = new TraitGeneralPriorityRule { type = TraitType.Positive };
asked = herdLeader.Asks;
badAsked = nasty.Asks;
Check("a good trait × cow", TraitApplicabilityMarks.NamesApplicableTrait(cycling.type, cycling.inheritability, cow), false);
Count("asked", herdLeader.Asks - asked, 1);
cycling.type = TraitType.Negative;
Check("a bad trait × cow, the variant just changed", TraitApplicabilityMarks.NamesApplicableTrait(cycling.type, cycling.inheritability, cow), true);
Count("asked at once", nasty.Asks - badAsked, 1);
Count("…of the other trait only", herdLeader.Asks - asked, 1);
cycling.type = TraitType.Positive;
Check("back to a good trait × cow", TraitApplicabilityMarks.NamesApplicableTrait(cycling.type, cycling.inheritability, cow), false);
Count("the answer of the first variant is still kept", herdLeader.Asks - asked, 1);

Console.WriteLine("the rule's answer: asked once, kept while the second lasts");
WaitOut(); // The first section's answers are kept by their trait sets, not by the rules that asked: wait them out.
var positive = new TraitGeneralPriorityRule { type = TraitType.Positive };
var negative = new TraitGeneralPriorityRule { type = TraitType.Negative };
asked = herdLeader.Asks;
badAsked = nasty.Asks;
Check("a good trait × cow", TraitApplicabilityMarks.NamesApplicableTrait(positive.type, positive.inheritability, cow), false);
Count("after the first ask", herdLeader.Asks - asked, 1);
var sameVariant = new TraitGeneralPriorityRule { type = TraitType.Positive };
var beforeShared = herdLeader.Asks;
Check("another rule of the same variant × cow", TraitApplicabilityMarks.NamesApplicableTrait(sameVariant.type, sameVariant.inheritability, cow), false);
Count("…shares the answer: ATS is not asked", herdLeader.Asks - beforeShared, 0);

for (var i = 0; i < 100; i++)
{
    TraitApplicabilityMarks.NamesApplicableTrait(positive.type, positive.inheritability, cow);
}

Count("after a hundred redraws", herdLeader.Asks - asked, 1);
Check("a bad trait × cow", TraitApplicabilityMarks.NamesApplicableTrait(negative.type, negative.inheritability, cow), true);
Count("its own ask", nasty.Asks - badAsked, 1);
asked = herdLeader.Asks;
Check("a good trait × muffalo", TraitApplicabilityMarks.NamesApplicableTrait(positive.type, positive.inheritability, muffalo), true);
Count("the kind has its own answer", herdLeader.Asks - asked, 1);
asked = herdLeader.Asks;

leaderKinds.occurOnlyInAnimals.Add("Cow");
Check("the trait now lists the cow, asked at once", TraitApplicabilityMarks.NamesApplicableTrait(positive.type, positive.inheritability, cow), false);
Count("…without asking ATS", herdLeader.Asks - asked, 0);
Check("the rule's notice is still there", positive.GetKindWarning(cow) != null, true);
WaitOut();
Check("the trait now lists the cow, after the second", TraitApplicabilityMarks.NamesApplicableTrait(positive.type, positive.inheritability, cow), true);
Count("…asked once more", herdLeader.Asks - asked, 1);
Check("the rule's notice is gone", positive.GetKindWarning(cow) != null, false);
Check("asked again right after", TraitApplicabilityMarks.NamesApplicableTrait(positive.type, positive.inheritability, cow), true);
Count("…kept", herdLeader.Asks - asked, 1);

Console.WriteLine("the trait's answer");
asked = herdLeader.Asks;
Check("the trait × cow", TraitApplicabilityMarks.AppliesToKind(herdLeader, cow), true);
Count("its own ask: the rule's answer does not stand in for it", herdLeader.Asks - asked, 1);

for (var i = 0; i < 100; i++)
{
    TraitApplicabilityMarks.AppliesToKind(herdLeader, cow);
}

Count("after a hundred redraws", herdLeader.Asks - asked, 1);
leaderKinds.occurOnlyInAnimals.Remove("Cow");
Check("the trait no longer lists the cow, asked at once", TraitApplicabilityMarks.AppliesToKind(herdLeader, cow), true);
Count("…without asking ATS", herdLeader.Asks - asked, 1);
WaitOut();
Check("the trait no longer lists the cow, after the second", TraitApplicabilityMarks.AppliesToKind(herdLeader, cow), false);
Count("…asked once more", herdLeader.Asks - asked, 2);
asked = herdLeader.Asks;
Check("the rule's notice for the muffalo", positive.GetKindWarning(muffalo) != null, false);
Count("the rule's answer for the muffalo is its own", herdLeader.Asks - asked, 1);

Console.WriteLine("no trait or no kind");
asked = herdLeader.Asks;
Check("no trait", TraitApplicabilityMarks.AppliesToKind(null, cow), true);
Check("no kind", TraitApplicabilityMarks.AppliesToKind(herdLeader, null), true);
Check("a rule without a kind", TraitApplicabilityMarks.NamesApplicableTrait(positive.type, positive.inheritability, null), true);
Count("nothing asked of ATS", herdLeader.Asks - asked, 0);

Console.WriteLine("the question fails inside ATS: asked and reported once");
asked = herdLeader.Asks;
var broken = new FailingDef { defName = "AnimalTrait_Broken", isBad = false, modExtensions = [new TraitExtension()] };
Check("the failing trait × cow", TraitApplicabilityMarks.AppliesToKind(broken, cow), true);
Count("asked once", broken.Asks, 1);
Check("asked again at once", TraitApplicabilityMarks.AppliesToKind(broken, cow), true);
Count("…still once", broken.Asks, 1);
WaitOut();
Check("asked again after the second", TraitApplicabilityMarks.AppliesToKind(broken, cow), true);
Count("…still once: the failure is remembered", broken.Asks, 1);
Check("another trait × cow, after the failure", TraitApplicabilityMarks.AppliesToKind(herdLeader, cow), true);
Count("…ATS is not asked", herdLeader.Asks - asked, 0);
Check("the rule's notice is gone too", negative.GetKindWarning(cow) != null, false);
Check("one line in the log", log.Errors == 1, true);

Console.WriteLine("the genetic disease rule and condition (ASM-0150): the notice of a kind without the mod's component");
{
    var hybridKind = new ThingDef { defName = "HybridKind" };
    hybridKind.comps.Add(new CompProperties { compClass = typeof(GeneticRim.CompApplyAgeDiseases) });
    DefDatabase<HediffDef>.AllDefsListForReading.Add(new HediffDef { defName = "GR_MuscleNecrosis", label = "muscle necrosis" });
    const string gdTip = "ASM.GeneticDiseaseImpossibleTip";
    Check("Строка правила по генетическому заболеванию: no notice for a hybrid, «has»", new GeneticDiseasePriorityRule().GetKindWarning(hybridKind) == null, true);
    Check("Строка правила по генетическому заболеванию: no notice for a hybrid, «has not»", new GeneticDiseasePriorityRule { has = false }.GetKindWarning(hybridKind) == null, true);
    Check("Строка правила по генетическому заболеванию: the notice for a kind without the component, «has»", new GeneticDiseasePriorityRule().GetKindWarning(cow) == gdTip, true);
    Check("Строка правила по генетическому заболеванию: the notice for a kind without the component, «has not»", new GeneticDiseasePriorityRule { has = false }.GetKindWarning(cow) == gdTip, true);
    Check("Строка правила по генетическому заболеванию: no kind — no notice", new GeneticDiseasePriorityRule().GetKindWarning(null) == null, true);
    Check("Условие по генетическому заболеванию: no notice for a hybrid", new GeneticDiseaseCondition().GetKindWarning(hybridKind) == null, true);
    Check("Условие по генетическому заболеванию: the notice for a kind without the component, «has»", new GeneticDiseaseCondition().GetKindWarning(cow) == gdTip, true);
    Check("Условие по генетическому заболеванию: the notice for a kind without the component, «has not»", new GeneticDiseaseCondition { has = false }.GetKindWarning(cow) == gdTip, true);
    Check("Условие по генетическому заболеванию: the notice of a special rule with the condition is the condition's", new ConditionProtectRule { condition = new GeneticDiseaseCondition() }.GetKindWarning(cow) == gdTip, true);
}

Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

// Counts the asks of ATS's side of the question.
class CountedDef : HediffDef
{
    public int Asks;

    public override T GetModExtension<T>()
    {
        Asks++;
        return base.GetModExtension<T>()!;
    }
}

// A trait whose question fails inside ATS.
class FailingDef : HediffDef
{
    public int Asks;

    public override T GetModExtension<T>()
    {
        Asks++;
        throw new InvalidOperationException("the ATS build does not answer");
    }
}

// The console as it was, counting the lines the stand-in's log writes as errors.
class ErrorCounter(TextWriter inner) : TextWriter
{
    public int Errors { get; private set; }

    public override Encoding Encoding => inner.Encoding;

    public override void WriteLine(string? value)
    {
        if (value?.Contains("[Log.Error]") == true)
        {
            Errors++;
        }

        inner.WriteLine(value);
    }

    public override void Write(string? value) => inner.Write(value);

    public override void Write(char value) => inner.Write(value);

    public override void Write(char[]? buffer) => inner.Write(buffer);
}

// The component class of Vanilla Genetics Expanded that applies the genetic diseases — a stand-in inside the harness: the
// mod's reader knows the class by its full name alone, so a kind's comps may name this one (ASM-0150).
namespace GeneticRim
{
    public class CompApplyAgeDiseases : ThingComp
    {
    }
}
