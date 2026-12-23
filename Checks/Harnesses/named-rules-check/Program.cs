// The rules a redundancy message names, against a plain enumeration of animals — on the real mod and integration
// assemblies outside the game. Five worlds of rules, each with every animal there may be in it: training (the skills
// a kind learns x what the animal has learned — the kinds that learn at least one), diseases, injuries, implants and
// traits (ATS running). An animal is a stand-in pawn, and the rules answer about it by their own Matches, so which
// animal comes to which rule first is plain to count. The marks of the whole validation — redundant, exhausting —
// must agree with the count, and a redundancy message must name rules above that together leave the rule nothing,
// each of them needed (Specs/validation-rules.md, «Названные правила в сообщении об избыточности»).
// A rule is read out of a message by its number, whichever way the build names it: by the number alone
// (ASM.ValidationRedundant[1, 2]) or by its caption with the number (ASM.ValidationRuleRef[ caption, 1], ASM-0019).
//   dotnet run --project named-rules-check -c Release -p:AsmDir=... -- [random lists] [off|ats|noinherit]
// The trait world needs ATS running and passing traits to offspring: the validation leaves the classes no rule names
// open, so the enumeration must hold a trait of every class «polarity x inheritability» — with inheritance off the
// rules by an inheritable class match no animal, and their marks differ from the count (closure-oracle has those
// modes with a model of its own).
//   dotnet run --project named-rules-check -c Release -p:AsmDir=... [-p:GameStub=...] [-p:AtsStub=...] -- [random lists]
// The last line is `N checks, M failures`; the exit code is 0 only without failures.
#pragma warning disable CS0612, CS0618, CS8600, CS8602
using System.Text.RegularExpressions;
using AnimalTraitExtension;
using ASM;
using RimWorld;
using Verse;

var randomCount = args.Length > 0 ? int.Parse(args[0]) : 4000;

LoadedModManager.Mods.Add(new ModContentPack { PackageId = "luved.animaltraits" });

// ATS passes a trait to offspring: the two named inheritable ones and their unnamed mates alike, so that of every
// class «polarity x inheritability» there is a trait no rule names (Specs/validation-rules.md).
foreach (var trait in new[] { "AnimalTrait_PosInh", "AnimalTrait_NegInh", "AnimalTrait_OtherPosInh", "AnimalTrait_OtherNegInh" })
{
    AnimalTraitsGameComponent.InheritanceChances[trait] = 100;
}

var checks = 0;
var failures = 0;

void Judge(string name, bool ok, string fact)
{
    checks++;

    if (!ok)
    {
        failures++;
    }

    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}: {fact}");
}

// The rules a redundancy message names, by their numbers. No language data outside the game: the stand-in's Translate
// gives the key with its argument in brackets, and the argument is the named rules, comma-separated. The named rules
// stand on the message's first line: the lines after it tell of the group's sets (closed-sets-check checks those).
int[] Numbers(string message)
{
    var found = Regex.Match(message, @"^ASM\.ValidationRedundant\[(.*)\](?:\n|$)");

    if (!found.Success)
    {
        return [];
    }

    // Split at the commas of the top level: a rule named by its caption is a bracketed item of its own.
    var items = new List<string>();
    var depth = 0;
    var start = 0;
    var body = found.Groups[1].Value;

    for (int i = 0; i < body.Length; i++)
    {
        switch (body[i])
        {
            case '[':
                depth++;
                break;
            case ']':
                depth--;
                break;
            case ',' when depth == 0:
                items.Add(body[start..i]);
                start = i + 1;
                break;
        }
    }

    if (start < body.Length)
    {
        items.Add(body[start..]);
    }

    return [.. items.Select(item =>
    {
        var trimmed = item.Trim();
        // A rule by its caption with its number: the number is the last thing in the item.
        var withCaption = Regex.Match(trimmed, @"^ASM\.ValidationRuleRef\[.* (\d+)\]$");

        return int.TryParse(withCaption.Success ? withCaption.Groups[1].Value : trimmed, out var number) ? number : 0;
    })];
}

// A def as the game loads it from XML: the marks the kind of a hediff is read from, and the class a hediff of it is
// made of (none: the game's own Hediff). Registered for the presets' lookup and listed for the def database.
var hediffDefs = new List<HediffDef>();

