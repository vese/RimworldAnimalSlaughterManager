using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Developer action for the in-game check of the mod ways of a disease (Checks/lua/disease-mod-path.lua): the bridge
/// of the check reads the mod's lines from the log and compares them whole, so the answer of
/// <see cref="HediffApplicabilityHelper"/> about the diseases of Vanilla Genetics Expanded comes out as lines of the log
/// with nothing of a map, a world or a def name in the first of them — the verdict: the count of the mod's defs found
/// and every fact of the check as True or False, the line the scenario compares as a whole. The facts are asked of
/// every kind of flesh the mod's component is on and every flesh animal without it, not of the first of them by name:
/// the verdict is the same whatever kinds a mod or a save adds. The lines after it tell the same in detail — the counts
/// behind the verdict, and the marks at the first hybrid and the first plain animal by defName — the notice of the row
/// as a mark: no notice «-», a notice «!», the def missing «?». Developer menu: ASM / Log disease paths; a developer
/// action only — nothing of the player's interface.
/// </summary>
internal static class HediffApplicabilityDebugActions
{
    // The four diseases the mod's age component applies, the list the helper keeps too: the probe asks the database by
    // name, so it holds its own copy of the names.
    private static readonly string[] ModAgeDiseaseDefNames =
        ["GR_MuscleNecrosis", "GR_AnimalTuberculosis", "GR_AnimalAbasia", "GR_SargSyndrome"];

    // The control: the flu of the game — «Flu» of Hediffs_Local_Infections.xml — a disease no way brings to an animal;
    // its notice at a hybrid shows that the rows ask at all, and the four without one there are the mod's work, not a
    // row that asks nothing. The name is the game's own: a def the game does not have reads as missing, and the verdict
    // never turns True.
    private const string ControlDiseaseDefName = "Flu";

