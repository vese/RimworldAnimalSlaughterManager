// What the validators say about sets of trait rules, run on the real mod and integration assemblies outside the
// game. Each set is one bucket of a fresh KindPrioritySettings, in the order given (top first).
//   dotnet run -c Release [-p:AsmDir=...] [-p:GameStub=...] [-p:AtsStub=...]
using ASM;
using Verse;

var stubborn = GenDefDatabase.Register(new HediffDef { defName = "AnimalTrait_Stubborn", isBad = false });
// A def the general rules never look at: not one of ATS's traits.
var foreign = GenDefDatabase.Register(new HediffDef { defName = "SomeOtherModTrait", isBad = false });

TraitGeneralPriorityRule General(bool has, TraitType type) => new() { has = has, type = type, inheritability = TraitInheritability.Both };
TraitGeneralPriorityRule Filtered(bool has, TraitType type, TraitInheritability inheritability) => new() { has = has, type = type, inheritability = inheritability };
TraitPriorityRule Specific(bool has) => new() { has = has, trait = stubborn };
TraitPriorityRule Foreign(bool has) => new() { has = has, trait = foreign };
PregnancyPriorityRule Pregnancy() => new() { has = true };

string Name(BasePriorityRule rule) => rule switch
{
    TraitGeneralPriorityRule g => $"general({(g.has ? "has" : "no")}, {g.type}, {g.inheritability})",
    TraitPriorityRule s => $"specific({(s.has ? "has" : "no")}, {s.trait?.defName})",
    _ => rule.GetType().Name,
};

var failures = 0;
var checks = 0;

// Expected: the number of rules the validators complain about. "Exhausts" (a set of rules leaves no animal of the
// group unsorted) is a report of its own, per the spec.
void Set(string name, BasePriorityRule[] rules, int expectedProblems)
{
    checks++;
    var settings = new KindPrioritySettings();

    foreach (var rule in rules)
    {
        settings.Add(true, true, rule);
    }

    var problems = settings.Validate(true, true);
    var reported = problems.Select((p, i) => (p, i)).Where(x => x.p is not null).ToList();
    var same = reported.Count == expectedProblems;

    if (!same)
    {
        failures++;
    }

    var text = string.Join("; ", reported.Select(x => $"rule {x.i + 1}: {string.Join(" | ", x.p!)}"));
    Console.WriteLine($"{(same ? "ok  " : "FAIL")} {name}: [{string.Join(", ", rules.Select(Name))}] -> {reported.Count} problem(s){(same ? "" : $", expected {expectedProblems}")}{(text.Length > 0 ? ": " + text : "")}");
}

Console.WriteLine("--- general rules only (their own validators)");
Set("opposite variants of one polarity: not duplicates, the pair exhausts", [General(true, TraitType.Positive), General(false, TraitType.Positive)], 1);
Set("opposite variants, any and one polarity: not duplicates, the pair exhausts", [General(true, TraitType.Both), General(false, TraitType.Positive)], 1);
Set("same variant twice: duplicates", [General(true, TraitType.Positive), General(true, TraitType.Positive)], 2);
Set("same variant twice, negative: duplicates", [General(false, TraitType.Negative), General(false, TraitType.Negative)], 2);
Set("has any above has positive: the lower is redundant", [General(true, TraitType.Both), General(true, TraitType.Positive)], 1);
Set("no positive above no trait: the lower is redundant", [General(false, TraitType.Positive), General(false, TraitType.Both)], 1);
Set("has positive above a specific positive trait: the lower is redundant", [General(true, TraitType.Positive), Specific(true)], 1);
Set("no positive above a specific missing trait: nothing is redundant", [General(false, TraitType.Positive), Specific(false)], 0);
Set("specific missing trait above no positive: the lower is redundant", [Specific(false), General(false, TraitType.Positive)], 1);
Set("specific rule twice: duplicates", [Specific(false), Specific(false)], 2);
Set("specific rule, opposite variants: the pair exhausts", [Specific(true), Specific(false)], 1);