HediffDef Def(string defName, bool sick = false, bool part = false, bool bad = false, Type? hediffClass = null)
{
    var def = GenDefDatabase.Register(new HediffDef { defName = defName, label = defName, makesSickThought = sick, countsAsAddedPartOrImplant = part, isBad = bad, hediffClass = hediffClass });
    hediffDefs.Add(def);
    return def;
}

// A hediff of the def as the game makes it: of the def's class, when it names one.
static Hediff Make(HediffDef def)
{
    var hediff = def.hediffClass is { } hediffClass && typeof(Hediff).IsAssignableFrom(hediffClass) ? (Hediff)Activator.CreateInstance(hediffClass) : new Hediff();
    hediff.def = def;
    return hediff;
}

// A scar of the def: the injury healed and stayed, as the game marks it — permanent.
static Hediff Scar(HediffDef def)
{
    var injury = (Hediff_Injury)Make(def);
    injury.AddComp<HediffComp_GetsPermanent>().IsPermanent = true;
    return injury;
}

static Pawn Carrying(params Hediff[] carried) => new() { health = new() { hediffSet = new() { hediffs = [.. carried] } } };

// Every set of the defs: the animal carries those of the set, each as a hediff of its def's class.
static List<Pawn> CarryingSets(IReadOnlyList<HediffDef> defs) =>
    [.. Enumerable.Range(0, 1 << defs.Count).Select(mask => Carrying([.. defs.Where((_, i) => (mask & (1 << i)) != 0).Select(Make)]))];

// What an animal carries of a def that can heal, by its state: nothing, a wound that still heals, a scar, both.
static Hediff[] Of(HediffDef def, int state) => state switch
{
    1 => [Make(def)],
    2 => [Scar(def)],
    3 => [Make(def), Scar(def)],
    _ => [],
};

// «Has it» and «has it not» — a rule by each of the defs, in the order of the list.
static void AddByEach(List<(string Code, Func<BasePriorityRule> Make)> kinds, IEnumerable<HediffDef> defs, Func<bool, HediffDef, BasePriorityRule> make)
{
    foreach (var def in defs)
    {
        kinds.Add(($"has {def.defName}", () => make(true, def)));
        kinds.Add(($"no {def.defName}", () => make(false, def)));
    }
}

static string ByHediff(BasePriorityRule rule) => rule switch
{
    HediffPriorityRule { hediff: not null } specific => $"{(specific.has ? "has" : "no")} {specific.hediff.defName}",
    HediffAnyPriorityRule { kind: HediffAnyKind.LastingInjury } lasting => lasting.has ? "lasting" : "no lasting",
    HediffAnyPriorityRule { kind: HediffAnyKind.Injury } wounded => wounded.has ? "wounded" : "not wounded",
    HediffAnyPriorityRule { kind: HediffAnyKind.MissingPart } noPart => noPart.has ? "no part" : "all parts",
    HediffAnyPriorityRule { kind: HediffAnyKind.Infection } infected => infected.has ? "infected" : "not infected",
    HediffAnyPriorityRule { kind: HediffAnyKind.Addiction } addicted => addicted.has ? "addicted" : "no addictions",
    HediffAnyPriorityRule any => any.has ? "has an implant" : "no implants",
    _ => rule.GetType().Name,
};

// Training. The skills: three no kind gets by default; a kind learns the ones whose tag it lists (asm-stub keeps a
// copy of Pawn_TrainingTracker.CanAssignToTrain).
var skills = new[] { "X", "Y", "Z" }.Select(n => GenDefDatabase.Register(new TrainableDef { defName = n, label = n, requiredTrainability = TrainabilityDefOf.None, defaultTrainable = false, tags = [n.ToLowerInvariant()] })).ToArray();
TrainableUtility.TrainableDefsInListOrder.Clear();
TrainableUtility.TrainableDefsInListOrder.AddRange(skills);
var tags = skills.Select(skill => skill.defName!.ToLowerInvariant()).ToArray();

// Every animal of every kind that learns something: the kind learns the skills of L, the animal has learned K — bit
// masks over the three skills.
var trainedAnimals = new List<Pawn>();

