using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using LudeonTK;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Developer actions of the in-game check of the genetic traits of Animal Genetics (Checks/lua/genetic-trait-slaughter.lua):
/// three cows with known values of every genetic trait the mod counts — 70 %, 100 % and 130 % of the norm — a case of
/// the mod's settings for their kind, and what the slaughter list made of it, written to the log line by line. Developer
/// menu: ASM / Genetic trait slaughter check: &lt;case&gt;; a developer action only — nothing of the player's interface.
/// </summary>
internal static class GeneticTraitSlaughterCheckActions
{
    private const string LowName = "asmgt low";
    private const string NormName = "asmgt norm";
    private const string HighName = "asmgt high";

    // The shares of the norm two of the animals get: below the threshold and above it; the third stays at it.
    private const float LowShare = 0.7f;
    private const float HighShare = 1.3f;

    // Their ages in years, fixed: the age is the last tie-breaker of a bucket and the journal line of an animal carries
    // it. The animal at the threshold is the oldest — the signals must cut the 70 % one before it.
    private const float LowAge = 2f;
    private const float HighAge = 3f;
    private const float NormAge = 4f;

    [DebugAction("ASM", "Genetic trait slaughter check: rules", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunRules() => Run("rules");

    [DebugAction("ASM", "Genetic trait slaughter check: protect", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunProtect() => Run("protect");

    [DebugAction("ASM", "Genetic trait slaughter check: cull", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunCull() => Run("cull");

    [DebugAction("ASM", "Genetic trait slaughter check: signals", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunSignals() => Run("signals");

    // An action stands alone: it finds or makes its animals, writes their values again, sets its case whole — whatever
    // the action before left — and reports. The lines are the same for the same state: the bridge of the check compares
    // whole lines.
    private static void Run(string caseName)
    {
        var map = Find.CurrentMap;

        if (map == null)
        {
            LogHelper.Message(null, "gt-check " + caseName + ": no current map");
            return;
        }

        var kind = ThingDefOf.Cow;
        var animals = new List<Pawn>
        {
            GetAnimal(map, kind, LowName, LowAge, LowShare),
            GetAnimal(map, kind, NormName, NormAge, 1f),
            GetAnimal(map, kind, HighName, HighAge, HighShare),
        };

        // The case's rules go by the first genetic trait of the mod: counted for every animal.
        var geneticTrait = AgApi.GetGeneticTraits().FirstOrDefault();

        if (geneticTrait == null)
        {
            LogHelper.Message(null, "gt-check " + caseName + ": Animal Genetics counts no genetic trait");
            return;
        }

        // The values as the rules read them, read back after the writing.
        var values = new StringBuilder("gt-check: values");

        foreach (var animal in animals)
        {
            string value = AgApi.TryGetGeneticTraitValue(animal, geneticTrait, out var read)
                ? read.ToString("0.###", CultureInfo.InvariantCulture)
                : "none";

            values.Append(" | ").Append(animal.LabelShort).Append(' ').Append(value);
        }

        LogHelper.Message(null, values.ToString());

        SetCase(map, kind, geneticTrait, caseName);
        Report(map, caseName, animals);
    }

    // The animal of the check by its name: the one an action before spawned, or a new one — a cow of the player's, a
    // female, tame as the game makes an animal of the player's. Its age and values are written on every call.
    private static Pawn GetAnimal(Map map, ThingDef kind, string name, float ageYears, float share)
    {
        var pawn = map.mapPawns.AllPawnsSpawned.FirstOrDefault(p => p.def == kind && p.Name is NameSingle single && single.Name == name);

        if (pawn == null)
        {
            pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind.race.AnyPawnKind, Faction.OfPlayer, canGeneratePawnRelations: false, allowPregnant: false));
            pawn.gender = Gender.Female;
            pawn.Name = new NameSingle(name);
            GenSpawn.Spawn(pawn, CellFinder.RandomClosewalkCellNear(map.Center, map, 8), map);
        }

        pawn.ageTracker.AgeBiologicalTicks = (long)(ageYears * GenDate.TicksPerYear);
        WriteValues(pawn, share);
        return pawn;
    }

    // Every genetic trait the mod counts for the animal gets the share of the norm: the signals are the mean over all of
    // them, so random other values would leave the order of two animals to chance. The yield one has no meaning for a
    // kind with nothing to gather — as the signals count them.
    private static void WriteValues(Pawn pawn, float share)
    {
        foreach (var geneticTrait in AgApi.GetGeneticTraits())
        {
            if (AgApi.IsYieldGeneticTrait(geneticTrait) && !AgApi.IsGatherable(pawn.def))
            {
                continue;
            }

            AgApi.TrySetGeneticTraitValue(pawn, geneticTrait, share);
        }
    }

    // The kind's settings hold the case's own lists and nothing of an action before; the game's config of the kind gets
    // the case's limits and every flag that lets an animal be a candidate.
    private static void SetCase(Map map, ThingDef kind, StatDef geneticTrait, string caseName)
    {
        var settings = map.GetComponent<ASM_MapComp>().settings;
        var kindSettings = settings.GetKindSettings(kind);

        kindSettings.prioritySettings.Reset();
        kindSettings.specialRules.Reset();

        switch (caseName)
        {
            case "rules":
                // Both rules of one list, the top = keep: the animal above the threshold ranks first, the one below it
                // last, the one at it matches neither.
                kindSettings.prioritySettings.Add(RuleBucket.AdultFemale, new GeneticTraitPriorityRule { geneticTrait = geneticTrait, above = true });
                kindSettings.prioritySettings.Add(RuleBucket.AdultFemale, new GeneticTraitPriorityRule { geneticTrait = geneticTrait, above = false });
                break;

            case "protect":
                // Up to two are kept by the value above the threshold — the one animal that meets it.
                kindSettings.specialRules.protectRules.Add(new List<IProtectRule>
                {
                    new ConditionProtectRule { condition = new GeneticTraitCondition { geneticTrait = geneticTrait, above = true }, keepCount = 2 },
                });
                break;

            case "cull":
                // The animal below the threshold is culled by the rule alone, whatever the limits.
                kindSettings.specialRules.forceCullRules.Add(new List<ISpecialRule>
                {
                    new ConditionCullRule { condition = new GeneticTraitCondition { geneticTrait = geneticTrait, above = false } },
                });
                break;

            default:
                // No rule tells the animals apart, but one is needed all the same: without a setting of the mod's the
                // game's own list stands, ordered by the age alone. Every animal is above 0 % — one rank for all three.
                kindSettings.prioritySettings.Add(RuleBucket.AdultFemale, new GeneticTraitPriorityRule { geneticTrait = geneticTrait, above = true, threshold = 0f });
                break;
        }

        var config = map.autoSlaughterManager.configs.FirstOrDefault(c => c != null && c.animal == kind);

        if (config == null)
        {
            config = new AutoSlaughterConfig { animal = kind };
            map.autoSlaughterManager.configs.Add(config);
        }

        config.maxTotal = -1;
        config.maxMales = -1;
        config.maxMalesYoung = -1;
        config.maxFemalesYoung = -1;
        config.maxFemales = caseName == "rules" || caseName == "protect" ? 1 : caseName == "signals" ? 2 : -1;
        config.allowSlaughterBonded = true;
        config.allowSlaughterPregnant = true;

        SettingsChangeTracker.Raise();
    }

    // What the game's list made of the case, and the journal's facts of each animal in the form the check compares:
    // without the journal's indentation and its ways with numbers. The journal itself goes to the game's log too, its
    // first line without the map's name.
    private static void Report(Map map, string caseName, List<Pawn> animals)
    {
        var settings = map.GetComponent<ASM_MapComp>().settings;
        var mgr = map.autoSlaughterManager;

        SlaughterListBuilder.Build(map.mapPawns.SpawnedColonyAnimals, settings, mgr, new SlaughterSelectionLog(true, null));

        var slaughterList = mgr.AnimalsToSlaughter;
        var culled = animals.Where(slaughterList.Contains).Select(animal => animal.LabelShort).ToList();
        var kept = animals.Where(animal => !slaughterList.Contains(animal)).Select(animal => animal.LabelShort).ToList();
        int other = map.mapPawns.SpawnedColonyAnimals.Count(pawn => pawn.def == animals[0].def && !animals.Contains(pawn));

        LogHelper.Message(null, "gt-check " + caseName + ": list " + GetNames(culled) + " | kept " + GetNames(kept) + " | other " + other);

        var rules = settings.GetKindSettings(animals[0].def).prioritySettings.Get(RuleBucket.AdultFemale);

        foreach (var animal in animals)
        {
            string outcome = slaughterList.Contains(animal) ? "culled" : "kept";

            LogHelper.Message(null, "gt-check " + caseName + ": journal " + animal.LabelShort + " - " + GetRank(animal, rules) +
                "; signals: " + GetSignalsLine(animal) + "; " + outcome);
        }

        var protectedAnimals = settings.GetKindSettings(animals[0].def).specialRules.protectRules.rules
            .SelectMany(rule => rule.SelectProtected(animals)).ToList();

        LogHelper.Message(null, "gt-check " + caseName + ": summary " + culled.Count + " of " + animals.Count + "; protected " + protectedAnimals.Count + " by rules");
    }

    // The animal's rank as the journal shows it: by the first rule of the bucket's list it matches, relative to the
    // list's length; "1 (no rule)" without a matching one, "1 (no rules)" without a list.
    private static string GetRank(Pawn animal, List<BasePriorityRule> rules)
    {
        if (rules.Count == 0)
        {
            return "1 (no rules)";
        }

        int first = rules.FindIndex(rule => rule.Matches(animal));

        if (first < 0)
        {
            return "1 (no rule)";
        }

        return ((float)first / rules.Count).ToString("0.###", CultureInfo.InvariantCulture) + " (rule " + (first + 1) + " of " + rules.Count + ")";
    }

    // The animal's signal as the journal shows it: the mean of the sources' values, each one's part under its name.
    private static string GetSignalsLine(Pawn animal)
    {
        var sources = ServiceRegistry.GetServices<IPawnSlaughterSignals>();
        var parts = new List<string>();
        float sum = 0f;

        foreach (var source in sources)
        {
            float value = Math.Max(-1f, Math.Min(1f, source.GetSignals(animal))) + 0f;
            sum += value;
            parts.Add(source.Name + " " + value.ToString("0.00", CultureInfo.InvariantCulture));
        }

        float signal = sources.Count == 0 ? 0f : sum / sources.Count;

        return signal.ToString("0.00", CultureInfo.InvariantCulture) + (parts.Count == 0 ? "" : " (" + string.Join(", ", parts) + ")");
    }

    // The names of the list, by comma; "none" when there are none.
    private static string GetNames(List<string> names) => names.Count == 0 ? "none" : string.Join(", ", names);
}
