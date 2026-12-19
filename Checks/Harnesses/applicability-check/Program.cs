// The decision table of ASM.AtsApi.IsTraitApplicableToKind, run on the real integration assembly outside the game:
// the game's and ATS's assemblies are stand-ins holding the same fields, the check supplies all the behaviour.
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using System.Reflection;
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

    Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: {(actual ? "applies" : "does not apply")}{(actual == expected ? "" : $", expected {(expected ? "applies" : "does not apply")}")}");
}

var atsActive = typeof(AtsApi).GetField("_atsActive", BindingFlags.NonPublic | BindingFlags.Static)
    ?? throw new InvalidOperationException("AtsApi._atsActive is not found");

// The cache of "ATS is running" answers once per process in the game; the table asks both ways.
void ResetActiveCache() => atsActive.SetValue(null, null);

// herdLeader is limited to muffalos; plain carries no limit; none has no extension at all; noList a null one.
var herdLeader = new HediffDef { defName = "AnimalTrait_Leader", modExtensions = [new TraitExtension { occurOnlyInAnimals = ["Muffalo"] }] };
var plain = new HediffDef { defName = "AnimalTrait_Plain", modExtensions = [new TraitExtension()] };
var none = new HediffDef { defName = "AnimalTrait_None" };
var noList = new HediffDef { defName = "AnimalTrait_NoList", modExtensions = [new TraitExtension { occurOnlyInAnimals = null! }] };
var cow = new ThingDef { defName = "Cow" };
var muffalo = new ThingDef { defName = "Muffalo" };

Console.WriteLine("ATS off");
Check("trait of other kinds × cow", AtsApi.IsTraitApplicableToKind(herdLeader, cow), true);
Check("no trait", AtsApi.IsTraitApplicableToKind(null, cow), true);
Check("no kind", AtsApi.IsTraitApplicableToKind(herdLeader, null), true);

LoadedModManager.Mods.Add(new ModContentPack { PackageId = "luved.animaltraits" });
ResetActiveCache();
AnimalTraitsModInitializer.Settings = new AnimalTraitsSettings();

Console.WriteLine("ATS on, the trait's own list of kinds, no exclusions");
Check("trait of other kinds × cow", AtsApi.IsTraitApplicableToKind(herdLeader, cow), false);
Check("trait of other kinds × muffalo", AtsApi.IsTraitApplicableToKind(herdLeader, muffalo), true);
Check("trait without a limit × cow", AtsApi.IsTraitApplicableToKind(plain, cow), true);
Check("trait without an extension × cow", AtsApi.IsTraitApplicableToKind(none, cow), true);
Check("trait with a null list × cow", AtsApi.IsTraitApplicableToKind(noList, cow), true);
Check("no trait", AtsApi.IsTraitApplicableToKind(null, cow), true);
Check("no kind", AtsApi.IsTraitApplicableToKind(herdLeader, null), true);

Console.WriteLine("the kind is excluded from every trait");
AnimalTraitsModInitializer.Settings.animalExclusions = [new AnimalExclusion("Cow")];
Check("trait of other kinds × cow", AtsApi.IsTraitApplicableToKind(herdLeader, cow), false);
Check("trait without a limit × cow", AtsApi.IsTraitApplicableToKind(plain, cow), false);
Check("trait without an extension × cow", AtsApi.IsTraitApplicableToKind(none, cow), false);
Check("trait without a limit × muffalo", AtsApi.IsTraitApplicableToKind(plain, muffalo), true);
Check("trait of other kinds × muffalo", AtsApi.IsTraitApplicableToKind(herdLeader, muffalo), true);

Console.WriteLine("the kind is excluded from one trait");
AnimalTraitsModInitializer.Settings.animalExclusions = [new AnimalExclusion("Cow", false) { forbiddenTraitDefNames = ["AnimalTrait_Plain"] }];
Check("the forbidden trait × cow", AtsApi.IsTraitApplicableToKind(plain, cow), false);
Check("another trait × cow", AtsApi.IsTraitApplicableToKind(none, cow), true);
Check("the forbidden trait × muffalo", AtsApi.IsTraitApplicableToKind(plain, muffalo), true);
Check("trait of other kinds × cow", AtsApi.IsTraitApplicableToKind(herdLeader, cow), false);