for (int l = 1; l < 8; l++)
{
    var kind = new ThingDef
    {
        defName = $"Kind{l}",
        label = $"kind{l}",
        race = new RaceProperties { trainability = TrainabilityDefOf.None, baseBodySize = 1f, trainableTags = [.. tags.Where((_, i) => (l & (1 << i)) != 0)] },
    };

    for (int k = 0; k < 8; k++)
    {
        if ((k & ~l) != 0)
        {
            continue;
        }

        var pawn = new Pawn { def = kind };
        pawn.training = new Pawn_TrainingTracker { pawn = pawn, Learned = [.. skills.Where((_, i) => (k & (1 << i)) != 0)] };
        trainedAnimals.Add(pawn);
    }
}

var training = new World
{
    Title = "training",
    MaxLength = 5,
    RandomMin = 4,
    RandomMax = 9,
    Kinds = new List<(string Code, Func<BasePriorityRule> Make)>
    {
        ("N", () => new TrainingGeneralPriorityRule { type = TrainingGeneralType.None }),
        ("P", () => new TrainingGeneralPriorityRule { type = TrainingGeneralType.Partial }),
        ("PF", () => new TrainingGeneralPriorityRule { type = TrainingGeneralType.PartialOrFull }),
        ("F", () => new TrainingGeneralPriorityRule { type = TrainingGeneralType.Full }),
        ("LX", () => new TrainingPriorityRule { has = true, trainable = skills[0] }),
        ("NX", () => new TrainingPriorityRule { has = false, trainable = skills[0] }),
        ("LY", () => new TrainingPriorityRule { has = true, trainable = skills[1] }),
        ("NY", () => new TrainingPriorityRule { has = false, trainable = skills[1] }),
    },
    Animals = trainedAnimals,
    Name = rule => rule switch
    {
        TrainingGeneralPriorityRule { type: TrainingGeneralType.None } => "N",
        TrainingGeneralPriorityRule { type: TrainingGeneralType.Partial } => "P",
        TrainingGeneralPriorityRule { type: TrainingGeneralType.PartialOrFull } => "PF",
        TrainingGeneralPriorityRule { type: TrainingGeneralType.Full } => "F",
        TrainingPriorityRule { trainable: not null } specific => $"{(specific.has ? "L" : "N")}{specific.trainable!.defName}",
        PregnancyPriorityRule pregnancy => pregnancy.has ? "Беременна" : "Не беременна",
        _ => rule.GetType().Name,
    },
};

// Diseases: three the rules may name and two no rule names.
var diseases = new[] { "Flu", "Plague", "Malaria" }.Select(n => Def(n, sick: true)).ToList();
var otherDiseases = new[] { "OtherDisease", "AnotherDisease" }.Select(n => Def(n, sick: true)).ToList();
var healthKinds = new List<(string Code, Func<BasePriorityRule> Make)>();
AddByEach(healthKinds, diseases, (has, disease) => new DiseasePriorityRule { has = has, disease = disease });
healthKinds.Add(("sick with any", () => new DiseaseAnyPriorityRule { has = true }));
healthKinds.Add(("healthy", () => new DiseaseAnyPriorityRule { has = false }));

var health = new World
{
    Title = "diseases",
    MaxLength = 5,
    RandomMin = 4,
    RandomMax = 9,
    Kinds = healthKinds,
    Animals = CarryingSets([.. diseases, .. otherDiseases]),
    Name = rule => rule switch
    {
        DiseasePriorityRule { disease: not null } specific => $"{(specific.has ? "has" : "no")} {specific.disease.defName}",
        DiseaseAnyPriorityRule any => any.has ? "sick with any" : "healthy",
        _ => rule.GetType().Name,
    },
};

// Injuries: a cut and a burn — each a wound that still heals or a scar —, a body part that is gone (lasting alone)
// and another one no rule names — the rule by any of them needs one —, and a wound no rule names, a scar of it included.
var cut = Def("Cut", hediffClass: typeof(Hediff_Injury));
var burn = Def("Burn", hediffClass: typeof(Hediff_Injury));
var missingPart = Def("MissingBodyPart", hediffClass: typeof(Hediff_MissingPart));
var otherMissing = Def("OtherMissingBodyPart", hediffClass: typeof(Hediff_MissingPart));
var otherWound = Def("OtherWound", hediffClass: typeof(Hediff_Injury));
var injuryAnimals = new List<Pawn>();