    [DebugAction("ASM", "Log disease paths", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void LogDiseasePaths()
    {
        foreach (var line in GetLines())
        {
            LogHelper.Message(null, line);
        }
    }

    // The lines of the action, the verdict first. The harness of the hediff menus reads them in its own world with the
    // same names of defs (Checks/Harnesses/hediff-groups-check): the verdict there is the line the scenario expects.
    internal static string[] GetLines()
    {
        var diseases = ModAgeDiseaseDefNames.Select(name => DefDatabase<HediffDef>.GetNamedSilentFail(name)).ToArray();
        var control = DefDatabase<HediffDef>.GetNamedSilentFail(ControlDiseaseDefName);
        var modKinds = DefDatabase<ThingDef>.AllDefs.Where(HediffApplicabilityHelper.IsModAgeDiseasesKind).ToList();
        var mech = DefDatabase<ThingDef>.AllDefs.Where(IsMechanicalHybrid).ToList();

        // The kinds the rule is about: of flesh — the mod builds its hybrids and paragons so; a fleshless kind with the
        // component refuses every disease by the rule itself and is not the mod's way. A mechanical hybrid keeps only
        // the mod's own comp — its race carries no age component.
        var hybrids = modKinds.Where(IsFleshKind).ToList();
        var plains = DefDatabase<ThingDef>.AllDefs.Where(kind => IsFleshAnimal(kind) && !HediffApplicabilityHelper.IsModAgeDiseasesKind(kind)).ToList();
        var hybrid = hybrids.OrderBy(kind => kind.defName, StringComparer.Ordinal).FirstOrDefault();
        var plain = plains.OrderBy(kind => kind.defName, StringComparer.Ordinal).FirstOrDefault();
        var fourFound = diseases.All(disease => disease != null);

        // The verdict — the line the scenario compares whole: the count of the four defs found; a flesh kind with the
        // mod's component; no mechanical hybrid with it; every such kind — the four without a notice at the rule and at
        // the condition, the control with one at both; every flesh animal without the component — the four refused at
        // both or their defs missing. With the mod: 4, True, True, True, True; without it: 0, False, True, False, True.
        var lines = new List<string>
        {
            "disease paths: verdict defs " + diseases.Count(disease => disease != null)
                + " | kinds " + TrueFalse(hybrids.Count > 0)
                + " | mech " + TrueFalse(!mech.Any(HediffApplicabilityHelper.IsModAgeDiseasesKind))
                + " | hybrid " + TrueFalse(hybrids.Count > 0 && fourFound
                    && hybrids.All(kind => diseases.All(disease => IsAccepted(disease!, kind)) && IsRefused(control, kind)))
                + " | plain " + TrueFalse(plains.Count > 0 && plains.All(kind => diseases.All(disease => disease == null || IsRefused(disease, kind)))),

            // The details: the kinds by the component, then the counts behind the two verdicts of the kinds.
            $"disease paths: kinds {modKinds.Count} | immune {modKinds.Count(kind => kind.race?.isImmuneToInfections == true)}"
                + $" | mech {mech.Count} | mech with comp {mech.Count(HediffApplicabilityHelper.IsModAgeDiseasesKind)}",
            $"disease paths: hybrid all {hybrids.Count} | the four refused {hybrids.Count(kind => !fourFound || !diseases.All(disease => IsAccepted(disease!, kind)))}"
                + $" | the control not refused {hybrids.Count(kind => !IsRefused(control, kind))}",
            $"disease paths: plain all {plains.Count} | the four not refused {plains.Count(kind => !diseases.All(disease => disease == null || IsRefused(disease, kind)))}",
        };

        if (hybrid != null)
        {
            lines.Add("disease paths: hybrid " + Describe(hybrid));
        }

        if (plain != null)
        {
            lines.Add("disease paths: plain " + Describe(plain));
        }

        return lines.ToArray();
    }

    private static bool IsFleshKind(ThingDef kind) => kind.race is { IsFlesh: true };

    private static bool IsFleshAnimal(ThingDef kind) => kind.race is { Animal: true, IsFlesh: true };

    // The questions the windows ask on every redraw of a row — the rule's and the condition's notice about the disease
    // at the kind: the disease accepted (no notice at either) or refused (a notice at both); a missing def is neither.
    private static bool IsAccepted(HediffDef? disease, ThingDef kind) =>
        disease != null && string.IsNullOrEmpty(GetRuleNotice(disease, kind)) && string.IsNullOrEmpty(GetConditionNotice(disease, kind));

    private static bool IsRefused(HediffDef? disease, ThingDef kind) =>
        disease != null && !string.IsNullOrEmpty(GetRuleNotice(disease, kind)) && !string.IsNullOrEmpty(GetConditionNotice(disease, kind));

    private static string? GetRuleNotice(HediffDef disease, ThingDef kind) =>
        new DiseasePriorityRule { disease = disease }.GetKindWarning(kind);

    private static string? GetConditionNotice(HediffDef disease, ThingDef kind) =>
        new DiseaseCondition { disease = disease }.GetKindWarning(kind);

    // One line for the kind: its defName, whether the mod's age component is among its comps, and the mark of the rule
    // and of the condition per disease — the control after the four.
    private static string Describe(ThingDef kind)
    {
        var line = new StringBuilder(kind.defName).Append(" comp ")
            .Append(HediffApplicabilityHelper.IsModAgeDiseasesKind(kind) ? 'Y' : 'N');

        foreach (var name in ModAgeDiseaseDefNames.Append(ControlDiseaseDefName))
        {
            var disease = DefDatabase<HediffDef>.GetNamedSilentFail(name);
            line.Append(" | ").Append(name).Append(' ')
                .Append(disease == null ? "? ?" : Mark(GetRuleNotice(disease, kind)) + " " + Mark(GetConditionNotice(disease, kind)));
        }

        return line.ToString();
    }

    // The notice of the row as a mark: no notice «-», a notice «!».
    private static char Mark(string? warning) => warning == null ? '-' : warning.Length == 0 ? '-' : '!';

    private static string TrueFalse(bool value) => value ? "True" : "False";

    private static bool IsMechanicalHybrid(ThingDef kind) =>
        kind.tradeTags?.Contains("AnimalGeneticMechanoid") == true;
}
