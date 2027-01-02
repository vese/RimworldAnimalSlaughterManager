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

Console.WriteLine("«Строка правила — вид без генома дракона», «Условие — вид без генома дракона»");
// Dragon Genetics' hybrid: the dracowolf's kind carries the dragon genome in the hybrid extension of Vanilla Genetics
// Expanded (its stand-in); the cow's kind has none, and a kind with an extension of another kind has none either. Both
// variants of the rule and of the condition carry the notice of a kind without the genome; a kind with it gets none.
var dragonGenome = new ThingDef { defName = "GR_DragonGenetic" };
var dracowolf = new ThingDef { defName = "GR_Dracowolf" };
var stranger = new ThingDef { defName = "Stranger" };
DefDatabase<PawnKindDef>.AllDefsListForReading.AddRange([
    new PawnKindDef { defName = "GR_Dracowolf", race = dracowolf, modExtensions = [new GeneticRim.DefExtension_Hybrid { secondaryGenome = dragonGenome }] },
    new PawnKindDef { defName = "Stranger", race = stranger, modExtensions = [new OtherExtension()] }
]);

foreach (var has in new[] { true, false })
{
    var variant = has ? "with" : "without";
    Check($"the rule's notice for the hybrid, «{variant}»", new DragonGenomePriorityRule { has = has }.GetKindWarning(dracowolf) != null, false);
    Check($"the rule's notice for the cow, «{variant}»", new DragonGenomePriorityRule { has = has }.GetKindWarning(cow) != null, true);
    Check($"the rule's notice for the kind with an extension of another kind, «{variant}»", new DragonGenomePriorityRule { has = has }.GetKindWarning(stranger) != null, true);
    Check($"the condition's notice for the hybrid, «{variant}»", new DragonGenomeCondition { has = has }.GetKindWarning(dracowolf) != null, false);
    Check($"the condition's notice for the cow, «{variant}»", new DragonGenomeCondition { has = has }.GetKindWarning(cow) != null, true);
}

Check("the rule's notice is the tip of the genome", new DragonGenomePriorityRule().GetKindWarning(cow) == ASMKeys.DragonGenomeImpossibleTip.Translate().Resolve(), true);
Check("the condition's notice is the same tip", new DragonGenomeCondition().GetKindWarning(cow) == ASMKeys.DragonGenomeImpossibleTip.Translate().Resolve(), true);
Check("no kind: the rule has nothing to notice", new DragonGenomePriorityRule().WorksForKind(null), true);
Check("no kind: the condition has nothing to notice", new DragonGenomeCondition().WorksForKind(null), true);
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

// An extension of another mod on a kind: the reader of the hybrid extension is asked by the type's name, so this one is
// not the hybrid extension — the kind has no dragon genome.
class OtherExtension : DefModExtension { }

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
