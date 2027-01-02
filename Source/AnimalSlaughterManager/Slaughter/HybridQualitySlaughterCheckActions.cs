using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// Developer actions of the in-game check of the hybrid quality of Vanilla Genetics Expanded (Checks/lua/hybrid-quality-slaughter.lua):
/// hybrids of the mod with a known quality each — «asmhq poor», «asmhq norm» and «asmhq good» — a case of the mod's settings
/// for their kind, and what the slaughter list made of it, written to the log. Developer menu: ASM / Hybrid quality slaughter
/// check: &lt;case&gt;; a developer action only — nothing of the player's interface. The cases: rules — the rule «below normal»
/// at the top of the adult females' list, one female kept; protect — the condition «not below normal» of the protection,
/// keep 1; cull — the condition «below normal» of the force-cull; sexless — the mecha hybrid, a kind without sexes, the
/// rule «below normal» at the top of its adults' list. Without the mod its kinds are not in the game: a case stands back,
/// changing nothing. "Hybrid quality slaughter check: restore" takes out the animals the check made, resets the lists its
/// cases wrote and takes out the config the check made itself. The kind's lists as they were before a case are not kept:
/// run the check on a map where the settings of the mod's kinds are of no value.
/// </summary>
internal static class HybridQualitySlaughterCheckActions
{
    private const string SexedKind = "GR_Wolfbear";
    private const string SexlessKind = "GR_Mechabear";

    private const string PoorName = "asmhq poor";
    private const string NormName = "asmhq norm";
    private const string GoodName = "asmhq good";

    // The dash the journal writes between an animal's name and its facts.
    private const char JournalDash = '\u2014';

    // The animals the check made, one list per map; a map that is gone takes its list along.
    private static readonly ConditionalWeakTable<Map, List<Pawn>> Animals = new();

    // The game's configs of the kinds the check made itself — restore takes them out.
    private static readonly ConditionalWeakTable<Map, List<AutoSlaughterConfig>> CreatedConfigs = new();

    private static string? capturedLogText;