for (int c = 0; c < 4; c++)
{
    for (int b = 0; b < 4; b++)
    {
        for (int m = 0; m < 2; m++)
        {
            for (int n = 0; n < 2; n++)
            {
                for (int o = 0; o < 4; o++)
                {
                    injuryAnimals.Add(Carrying([.. Of(cut, c), .. Of(burn, b), .. Of(missingPart, m), .. Of(otherMissing, n), .. Of(otherWound, o)]));
                }
            }
        }
    }
}

var injuryKinds = new List<(string Code, Func<BasePriorityRule> Make)>();
AddByEach(injuryKinds, [cut, burn, missingPart], (has, injury) => new HediffPriorityRule { has = has, hediff = injury });
injuryKinds.Add(("wounded", () => new HediffAnyPriorityRule { has = true, kind = HediffAnyKind.Injury }));
injuryKinds.Add(("not wounded", () => new HediffAnyPriorityRule { has = false, kind = HediffAnyKind.Injury }));
injuryKinds.Add(("lasting", () => new HediffAnyPriorityRule { has = true, kind = HediffAnyKind.LastingInjury }));
injuryKinds.Add(("no lasting", () => new HediffAnyPriorityRule { has = false, kind = HediffAnyKind.LastingInjury }));
// A body part that is gone is the third state of the injury axis.
injuryKinds.Add(("no part", () => new HediffAnyPriorityRule { has = true, kind = HediffAnyKind.MissingPart }));
injuryKinds.Add(("all parts", () => new HediffAnyPriorityRule { has = false, kind = HediffAnyKind.MissingPart }));

var injuries = new World
{
    Title = "injuries",
    MaxLength = 4,
    RandomMin = 5,
    RandomMax = 9,
    Kinds = injuryKinds,
    Animals = injuryAnimals,
    Name = ByHediff,
};

// Implants: three the rules may name — an added part and two implants —, and one no rule names.
var pegLeg = Def("PegLeg", part: true, hediffClass: typeof(Hediff_AddedPart));
var joywire = Def("Joywire", part: true, hediffClass: typeof(Hediff_Implant));
var bionicArm = Def("BionicArm", part: true, hediffClass: typeof(Hediff_Implant));
var otherImplant = Def("OtherImplant", part: true, hediffClass: typeof(Hediff_Implant));
var implantKinds = new List<(string Code, Func<BasePriorityRule> Make)>();
AddByEach(implantKinds, [pegLeg, joywire, bionicArm], (has, implant) => new HediffPriorityRule { has = has, hediff = implant });
implantKinds.Add(("has an implant", () => new HediffAnyPriorityRule { has = true, kind = HediffAnyKind.Implant }));
implantKinds.Add(("no implants", () => new HediffAnyPriorityRule { has = false, kind = HediffAnyKind.Implant }));

var implants = new World
{
    Title = "implants",
    MaxLength = 5,
    RandomMin = 4,
    RandomMax = 9,
    Kinds = implantKinds,
    Animals = CarryingSets([pegLeg, joywire, bionicArm, otherImplant]),
    Name = ByHediff,
};

// Traits: four ATS traits the rules may name, one of each class «polarity x inheritability»; four no rule names,
// one of each class too; and a trait of another mod, which the general rules never look at.
var namedTraits = new[] { ("AnimalTrait_PosInh", false), ("AnimalTrait_NegInh", true), ("AnimalTrait_PosNon", false), ("AnimalTrait_NegNon", true) }.Select(t => Def(t.Item1, bad: t.Item2)).ToList();
var otherTraits = new[] { ("AnimalTrait_OtherPosInh", false), ("AnimalTrait_OtherNegInh", true), ("AnimalTrait_OtherPosNon", false), ("AnimalTrait_OtherNegNon", true) }.Select(t => Def(t.Item1, bad: t.Item2)).ToList();
var foreignTrait = Def("SomeOtherModTrait");
var traitKinds = new List<(string Code, Func<BasePriorityRule> Make)>();