Console.WriteLine("--- with a rule of another type in the bucket");
Set("general duplicate with a specific rule present: both flagged, the specific one is redundant", [General(true, TraitType.Positive), General(true, TraitType.Positive), Specific(true)], 3);
Set("has any, has positive, specific trait: the two lower ones are redundant", [General(true, TraitType.Both), General(true, TraitType.Positive), Specific(true)], 2);
Set("opposite variants next to a pregnancy rule: not duplicates, the pair exhausts", [Pregnancy(), General(true, TraitType.Positive), General(false, TraitType.Positive)], 1);
Set("has any above no positive next to a pregnancy rule: not covered, the pair exhausts", [Pregnancy(), General(true, TraitType.Both), General(false, TraitType.Positive)], 1);
Set("no positive above a specific missing trait next to a pregnancy rule: not covered", [Pregnancy(), General(false, TraitType.Positive), Specific(false)], 0);
Set("has positive above a specific positive trait next to a pregnancy rule: the lower is redundant", [Pregnancy(), General(true, TraitType.Positive), Specific(true)], 1);
Set("has any above a specific trait next to a pregnancy rule: the lower is redundant", [Pregnancy(), General(true, TraitType.Both), Specific(true)], 1);
Set("has negative above a specific positive trait next to a pregnancy rule: not covered", [Pregnancy(), General(true, TraitType.Negative), Specific(true)], 0);
Set("has positive above a specific missing trait next to a pregnancy rule: the lower exhausts", [Pregnancy(), General(true, TraitType.Positive), Specific(false)], 1);
Set("same variant twice next to a pregnancy rule: duplicates", [Pregnancy(), General(true, TraitType.Positive), General(true, TraitType.Positive)], 2);
Set("has any above has positive next to a pregnancy rule: the lower is redundant", [Pregnancy(), General(true, TraitType.Both), General(true, TraitType.Positive)], 1);
Set("no positive above no trait next to a pregnancy rule: the lower is redundant", [Pregnancy(), General(false, TraitType.Positive), General(false, TraitType.Both)], 1);

Console.WriteLine("--- a specific trait the general rules never look at");
Set("has any above a specific trait that is not one of ATS: not covered", [Pregnancy(), General(true, TraitType.Both), Foreign(true)], 0);
Set("has positive above a foreign positive trait next to a pregnancy rule: not covered", [Pregnancy(), General(true, TraitType.Positive), Foreign(true)], 0);
Set("foreign trait rule twice: duplicates", [Foreign(false), Foreign(false)], 2);

Console.WriteLine("--- the inheritability filter");
Set("inheritable positive above any positive: the lower still catches non-inheritable ones", [Pregnancy(), Filtered(true, TraitType.Positive, TraitInheritability.Inheritable), Filtered(true, TraitType.Positive, TraitInheritability.Both)], 0);
Set("any positive above inheritable positive: the lower is redundant", [Pregnancy(), Filtered(true, TraitType.Positive, TraitInheritability.Both), Filtered(true, TraitType.Positive, TraitInheritability.Inheritable)], 1);
Set("inheritable positive and non-inheritable positive: independent", [Pregnancy(), Filtered(true, TraitType.Positive, TraitInheritability.Inheritable), Filtered(true, TraitType.Positive, TraitInheritability.NonInheritable)], 0);
Set("the same filtered rule twice: duplicates", [Pregnancy(), Filtered(true, TraitType.Positive, TraitInheritability.Inheritable), Filtered(true, TraitType.Positive, TraitInheritability.Inheritable)], 2);
Set("no inheritable positive above no inheritable trait: the lower is redundant", [Pregnancy(), Filtered(false, TraitType.Positive, TraitInheritability.Inheritable), Filtered(false, TraitType.Both, TraitInheritability.Inheritable)], 1);
// Without a trait: an animal that has none of the kind has none of its inheritable part either — the rule naming
// the narrower kind sits above and covers the wider one.
Set("no inheritable positive above no positive of any inheritability: the lower is redundant", [Pregnancy(), Filtered(false, TraitType.Positive, TraitInheritability.Inheritable), Filtered(false, TraitType.Positive, TraitInheritability.Both)], 1);
Set("no positive of any inheritability above no inheritable positive: not covered", [Pregnancy(), Filtered(false, TraitType.Positive, TraitInheritability.Both), Filtered(false, TraitType.Positive, TraitInheritability.Inheritable)], 0);
Set("inheritable positive above a specific positive trait (no ATS data: the filter matches nothing): not covered", [Pregnancy(), Filtered(true, TraitType.Positive, TraitInheritability.Inheritable), Specific(true)], 0);
Set("inheritable no positive above a specific missing trait: not covered", [Pregnancy(), Filtered(false, TraitType.Positive, TraitInheritability.Inheritable), Specific(false)], 0);

Console.WriteLine($"{checks} sets, {failures} mismatch(es)");
return failures;
