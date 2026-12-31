using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// Developer actions of the in-game check of the genetic traits of Animal Genetics (Checks/lua/genetic-trait-slaughter.lua):
/// three cows with known values of every genetic trait the mod counts — 70 %, 100 % and 130 % of the norm — a case of
/// the mod's settings for their kind, and what the slaughter list made of it, written to the log line by line: the
/// values read back, the game's list, and the lines of the engine's own journal of the choice. Developer menu: ASM /
/// Genetic trait slaughter check: &lt;case&gt;; a developer action only — nothing of the player's interface.
/// A case replaces the kind's settings of the map and the game's config of the kind. Before the first change on a map
/// the actions keep what was there — once per map — and "Genetic trait slaughter check: restore" puts it back, takes
/// out the animals the check made, and forgets what was kept: the next case keeps the map afresh. A case stands back,
/// changing nothing, without the mod's genetic traits or while the map has an animal of the kind the check did not make.
/// An animal of anyone's that merely carries a name of the check is not touched: the actions know their own animals.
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

    // The engine's journal as the game's log got it: the message of the engine's own write — the summary line first, the
    // lines under it. The summary is an argument of the engine's write and the journal keeps only the lines under it, so
    // the whole of the journal is read from the message. The tag of both is the helper's alone: the lines are made by
    // it, as lines about no map are — this build is called without a map.
    private static readonly string ModTag = LogHelper.GetLine(null, string.Empty);
    private static readonly string JournalHead = ModTag + "Slaughter list: ";
    private static string? capturedLogText;

    /// <summary>
    /// What the check changes on a map, as it was before its first change there: the kind's priority rules of every
    /// bucket and its special lists, the game's config of the kind, and the animals the check made itself.
    /// </summary>
    private sealed class MapState
    {
        public bool HadKindSettings;
        public Dictionary<RuleBucket, List<BasePriorityRule>> PriorityRules = new();
        public List<IProtectRule> ProtectRules = new();
        public List<ISpecialRule> ForceCullRules = new();
        public int MaxTotal;
        public int MaxMales;
        public int MaxMalesYoung;
        public int MaxFemales;
        public int MaxFemalesYoung;
        public bool AllowSlaughterBonded;
        public bool AllowSlaughterPregnant;

        /// <summary>The game's config of the kind as it was; null when the kind had none.</summary>
        public AutoSlaughterConfig? Config;

        /// <summary>The config the check made itself — the kind had none; restore takes it out.</summary>
        public AutoSlaughterConfig? CreatedConfig;

        public Pawn?[] Animals = new Pawn?[3];
    }

    // One per map, for as long as the map lives: nothing of a map that is gone is held.
    private static readonly ConditionalWeakTable<Map, MapState> States = new();

    [DebugAction("ASM", "Genetic trait slaughter check: rules", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunRules() => Run("rules");

    [DebugAction("ASM", "Genetic trait slaughter check: protect", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunProtect() => Run("protect");

    [DebugAction("ASM", "Genetic trait slaughter check: cull", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunCull() => Run("cull");

    [DebugAction("ASM", "Genetic trait slaughter check: signals", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunSignals() => Run("signals");

    [DebugAction("ASM", "Genetic trait slaughter check: restore", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunRestore()
    {
        var map = Find.CurrentMap;

        if (map == null)
        {
            LogHelper.Message(null, "gt-check restore: no current map");
            return;
        }

        Restore(map, ThingDefOf.Cow);
    }

    // An action stands alone: it finds or makes its animals, writes their values again, sets its case whole — whatever
    // the action before left — and reports. The lines are the same for the same state: the bridge of the check compares
    // whole lines. What the map had before the first case is kept before anything on it is changed.
    private static void Run(string caseName)
    {
        var map = Find.CurrentMap;

        if (map == null)
        {
            LogHelper.Message(null, "gt-check " + caseName + ": no current map");
            return;
        }

        var kind = ThingDefOf.Cow;

        // The case's rules go by the first genetic trait of the mod: counted for every animal. Without it — the mod is
        // off or counts nothing — the case stands back before anything on the map is touched.
        var geneticTrait = AgApi.GetGeneticTraits().FirstOrDefault();

        if (geneticTrait == null)
        {
            LogHelper.Message(null, "gt-check " + caseName + ": Animal Genetics counts no genetic trait");
            return;
        }

        // The case's limits count every animal of the kind the map's slaughter list is built of, the player's own
        // included, and restore cannot bring back what the game slaughtered of them: the case stands back while the map
        // has one the check did not make. It stands back before anything is changed and before the state is kept — the
        // line tells what the map holds, and nothing is saved for restore.
        States.TryGetValue(map, out var kept);
        int foreign = GetForeignCount(map, kind, kept);

        if (foreign > 0)
        {
            LogHelper.Message(null, "gt-check " + caseName + ": refused - " + foreign +
                (foreign == 1 ? " animal of the kind on the map is" : " animals of the kind on the map are") + " not the check's own | " + DescribeKind(map, kind));
            return;
        }

        var state = GetState(map, kind);
        var animals = new List<Pawn>
        {
            GetAnimal(map, kind, state, 0, LowName, LowAge, LowShare),
            GetAnimal(map, kind, state, 1, NormName, NormAge, 1f),
            GetAnimal(map, kind, state, 2, HighName, HighAge, HighShare),
        };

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
        LogHelper.Message(null, "gt-check " + caseName + ": the kind's settings of this map are the case's own until \"Genetic trait slaughter check: restore\"");
    }

    // The state of the map before the check's first change: taken once per map — the cases rewrite each other's test
    // state, never what is kept here. The rules are copies; the config is remembered by what it held.
    private static MapState GetState(Map map, ThingDef kind)
    {
        if (States.TryGetValue(map, out var state))
        {
            return state;
        }

        state = new MapState();
        var settings = map.GetComponent<ASM_MapComp>().settings;

        if (settings.kindSettings.TryGetValue(kind, out var kindSettings) && kindSettings != null)
        {
            state.HadKindSettings = true;

            foreach (var (bucket, ruleSet) in kindSettings.prioritySettings.ruleSets)
            {
                var rules = ruleSet.rules ?? new List<BasePriorityRule>();
                state.PriorityRules[bucket] = rules.Where(rule => rule != null).Select(rule => rule.Clone()).ToList();
            }

            state.ProtectRules = kindSettings.specialRules.protectRules.rules.Where(rule => rule != null).Select(rule => (IProtectRule)rule.Copy()).ToList();
            state.ForceCullRules = kindSettings.specialRules.forceCullRules.rules.Where(rule => rule != null).Select(rule => rule.Copy()).ToList();
        }

        state.Config = map.autoSlaughterManager.configs.FirstOrDefault(config => config != null && config.animal == kind);

        if (state.Config != null)
        {
            state.MaxTotal = state.Config.maxTotal;
            state.MaxMales = state.Config.maxMales;
            state.MaxMalesYoung = state.Config.maxMalesYoung;
            state.MaxFemales = state.Config.maxFemales;
            state.MaxFemalesYoung = state.Config.maxFemalesYoung;
            state.AllowSlaughterBonded = state.Config.allowSlaughterBonded;
            state.AllowSlaughterPregnant = state.Config.allowSlaughterPregnant;
        }

        States.Add(map, state);
        return state;
    }

    // The animal of the check by its place: the one the check made on this map before — by the check's own memory, never
    // by a name, which an animal of anyone's may carry — or a new one, a cow of the player's, a female, tame as the game
    // makes an animal of the player's. Its age and values are written on every call.
    private static Pawn GetAnimal(Map map, ThingDef kind, MapState state, int place, string name, float ageYears, float share)
    {
        var pawn = state.Animals[place];

        if (pawn == null || pawn.Destroyed || !map.mapPawns.AllPawnsSpawned.Contains(pawn))
        {
            pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind.race.AnyPawnKind, Faction.OfPlayer, canGeneratePawnRelations: false, allowPregnant: false));
            pawn.gender = Gender.Female;
            pawn.Name = new NameSingle(name);
            GenSpawn.Spawn(pawn, CellFinder.RandomClosewalkCellNear(map.Center, map, 8), map);
            state.Animals[place] = pawn;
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
    // the case's limits and every flag that lets an animal be a candidate. A config the check makes itself is remembered
    // as its own: restore takes it out.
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
            GetState(map, kind).CreatedConfig = config;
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

    // The map as it was before the check's first change on it: the animals the check made go, the kind's rules and special
    // lists come back, the game's config of the kind gets back what it held — or goes, when the check made it. Then the
    // map is told, and the state is forgotten: a case after this one keeps the map afresh. Whatever became of it, the
    // lines say what the map holds now.
    private static void Restore(Map map, ThingDef kind)
    {
        var settings = map.GetComponent<ASM_MapComp>().settings;
        var mgr = map.autoSlaughterManager;
        bool restored = States.TryGetValue(map, out var state);

        if (restored && state != null)
        {
            // First the animals: destroying one tells the game's manager itself.
            foreach (var pawn in state.Animals)
            {
                if (pawn != null && !pawn.Destroyed)
                {
                    pawn.Destroy();
                }
            }

            if (state.HadKindSettings || settings.kindSettings.TryGetValue(kind, out _))
            {
                var kindSettings = settings.GetKindSettings(kind);

                foreach (var (bucket, rules) in state.PriorityRules)
                {
                    if (kindSettings.prioritySettings.ruleSets.TryGetValue(bucket, out var ruleSet))
                    {
                        ruleSet.ReplaceAll(rules);
                    }
                }

                kindSettings.specialRules.Reset();

                if (state.HadKindSettings)
                {
                    kindSettings.specialRules.protectRules.Add(state.ProtectRules);
                    kindSettings.specialRules.forceCullRules.Add(state.ForceCullRules);
                }
                else
                {
                    // The kind had no settings of the mod's: the ones the check made go whole, emptied first for whoever
                    // still holds them.
                    kindSettings.prioritySettings.Reset();
                    settings.kindSettings.Remove(kind);
                }
            }

            if (state.Config != null)
            {
                if (!mgr.configs.Contains(state.Config))
                {
                    mgr.configs.Add(state.Config);
                }

                state.Config.maxTotal = state.MaxTotal;
                state.Config.maxMales = state.MaxMales;
                state.Config.maxMalesYoung = state.MaxMalesYoung;
                state.Config.maxFemales = state.MaxFemales;
                state.Config.maxFemalesYoung = state.MaxFemalesYoung;
                state.Config.allowSlaughterBonded = state.AllowSlaughterBonded;
                state.Config.allowSlaughterPregnant = state.AllowSlaughterPregnant;
            }

            if (state.CreatedConfig != null && state.CreatedConfig != state.Config)
            {
                mgr.configs.Remove(state.CreatedConfig);
            }
        }

        SettingsChangeTracker.Raise();
        mgr.Notify_ConfigChanged();

        var (priority, protect, cull) = CountRules(settings.kindSettings.TryGetValue(kind, out var held) && held != null ? held : null);
        var configNow = mgr.configs.FirstOrDefault(config => config != null && config.animal == kind);
        int made = restored && state != null ? state.Animals.Count(pawn => pawn != null && !pawn.Destroyed && map.mapPawns.AllPawnsSpawned.Contains(pawn)) : 0;
        int named = map.mapPawns.AllPawnsSpawned.Count(pawn => pawn.def == kind && IsNamedOfTheCheck(pawn));

        LogHelper.Message(null, "gt-check restore: state " + (restored ? "restored" : "nothing saved") + " | priority " + priority + " | protect " + protect + " | cull " + cull);
        // The config as it is now, and as the state keeps it — what it held before the check's first change. The game
        // itself gives every kind of animal a config: the manager's constructor does (AutoSlaughterManager — a call of
        // TryPopulateMissingAnimals) and its ExposeData repeats after a load. On any map the kind had one before the
        // check, and restore gives it back what it held.
        string before = !restored || state == null ? "nothing saved" : state.Config == null ? "none" : DescribeSavedConfig(state);

        LogHelper.Message(null, "gt-check restore: config " + (configNow == null ? "none" : DescribeConfig(configNow)) + " | before " + before);
        LogHelper.Message(null, "gt-check restore: game list " + GetNames(mgr.AnimalsToSlaughter.Where(pawn => pawn.def == kind).Select(pawn => pawn.LabelShort).ToList()));
        LogHelper.Message(null, "gt-check restore: animals " + made + " | named " + named);

        // The state is forgotten only now, with the lines written: a case after this one keeps the map afresh.
        States.Remove(map);
    }

    // Whether the animal carries one of the check's names — of anyone's: counted by restore, never taken by a case.
    private static bool IsNamedOfTheCheck(Pawn pawn) =>
        pawn.Name is NameSingle single && (single.Name == LowName || single.Name == NormName || single.Name == HighName);

    // The animals the map's slaughter list is built of — the player's spawned animals, as the engine's own build takes
    // them — of the kind, less the animals the check made itself (the state's; none without a state).
    private static int GetForeignCount(Map map, ThingDef kind, MapState? state)
    {
        var own = state?.Animals;

        return map.mapPawns.SpawnedColonyAnimals.Count(pawn => pawn.def == kind && (own == null || !own.Contains(pawn)));
    }

    // The kind's rules of the map by count: the priority rules of every bucket and both special lists; none without settings.
    private static (int Priority, int Protect, int Cull) CountRules(KindSettings? kindSettings) =>
        kindSettings == null ? (0, 0, 0) : (
            kindSettings.prioritySettings.ruleSets.Values.Sum(ruleSet => ruleSet.rules?.Count ?? 0),
            kindSettings.specialRules.protectRules.rules.Count,
            kindSettings.specialRules.forceCullRules.rules.Count);

    // The kind's settings and the game's config of the kind as the map holds them now — of a refusal, to tell that
    // nothing was changed.
    private static string DescribeKind(Map map, ThingDef kind)
    {
        var (priority, protect, cull) = CountRules(map.GetComponent<ASM_MapComp>().settings.kindSettings.TryGetValue(kind, out var held) && held != null ? held : null);
        var config = map.autoSlaughterManager.configs.FirstOrDefault(candidate => candidate != null && candidate.animal == kind);

        return "priority " + priority + " | protect " + protect + " | cull " + cull + " | config " + (config == null ? "none" : DescribeConfig(config));
    }

    private static string DescribeConfig(AutoSlaughterConfig config) =>
        DescribeConfigValues(config.maxTotal, config.maxMales, config.maxMalesYoung, config.maxFemales, config.maxFemalesYoung, config.allowSlaughterBonded, config.allowSlaughterPregnant);

    // The game's config of the kind as the state keeps it — what it held before the check's first change.
    private static string DescribeSavedConfig(MapState state) =>
        DescribeConfigValues(state.MaxTotal, state.MaxMales, state.MaxMalesYoung, state.MaxFemales, state.MaxFemalesYoung, state.AllowSlaughterBonded, state.AllowSlaughterPregnant);

    private static string DescribeConfigValues(int maxTotal, int maxMales, int maxMalesYoung, int maxFemales, int maxFemalesYoung, bool bonded, bool pregnant) =>
        "total " + maxTotal + ", males " + maxMales + ", males young " + maxMalesYoung + ", females " + maxFemales +
        ", females young " + maxFemalesYoung + ", bonded " + bonded + ", pregnant " + pregnant;

    // What the game's list made of the case, and the engine's journal of the choice, line by line — the journal itself
    // first goes to the game's log as one message, without the map's name in its first line.
    private static void Report(Map map, string caseName, List<Pawn> animals)
    {
        var settings = map.GetComponent<ASM_MapComp>().settings;
        var mgr = map.autoSlaughterManager;
        var log = new SlaughterSelectionLog(true, null);

        // The journal's first line comes from the game's log callback: LogHelper.Message goes through Log.Message, and the
        // callback is on only around the engine's build, so nothing else gets in.
        capturedLogText = null;

        try
        {
            Application.logMessageReceived += CaptureLogText;
            SlaughterListBuilder.Build(map.mapPawns.SpawnedColonyAnimals, settings, mgr, log);
        }
        finally
        {
            Application.logMessageReceived -= CaptureLogText;
        }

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

        // The journal as the game's log got it, line by line — the message of the engine's write, unaltered: a line goes to
        // the check without its indentation, and the dash between an animal's name and its facts as a hyphen: the text of
        // a scenario is ASCII. The summary line is the message's first line; the lines under it are the journal's own.
        if (capturedLogText != null)
        {
            string[] journalLines = capturedLogText.Split('\n');

            for (int i = 0; i < journalLines.Length; i++)
            {
                string text = journalLines[i].Trim().Replace(JournalDash, '-');

                if (text.Length == 0)
                {
                    continue;
                }

                LogHelper.Message(null, "gt-check " + caseName + ": journal " + (i == 0 ? text.Substring(ModTag.Length) : text));
            }
        }
    }

    // The engine's journal only: its message starts with the mod's tag and the engine's own words — with a map the map's
    // name would stand between them, and this build is called without a map.
    private static void CaptureLogText(string condition, string stackTrace, LogType type)
    {
        if (condition.StartsWith(JournalHead, StringComparison.Ordinal))
        {
            capturedLogText = condition;
        }
    }

    // The names of the list, by comma; "none" when there are none.
    private static string GetNames(List<string> names) => names.Count == 0 ? "none" : string.Join(", ", names);
}