foreach (var has in new[] { true, false })
{
    foreach (var type in new[] { TraitType.Both, TraitType.Positive, TraitType.Negative })
    {
        foreach (var inheritability in new[] { TraitInheritability.Both, TraitInheritability.Inheritable, TraitInheritability.NonInheritable })
        {
            traitKinds.Add(($"general {(has ? "has" : "no")} {type} {inheritability}", () => new TraitGeneralPriorityRule { has = has, type = type, inheritability = inheritability }));
        }
    }

    foreach (var trait in namedTraits)
    {
        traitKinds.Add(($"specific {(has ? "has" : "no")} {trait.defName}", () => new TraitPriorityRule { has = has, trait = trait }));
    }
}

traitKinds.Add(("specific has SomeOtherModTrait", () => new TraitPriorityRule { has = true, trait = foreignTrait }));

// The def database holds the registered hediff defs: the general trait rules go over ATS's traits from it, and the
// injury group asks it what class a hediff is made of.
DefDatabase<HediffDef>.AllDefsListForReading.Clear();
DefDatabase<HediffDef>.AllDefsListForReading.AddRange(hediffDefs);

var traits = new World
{
    Title = "traits",
    MaxLength = 3,
    RandomMin = 4,
    RandomMax = 8,
    Kinds = traitKinds,
    Animals = CarryingSets([.. namedTraits, .. otherTraits]),
    Name = rule => rule switch
    {
        TraitGeneralPriorityRule general => $"general {(general.has ? "has" : "no")} {general.type} {general.inheritability}",
        TraitPriorityRule { trait: not null } specific => $"specific {(specific.has ? "has" : "no")} {specific.trait.defName}",
        _ => rule.GetType().Name,
    },
    // Not one of ATS's traits: no general rule sees it, and the closure says nothing of it.
    Outside = rule => rule is TraitPriorityRule { trait: not null } specific && !AtsApi.IsAnimalTraitDef(specific.trait),
};

var worlds = new[] { training, health, injuries, implants, traits };

// The whole validation of a bucket, as the window and the alert read it.
List<List<string>> Whole(BasePriorityRule[] rules)
{
    var settings = new KindPrioritySettings();

    foreach (var rule in rules)
    {
        settings.Add(true, true, rule);
    }

    return settings.Validate(true, true);
}

// The validator's marks. With <paramref name="rules"/>: the later rule of a duplicate pair never fires — the duplicate
// message it carries stands for the redundant one, which the closure no longer gives it (the spec's «Дубликат»); the
// earlier one carries the message too, and fires.
(bool[] redundant, bool[] exhausts) Flags(List<List<string>> problems, BasePriorityRule[]? rules = null)
{
    var redundant = new bool[problems.Count];
    var exhausts = new bool[problems.Count];

    for (int i = 0; i < problems.Count; i++)
    {
        foreach (var message in problems[i] ?? [])
        {
            if (message.StartsWith(ASMKeys.ValidationRedundant))
            {
                redundant[i] = true;
            }
            else if (message.StartsWith(ASMKeys.ValidationExhausts))
            {
                exhausts[i] = true;
            }
            else if (message.StartsWith(ASMKeys.ValidationDuplicate) && rules is not null && rules.Take(i).Any(rule => rule.IsDuplicate(rules[i])))
            {
                redundant[i] = true;
            }
        }
    }

    return (redundant, exhausts);
}

// The enumeration: a rule is redundant when no animal comes to it first; it exhausts the list when some animal comes
// to it first and no animal is left unmatched after it.
(bool[] redundant, bool[] exhausts) Truth(BasePriorityRule[] rules, IReadOnlyList<Pawn> animals)
{
    var counts = new int[rules.Length];
    var unmatched = 0;

    foreach (var animal in animals)
    {
        var first = -1;

        for (int i = 0; i < rules.Length && first < 0; i++)
        {
            if (rules[i].Matches(animal))
            {
                first = i;
            }
        }

        if (first < 0)
        {
            unmatched++;
        }
        else
        {
            counts[first]++;
        }
    }

    var redundant = new bool[rules.Length];
    var exhausts = new bool[rules.Length];
    var matched = 0;

    for (int i = 0; i < rules.Length; i++)
    {
        matched += counts[i];
        redundant[i] = counts[i] == 0;
        exhausts[i] = counts[i] > 0 && matched == animals.Count;
    }

    return (redundant, exhausts);
}

