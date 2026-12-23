using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using LudeonTK;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Developer actions of the in-game check of the genetic traits of Animal Genetics (Checks/lua/genetic-trait-slaughter.lua):
/// three cows with known values of every genetic trait the mod counts — 70 %, 100 % and 130 % of the norm — a case of
/// the mod's settings for their kind, and what the slaughter list made of it, written to the log line by line: the
/// values read back, the game's list, and the lines of the engine's own journal of the choice. Developer menu: ASM /
/// Genetic trait slaughter check: &lt;case&gt;; a developer action only — nothing of the player's interface.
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

    // The dash the journal writes between an animal's name and its facts.
    private const char JournalDash = '\u2014';

    // The journal as the engine hands it to the mod's log helper — the summary line first, the lines under it — caught by
    // a postfix on the helper; the postfix is put on at the first ask and left.
    private static string? capturedLogText;
    private static bool logCapturePatched;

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

    // What the game's list made of the case, and the engine's journal of the choice, line by line — the journal itself
    // first goes to the game's log, its first line without the map's name.
    private static void Report(Map map, string caseName, List<Pawn> animals)
    {
        var settings = map.GetComponent<ASM_MapComp>().settings;
        var mgr = map.autoSlaughterManager;
        var log = new SlaughterSelectionLog(true, null);

        capturedLogText = null;
        SlaughterListBuilder.Build(map.mapPawns.SpawnedColonyAnimals, settings, mgr, log);

        var slaughterList = mgr.AnimalsToSlaughter;
        var culled = animals.Where(slaughterList.Contains).Select(animal => animal.LabelShort).ToList();
        var kept = animals.Where(animal => !slaughterList.Contains(animal)).Select(animal => animal.LabelShort).ToList();
        int other = map.mapPawns.SpawnedColonyAnimals.Count(pawn => pawn.def == animals[0].def && !animals.Contains(pawn));

        LogHelper.Message(null, "gt-check " + caseName + ": list " + GetNames(culled) + " | kept " + GetNames(kept) + " | other " + other);

        // Diagnostics the check does not compare: the game's list in its own order, and the other animals of the player's
        // on the map — the journal's summary counts them too ("N of M animals").
        LogHelper.Message(null, "gt-check " + caseName + ": game list " +
            GetNames(slaughterList.Where(animals.Contains).Select(animal => animal.LabelShort).ToList()));
        LogHelper.Message(null, "gt-check " + caseName + ": other animals " +
            GetNames(map.mapPawns.SpawnedColonyAnimals.Where(pawn => !animals.Contains(pawn))
                .Select(pawn => pawn.def.defName + " (" + pawn.LabelShort + ")").ToList()));

        var head = GetJournalHeadLine();

        if (head != null)
        {
            LogHelper.Message(null, "gt-check " + caseName + ": journal " + head);
        }

        foreach (var line in GetJournalLines(log))
        {
            LogHelper.Message(null, "gt-check " + caseName + ": journal " + line);
        }
    }

    // The journal the engine collected for this build: its own text, nothing assembled here. The engine keeps its lines
    // in a private field, read as they are — the engine's assembly is not the check's to change. A line goes to the
    // check without its indentation, and the dash between an animal's name and its facts as a hyphen: the text of a
    // scenario is ASCII. The game's log holds the journal exactly as it was written.
    private static List<string> GetJournalLines(SlaughterSelectionLog log)
    {
        var lines = new List<string>();
        var builder = (StringBuilder?)typeof(SlaughterSelectionLog).GetField("lines", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(log);

        if (builder == null)
        {
            return lines;
        }

        foreach (var line in builder.ToString().Split('\n'))
        {
            string text = line.Trim().Replace(JournalDash, '-');

            if (text.Length > 0)
            {
                lines.Add(text);
            }
        }

        return lines;
    }

    // The first line of the journal as the engine wrote it — "Slaughter list: <summary>": the summary is an argument of
    // the engine's write and the journal keeps only the lines under it, so the text is taken from what the engine hands
    // to the mod's log helper: one message, the summary first. Cut like the other lines; its dash, if any, as a hyphen.
    private static string? GetJournalHeadLine()
    {
        if (!logCapturePatched)
        {
            new Harmony("vesilya.animalslaughtermanager.ag.check").Patch(
                AccessTools.Method(typeof(LogHelper), nameof(LogHelper.Message), new[] { typeof(Map), typeof(string) }),
                postfix: new HarmonyMethod(typeof(GeneticTraitSlaughterCheckActions), nameof(CaptureLogText)));
            logCapturePatched = true;
        }

        return capturedLogText == null ? null : capturedLogText.Split('\n')[0].Trim().Replace(JournalDash, '-');
    }

    private static void CaptureLogText(Map map, string text) => capturedLogText = text;

    // The names of the list, by comma; "none" when there are none.
    private static string GetNames(List<string> names) => names.Count == 0 ? "none" : string.Join(", ", names);
}
