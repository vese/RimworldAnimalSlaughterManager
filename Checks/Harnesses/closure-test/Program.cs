// Runs the mod's real SetClosureValidator over synthetic rule lists and prints, per rule, the closure problems:
// which rules the redundancy message names. The assemblies under test come from the AsmDir build property.
using ASM;
using RimWorld;
using Verse;

static class Program
{
    // ATS trait defs carry the prefix: the general rules and the closure look at such defs only.
    static HediffDef Trait(string defName, bool isBad = false) => new() { defName = "AnimalTrait_" + defName, isBad = isBad };

    static HediffDef Disease(string defName) => new() { defName = defName };

    static TrainableDef Skill(string defName) => new() { defName = defName };

    static string Describe(BasePriorityRule rule) => rule switch
    {
        TraitPriorityRule t => (t.has ? "Has " : "Not ") + t.trait?.defName,
        TraitGeneralPriorityRule g => $"Trait({g.type}, {(g.has ? "has" : "missing")})",
        DiseasePriorityRule d => (d.has ? "Sick with " : "Not sick with ") + d.disease?.defName,
        DiseaseAnyPriorityRule a => a.has ? "Sick with any" : "Healthy",
        TrainingPriorityRule s => (s.has ? "Learned " : "Not learned ") + s.trainable?.defName,
        TrainingGeneralPriorityRule t => "Training status " + t.type,
        _ => rule.GetType().Name,
    };

    static void Run(string title, params BasePriorityRule[] rules)
    {
        var context = new RuleValidationContext();

        for (var i = 0; i < rules.Length; i++)
        {
            context.Add(rules[i], i);
        }

        var problems = new List<string>();
        new SetClosureValidator().Validate(context, (index, text) => problems.Add($"  rule {index + 1} ({Describe(rules[index])}): {text}"));

        Console.WriteLine(title);
        Console.WriteLine(string.Join("; ", rules.Select((r, i) => $"{i + 1}={Describe(r)}")));

        foreach (var problem in problems)
        {
            Console.WriteLine(problem);
        }
    }

    static void Main()
    {
        // The list from the in-game check: rules 1-3 belong to other groups, the trait rules start at 4.
        Run("A. traits: pair Has/Not Charismatic (8, 10) above other trait rules",
            new DiseasePriorityRule { has = true, disease = Disease("Malaria") },
            new DiseasePriorityRule { has = true, disease = Disease("Malaria") },
            new TrainingPriorityRule { has = false, trainable = Skill("Tameness") },
            new TraitPriorityRule { has = true, trait = Trait("Ancient one") },
            new TraitPriorityRule { has = true, trait = Trait("Attentive") },
            new TraitPriorityRule { has = false, trait = Trait("Champion layer") },
            new TraitPriorityRule { has = true, trait = Trait("Broody") },
            new TraitPriorityRule { has = true, trait = Trait("Charismatic") },
            new TraitPriorityRule { has = true, trait = Trait("Alpha") },
            new TraitPriorityRule { has = false, trait = Trait("Charismatic") },
            new TraitPriorityRule { has = true, trait = Trait("Cuddly") },
            new TraitPriorityRule { has = false, trait = Trait("Cuddly") },
            new TraitPriorityRule { has = false, trait = Trait("Docile") },
            new TraitPriorityRule { has = false, trait = Trait("Charging bull") });

        Run("B1. health: three claimers, two needed (has flu + not flu)",
            new DiseasePriorityRule { has = true, disease = Disease("Flu") },
            new DiseasePriorityRule { has = true, disease = Disease("Plague") },
            new DiseasePriorityRule { has = false, disease = Disease("Flu") },
            new DiseasePriorityRule { has = true, disease = Disease("Malaria") });

        Run("B2. health: any one 'not sick with X' covers Healthy",
            new DiseasePriorityRule { has = false, disease = Disease("Flu") },
            new DiseasePriorityRule { has = false, disease = Disease("Plague") },
            new DiseaseAnyPriorityRule { has = false });

        Run("B3. health: unchanged single-closer cases",
            new DiseaseAnyPriorityRule { has = true },
            new DiseasePriorityRule { has = true, disease = Disease("Flu") },
            new DiseaseAnyPriorityRule { has = true });

        Run("C1. training: three skill claimers, two needed",
            new TrainingPriorityRule { has = false, trainable = Skill("Tameness") },
            new TrainingPriorityRule { has = true, trainable = Skill("Obedience") },
            new TrainingPriorityRule { has = true, trainable = Skill("Tameness") },
            new TrainingPriorityRule { has = true, trainable = Skill("Hauling") });

        Run("C2. training: general rule after the Tameness pair (both needed)",
            new TrainingPriorityRule { has = false, trainable = Skill("Tameness") },
            new TrainingPriorityRule { has = true, trainable = Skill("Tameness") },
            new TrainingGeneralPriorityRule { type = TrainingGeneralType.PartialOrFull });

        Run("C3. training: all three statuses claimed (unchanged)",
            new TrainingGeneralPriorityRule { type = TrainingGeneralType.None },
            new TrainingGeneralPriorityRule { type = TrainingGeneralType.Partial },
            new TrainingGeneralPriorityRule { type = TrainingGeneralType.Full },
            new TrainingPriorityRule { has = true, trainable = Skill("Tameness") });

        Run("D. no redundancy",
            new TraitPriorityRule { has = true, trait = Trait("Charismatic") },
            new TraitPriorityRule { has = true, trait = Trait("Cuddly") });
    }
}