// How the validator's marks of one rule differ from the enumeration's; null when they agree.
string? Fault(bool markedRedundant, bool markedExhausts, bool reallyRedundant, bool reallyExhausts)
{
    if (markedRedundant == reallyRedundant && markedExhausts == reallyExhausts)
    {
        return null;
    }

    if (markedRedundant && !reallyRedundant)
    {
        return "marked redundant, but the rule fires";
    }

    if (markedExhausts && !reallyExhausts)
    {
        return reallyRedundant ? "marked exhausting, but the rule never fires" : "marked exhausting, but an animal stays after it";
    }

    return reallyRedundant ? "nothing marked, but the rule never fires" : "nothing marked, but the rule is the last to fire";
}

string Text(World world, IReadOnlyList<BasePriorityRule> rules) => string.Join(" > ", rules.Select(world.Name));

string Marks(bool[] redundant, bool[] exhausts) => string.Join(", ", Enumerable.Range(0, redundant.Length).Select(i => $"{i + 1} {(redundant[i] ? "redundant" : exhausts[i] ? "exhausting" : "unmarked")}"));

BasePriorityRule[] Rules(World world, params int[] kinds) => [.. kinds.Select(k => world.Kinds[k].Make())];

// Every list of 1 to the world's maximum: the kinds' indices never decrease.
List<BasePriorityRule[]> EveryList(World world)
{
    var lists = new List<BasePriorityRule[]>();

    void Build(int length, int from, List<int> kinds)
    {
        if (kinds.Count == length)
        {
            lists.Add(Rules(world, [.. kinds]));
            return;
        }

        for (int k = from; k < world.Kinds.Count; k++)
        {
            kinds.Add(k);
            Build(length, k, kinds);
            kinds.RemoveAt(kinds.Count - 1);
        }
    }

    for (int length = 1; length <= world.MaxLength; length++)
    {
        Build(length, 0, []);
    }

    return lists;
}

// Rule: Названные правила в сообщении об избыточности — over the lists of one world, with the marks of the list
// against the enumeration. The numbers of every redundancy message: rules above, ascending, each once; together
// enough (with only them above it the rule still gets no animal); each needed (without it an animal comes to it).
void Scan(World world, string part, IEnumerable<BasePriorityRule[]> lists)
{
    var count = 0;
    var differing = 0;
    var markExamples = new List<string>();
    var messages = 0;
    var wrong = 0;
    var numberExamples = new List<string>();

    foreach (var rules in lists)
    {
        count++;
        var problems = Whole(rules);
        var (redundant, exhausts) = Flags(problems, rules);
        var (trueRedundant, trueExhausts) = Truth(rules, world.Animals);
        var differs = false;

        for (int i = 0; i < rules.Length; i++)
        {
            if (!world.Outside(rules[i]))
            {
                // A rule with a twin carries the duplicate message alone, marked redundant or not: the enumeration expects nothing more of it.
                var twin = problems[i]?.Any(message => message.StartsWith(ASMKeys.ValidationDuplicate)) == true;
                var fault = twin && !exhausts[i] ? null : Fault(redundant[i], exhausts[i], trueRedundant[i], trueExhausts[i]);

                if (fault != null)
                {
                    differs = true;

                    if (markExamples.Count < 3)
                    {
                        markExamples.Add($"[{Text(world, rules)}] rule {i + 1} {fault}");
                    }
                }
            }

            foreach (var message in problems[i]?.Where(m => m.StartsWith(ASMKeys.ValidationRedundant)) ?? [])
            {
                messages++;
                var numbers = Numbers(message);
                var faults = new List<string>();

                if (numbers.Length == 0)
                {
                    faults.Add("names no rule");
                }

                if (!numbers.SequenceEqual(numbers.Distinct().OrderBy(n => n)))
                {
                    faults.Add($"not ascending or with repeats: {string.Join(", ", numbers)}");
                }

                if (numbers.Any(n => n < 1 || n > i))
                {
                    faults.Add($"names a rule that is not above: {string.Join(", ", numbers)}");
                }

                if (faults.Count == 0)
                {
                    // Enough by themselves: with only the named rules above it the rule still gets no animal.
                    var named = numbers.Select(n => n - 1).ToHashSet();
                    var kept = Enumerable.Range(0, i + 1).Where(j => j == i || named.Contains(j)).ToArray();

                    if (!Truth([.. kept.Select(j => rules[j])], world.Animals).redundant[^1])
                    {
                        faults.Add("not enough by themselves");
                    }

                    // Each one needed: without it an animal comes to the rule.
                    var spare = numbers.Where(number => Truth([.. kept.Where(j => j != number - 1).Select(j => rules[j])], world.Animals).redundant[^1]).ToArray();

                    if (spare.Length > 0)
                    {
                        faults.Add($"spare: {string.Join(", ", spare)}");
                    }
                }

                if (faults.Count > 0)
                {
                    wrong++;

                    if (numberExamples.Count < 3)
                    {
                        numberExamples.Add($"[{Text(world, rules)}] rule {i + 1}: {string.Join("; ", faults)}");
                    }
                }
            }
        }

        differing += differs ? 1 : 0;
    }

    Judge($"{world.Title}: the marks, {part}", differing == 0, $"{count} lists, {differing} with a difference{(markExamples.Count > 0 ? " — " + string.Join(" | ", markExamples) : "")}");
    Judge($"{world.Title}: named rules in a redundancy message, {part}", wrong == 0, $"{count} lists, {messages} messages, {wrong} wrong{(numberExamples.Count > 0 ? " — " + string.Join(" | ", numberExamples) : "")}");
}