Console.WriteLine("an exclusion of another kind");
AnimalTraitsModInitializer.Settings.animalExclusions = [new AnimalExclusion("Chicken")];
Check("trait without a limit × cow", AtsApi.IsTraitApplicableToKind(plain, cow), true);
Check("trait of other kinds × cow", AtsApi.IsTraitApplicableToKind(herdLeader, cow), false);

Console.WriteLine("two exclusions of the kind: the first one decides, as ATS reads it");
AnimalTraitsModInitializer.Settings = new AnimalTraitsSettings
{
    animalExclusions = [new AnimalExclusion("Cow", false), new AnimalExclusion("Cow")],
};
Check("a soft exclusion first, trait without a limit × cow", AtsApi.IsTraitApplicableToKind(plain, cow), true);
Check("a soft exclusion first, trait of other kinds × cow", AtsApi.IsTraitApplicableToKind(herdLeader, cow), false);
AnimalTraitsModInitializer.Settings.animalExclusions.Reverse();
Check("a total exclusion first, trait without a limit × cow", AtsApi.IsTraitApplicableToKind(plain, cow), false);
AnimalTraitsModInitializer.Settings.animalExclusions =
[
    new AnimalExclusion("Cow", false),
    new AnimalExclusion("Cow", false) { forbiddenTraitDefNames = ["AnimalTrait_Plain"] },
];
Check("a soft exclusion first, the trait a later entry forbids × cow", AtsApi.IsTraitApplicableToKind(plain, cow), true);

Console.WriteLine("hand-made settings without lists");
AnimalTraitsModInitializer.Settings.animalExclusions = [new AnimalExclusion("Cow", false) { forbiddenTraitDefNames = null! }, null!];
Check("trait without a limit × cow", AtsApi.IsTraitApplicableToKind(plain, cow), true);
AnimalTraitsModInitializer.Settings = null!;
Check("trait without a limit × cow, no settings", AtsApi.IsTraitApplicableToKind(plain, cow), true);
Check("trait of other kinds × cow, no settings", AtsApi.IsTraitApplicableToKind(herdLeader, cow), false);
AnimalTraitsModInitializer.Settings = new AnimalTraitsSettings { animalExclusions = null! };
Check("trait without a limit × cow, no exclusion list", AtsApi.IsTraitApplicableToKind(plain, cow), true);

Console.WriteLine("the settings change between two asks");
AnimalTraitsModInitializer.Settings = new AnimalTraitsSettings { animalExclusions = [new AnimalExclusion("Cow")] };
Check("trait without a limit × cow, excluded", AtsApi.IsTraitApplicableToKind(plain, cow), false);
AnimalTraitsModInitializer.Settings.animalExclusions.Clear();
Check("trait without a limit × cow, exclusion removed", AtsApi.IsTraitApplicableToKind(plain, cow), true);

Console.WriteLine("the question fails once: asked and reported once, then every trait applies");
var failing = new FailingDef { defName = "AnimalTrait_Failing", modExtensions = [new TraitExtension()] };
Check("the failing trait × cow", AtsApi.IsTraitApplicableToKind(failing, cow), true);
var asked = failing.Asks;
Check("a trait of other kinds × cow, after the failure", AtsApi.IsTraitApplicableToKind(herdLeader, cow), true);
Check("asked again, the failing trait × cow", AtsApi.IsTraitApplicableToKind(failing, cow), true);
Check("ATS was asked once", failing.Asks == asked, true);
Console.WriteLine($"{checks} checks, {failures} failures");
return failures == 0 ? 0 : 1;

// A trait whose question fails inside ATS; it counts the asks.
class FailingDef : HediffDef
{
    public int Asks;

    public override T GetModExtension<T>()
    {
        Asks++;
        throw new InvalidOperationException("the ATS build does not answer");
    }
}