    [DebugAction("ASM", "Hybrid quality slaughter check: rules", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunRules() => Run("rules");

    [DebugAction("ASM", "Hybrid quality slaughter check: protect", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunProtect() => Run("protect");

    [DebugAction("ASM", "Hybrid quality slaughter check: cull", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunCull() => Run("cull");

    [DebugAction("ASM", "Hybrid quality slaughter check: sexless", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunSexless() => Run("sexless");

    [DebugAction("ASM", "Hybrid quality slaughter check: restore", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunRestore()
    {
        var map = Find.CurrentMap;

        if (map == null)
        {
            LogHelper.Message(null, "hq-check restore: no current map");
            return;
        }

        Restore(map);
        LogHelper.Message(null, "hq-check restore: restored");
    }

    private static ThingDef? KindOf(string caseName) =>
        DefDatabase<ThingDef>.GetNamedSilentFail(caseName == "sexless" ? SexlessKind : SexedKind);

    // An action stands alone: it finds or makes its animals, writes their quality again, sets its case whole — whatever
    // the action before left — and reports. The lines are the same for the same state: the scenario of the check compares
    // whole lines.
    private static void Run(string caseName)
    {
        var map = Find.CurrentMap;

        if (map == null)
        {
            LogHelper.Message(null, "hq-check " + caseName + ": no current map");
            return;
        }

        var kind = KindOf(caseName);

        // Without the mod its kinds are not in the game — or the mod no longer gives them the comp: the case stands back
        // before anything on the map is touched.
        if (kind == null || !HybridQualityHelper.IsHybridQualityKind(kind))
        {
            LogHelper.Message(null, "hq-check " + caseName + ": no hybrid kind in the game");
            return;
        }

        if (!Animals.TryGetValue(map, out var kept))
        {
            kept = [];
            Animals.Add(map, kept);
        }

        // The animals of another case — of the other kind — go first, so that they do not count in the game's list.
        foreach (var pawn in kept.Where(pawn => pawn != null && !pawn.Destroyed && pawn.def != kind).ToList())
        {
            pawn.Destroy();
        }

        kept.RemoveAll(pawn => pawn == null || pawn.Destroyed);

        var spots = caseName == "sexless"
            ? new (string Name, QualityCategory Quality)[] { (PoorName, QualityCategory.Poor), (GoodName, QualityCategory.Good) }
            : new (string Name, QualityCategory Quality)[] { (PoorName, QualityCategory.Poor), (NormName, QualityCategory.Normal), (GoodName, QualityCategory.Good) };

        var mine = new List<Pawn>();

        for (int i = 0; i < spots.Length; i++)
        {
            var pawn = i < kept.Count ? kept[i] : null;

            if (pawn == null || pawn.Destroyed || !map.mapPawns.AllPawnsSpawned.Contains(pawn))
            {
                pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind.race.AnyPawnKind, Faction.OfPlayer, canGeneratePawnRelations: false, allowPregnant: false));

                if (kind.race.hasGenders)
                {
                    pawn.gender = Gender.Female;
                }

                pawn.Name = new NameSingle(spots[i].Name);
                GenSpawn.Spawn(pawn, CellFinder.RandomClosewalkCellNear(map.Center, map, 8), map);

                if (i < kept.Count)
                {
                    kept[i] = pawn;
                }
                else
                {
                    kept.Add(pawn);
                }
            }

            // The age is the last tie-breaker of a bucket: fixed, so that the order of the list is the quality's alone.
            pawn.ageTracker.AgeBiologicalTicks = (long)((2f + i) * GenDate.TicksPerYear);
            pawn.Name = new NameSingle(spots[i].Name);
            WriteQuality(pawn, spots[i].Quality);
            mine.Add(pawn);
        }

        var settings = map.GetComponent<ASM_MapComp>().settings;
        var kindSettings = settings.GetKindSettings(kind);
        kindSettings.prioritySettings.Reset();
        kindSettings.specialRules.Reset();

        switch (caseName)
        {
            case "rules":
                // «Below normal» at the top: the poor one ranks first and is the one kept, the normal and the good are cut.
                kindSettings.prioritySettings.Add(RuleBucket.AdultFemale, new HybridQualityPriorityRule { above = false });
                break;

            case "protect":
                // One is kept by «not below normal» — the first of the normal and the good one; the poor one is cut.
                kindSettings.specialRules.protectRules.Add(new List<IProtectRule>
                {
                    new ConditionProtectRule { condition = new HybridQualityCondition { above = true }, keepCount = 1 },
                });
                break;

            case "cull":
                // The poor one is culled by the rule alone, whatever the limits.
                kindSettings.specialRules.forceCullRules.Add(new List<ISpecialRule>
                {
                    new ConditionCullRule { condition = new HybridQualityCondition { above = false } },
                });
                break;

            default:
                // A kind without sexes: its animals live in the adults' list, where «below normal» puts the poor one first.
                kindSettings.prioritySettings.Add(RuleBucket.AdultSexless, new HybridQualityPriorityRule { above = false });
                break;
        }

        var config = map.autoSlaughterManager.configs.FirstOrDefault(c => c != null && c.animal == kind);

        if (config == null)
        {
            config = new AutoSlaughterConfig { animal = kind };
            map.autoSlaughterManager.configs.Add(config);

            if (!CreatedConfigs.TryGetValue(map, out var created))
            {
                created = [];
                CreatedConfigs.Add(map, created);
            }

            created.Add(config);
        }

        config.maxTotal = caseName == "sexless" ? 1 : -1;
        config.maxMales = -1;
        config.maxMalesYoung = -1;
        config.maxFemales = caseName == "rules" || caseName == "protect" ? 1 : -1;
        config.maxFemalesYoung = -1;
        config.allowSlaughterBonded = true;
        config.allowSlaughterPregnant = true;

        SettingsChangeTracker.Raise();
        Report(map, caseName, mine);
    }

    // The quality is written as the helper reads it: the field of the comp of the mod's class.
    private static bool WriteQuality(Pawn pawn, QualityCategory quality)
    {
        foreach (var comp in pawn.GetComps<ThingComp>())
        {
            if (comp == null || comp.GetType().FullName != HybridQualityHelper.CompTypeName)
            {
                continue;
            }

            var field = comp.GetType().GetField(HybridQualityHelper.QualityFieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (field == null)
            {
                return false;
            }

            field.SetValue(comp, quality);
            return HybridQualityHelper.TryGetQuality(pawn, out var read) && read == quality;
        }

        return false;
    }

    private static void CaptureLogText(string condition, string stackTrace, LogType type) => capturedLogText = condition;

    // What the game's list made of the case, and the engine's journal of the choice, line by line — the journal itself
    // first goes to the game's log as one message, without the map's name in its first line.
    private static void Report(Map map, string caseName, List<Pawn> mine)
    {
        var settings = map.GetComponent<ASM_MapComp>().settings;
        var mgr = map.autoSlaughterManager;
        var log = new SlaughterSelectionLog(true, null);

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
        var culled = mine.Where(slaughterList.Contains).Select(animal => animal.LabelShort).ToList();
        var kept = mine.Where(animal => !slaughterList.Contains(animal)).Select(animal => animal.LabelShort).ToList();
        int other = map.mapPawns.SpawnedColonyAnimals.Count(pawn => pawn.def == mine[0].def && !mine.Contains(pawn));
        var qualities = mine.Select(animal => animal.LabelShort + "=" + (HybridQualityHelper.TryGetQuality(animal, out var q) ? q.GetLabel() : "none")).ToList();

        LogHelper.Message(null, "hq-check " + caseName + ": list " + string.Join(", ", culled) + " | kept " + string.Join(", ", kept) + " | other " + other);
        LogHelper.Message(null, "hq-check " + caseName + ": qualities " + string.Join(", ", qualities));

        // The journal's summary without the count of the map's animals — they are not the check's alone: the protected counts as
        // the engine wrote them, for the scenario to compare the whole line.
        string summary = capturedLogText != null ? capturedLogText.Split('\n')[0].Trim() : "";
        int at = summary.IndexOf("protected:", StringComparison.Ordinal);
        LogHelper.Message(null, "hq-check " + caseName + ": journal protected " + (at >= 0 ? summary.Substring(at) : "none"));

        // The journal as the game's log got it, line by line — the message of the engine's write, unaltered: a line goes to
        // the check without its indentation, and the dash between an animal's name and its facts as a hyphen: the text of
        // a scenario is ASCII.
        if (capturedLogText != null)
        {
            string[] journalLines = capturedLogText.Split('\n');

            for (int i = 0; i < journalLines.Length; i++)
            {
                string text = journalLines[i].Trim().Replace(JournalDash, '-');

                if (text.Length > 0)
                {
                    LogHelper.Message(null, "hq-check " + caseName + ": journal " + text);
                }
            }
        }
        else
        {
            LogHelper.Message(null, "hq-check " + caseName + ": journal none");
        }
    }

    // The map as the check leaves it: the animals the check made go, the lists its cases wrote are reset for both of its
    // kinds, the configs the check made itself are taken out. A config the map had before keeps the limits the case wrote.
    private static void Restore(Map map)
    {
        if (Animals.TryGetValue(map, out var kept))
        {
            foreach (var pawn in kept.Where(pawn => pawn != null && !pawn.Destroyed))
            {
                pawn.Destroy();
            }

            kept.Clear();
        }

        var settings = map.GetComponent<ASM_MapComp>().settings;

        foreach (var name in new[] { SexedKind, SexlessKind })
        {
            var kind = DefDatabase<ThingDef>.GetNamedSilentFail(name);

            if (kind != null && settings.kindSettings.TryGetValue(kind, out _))
            {
                var kindSettings = settings.GetKindSettings(kind);
                kindSettings.prioritySettings.Reset();
                kindSettings.specialRules.Reset();
            }
        }

        if (CreatedConfigs.TryGetValue(map, out var created))
        {
            foreach (var config in created)
            {
                map.autoSlaughterManager.configs.Remove(config);
            }

            created.Clear();
        }

        SettingsChangeTracker.Raise();
    }
}