// Rule: the sentences of the spec about training (Specs 2, 3, 5, 6): a list and what each of its rules is marked with.
void Sentence(string sentence, BasePriorityRule[] rules, bool[] redundant, bool[] exhausts)
{
    var (markedRedundant, markedExhausts) = Flags(Whole(rules));
    var ok = markedRedundant.SequenceEqual(redundant) && markedExhausts.SequenceEqual(exhausts);
    Judge(sentence, ok, $"[{Text(training, rules)}] — {Marks(markedRedundant, markedExhausts)}{(ok ? "" : $", expected {Marks(redundant, exhausts)}")}");
}

// Rule: Названные правила в сообщении об избыточности — a list as the spec names it.
void Names(string what, World world, int rule, int[] expected, params BasePriorityRule[] rules)
{
    var numbers = Whole(rules)[rule]?.Where(m => m.StartsWith(ASMKeys.ValidationRedundant)).SelectMany(Numbers).ToArray() ?? [];
    Judge(what, numbers.SequenceEqual(expected), $"[{Text(world, rules)}] — rule {rule + 1} names {string.Join(", ", numbers)}, expected {string.Join(", ", expected)}");
}

Console.WriteLine("--- the sentences of the spec about training");

Sentence("Spec 2: partially or fully above fully — the lower is redundant", Rules(training, 2, 3), [false, true], [false, false]);
Sentence("Spec 2: partially or fully above partially — the lower is redundant", Rules(training, 2, 1), [false, true], [false, false]);
Sentence("Spec 3: partially or fully above a learned skill — the lower is redundant", Rules(training, 2, 4), [false, true], [false, false]);
Sentence("Spec 3: fully above a learned skill — the lower is not covered", Rules(training, 3, 4), [false, false], [false, false]);
Sentence("Spec 3: a skill not learned above not trained — the lower is redundant", Rules(training, 5, 0), [false, true], [false, false]);
Sentence("Spec 3: not trained above a skill not learned — the lower is not covered", Rules(training, 0, 5), [false, false], [false, false]);
Sentence("Spec 5: partially after partially or fully — redundant", Rules(training, 2, 1), [false, true], [false, false]);
Sentence("Spec 6: [not trained, partially, fully] — rule 3 exhausts", Rules(training, 0, 1, 3), [false, false, false], [false, false, true]);
Sentence("Spec 6: [not trained, partially, fully, pregnant] — rule 3 exhausts, rule 4 unmarked", [.. Rules(training, 0, 1, 3), new PregnancyPriorityRule { has = true }], [false, false, false, false], [false, false, true, false]);

// Rule: пер-групповость (Spec 7) — a rule of another group above, between and below a training pair changes nothing
// in the pair and is itself unmarked.
var withPregnancy = 0;
var pregnancyDifferences = 0;

foreach (var (upper, lower) in new[] { (2, 4), (2, 5), (3, 4), (3, 5), (4, 2), (5, 2), (4, 3), (5, 3) })
{
    var (pairRedundant, pairExhausts) = Flags(Whole(Rules(training, upper, lower)));

    for (int place = 0; place < 3; place++)
    {
        withPregnancy++;
        var rules = new List<BasePriorityRule>(Rules(training, upper, lower));
        rules.Insert(place, new PregnancyPriorityRule { has = true });
        var (redundant, exhausts) = Flags(Whole([.. rules]));
        var trainingPlaces = Enumerable.Range(0, 3).Where(i => i != place).ToArray();
        var same = trainingPlaces.Select((at, t) => redundant[at] == pairRedundant[t] && exhausts[at] == pairExhausts[t]).All(v => v) && !redundant[place] && !exhausts[place];
        pregnancyDifferences += same ? 0 : 1;
    }
}

Judge("Spec 7: a pregnancy rule above, between and below a training pair changes nothing", pregnancyDifferences == 0, $"{withPregnancy} lists, {pregnancyDifferences} differing from the pair alone");

Console.WriteLine("--- the lists as the spec names them");

Names("the issue: [partially, partially or fully, learned X] — the third names the second alone", training, 2, [2], Rules(training, 1, 2, 4));
Names("the issue: [not trained, partially, partially or fully, learned X] — the fourth names the third alone", training, 3, [3], Rules(training, 0, 1, 2, 4));
Names("Spec 8: [wounded, lasting, has cut] — the third names the first two", injuries, 2, [1, 2], Rules(injuries, 6, 8, 0));
Names("Spec 8: [no cut, lasting, not wounded] — the third names the first two", injuries, 2, [1, 2], Rules(injuries, 1, 8, 7));
Names("Spec 8: [lasting, has missing body part] — the second names the first", injuries, 1, [1], Rules(injuries, 8, 4));
Names("Spec 5: [no inheritable, no non-inheritable positive, no non-inheritable negative, no trait] — the fourth names the first alone", traits, 3, [1],
    new TraitGeneralPriorityRule { has = false, type = TraitType.Both, inheritability = TraitInheritability.Inheritable },
    new TraitGeneralPriorityRule { has = false, type = TraitType.Positive, inheritability = TraitInheritability.NonInheritable },
    new TraitGeneralPriorityRule { has = false, type = TraitType.Negative, inheritability = TraitInheritability.NonInheritable },
    new TraitGeneralPriorityRule { has = false, type = TraitType.Both, inheritability = TraitInheritability.Both });

Console.WriteLine("--- every world against the enumeration");

foreach (var world in worlds)
{
    var count = world.Kinds.Count;
    var random = new Random(20261214);
    Scan(world, "every ordered pair", from a in Enumerable.Range(0, count) from b in Enumerable.Range(0, count) select Rules(world, a, b));
    Scan(world, $"every list of 1 to {world.MaxLength} rules", EveryList(world));
    Scan(world, $"random lists of {world.RandomMin} to {world.RandomMax} rules", Enumerable.Range(0, randomCount)
        .Select(_ => Rules(world, [.. Enumerable.Range(0, random.Next(world.RandomMin, world.RandomMax + 1)).Select(_ => random.Next(count))])));
}

Console.WriteLine($"{checks} checks, {failures} failures");
return Math.Min(255, failures);

sealed class World
{
    public required string Title { get; init; }
    public required List<(string Code, Func<BasePriorityRule> Make)> Kinds { get; init; }
    public required List<Pawn> Animals { get; init; }
    public required Func<BasePriorityRule, string> Name { get; init; }

    // A rule the group says nothing of: its marks are not compared with the enumeration.
    public Func<BasePriorityRule, bool> Outside { get; init; } = _ => false;

    public required int MaxLength { get; init; }
    public required int RandomMin { get; init; }
    public required int RandomMax { get; init; }
}
