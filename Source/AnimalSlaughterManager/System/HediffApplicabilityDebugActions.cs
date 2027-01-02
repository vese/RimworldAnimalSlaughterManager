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
/// and every fact of the check as True or False, the line the scenario compares as a whole. The lines after it tell
/// the same in detail: how many kinds carry the mod's age component, and what the rule and the condition of each
/// disease ask of the first hybrid of the mod and of the first plain animal — the notice of the row as a mark: no
/// notice «-», a notice «!», the def missing «?». Developer menu: ASM / Log disease paths; a developer action only —
/// nothing of the player's interface.
/// </summary>
internal static class HediffApplicabilityDebugActions
{
    // The four diseases the mod's age component applies, the list the helper keeps too: the probe asks the database by
    // name, so it holds its own copy of the names.
    private static readonly string[] ModAgeDiseaseDefNames =
        ["GR_MuscleNecrosis", "GR_AnimalTuberculosis", "GR_AnimalAbasia", "GR_SargSyndrome"];

    // The control: a disease of the game no way brings to an animal — its notice at the same kind shows that the rows
    // ask at all, and the four without one at a hybrid are the mod's work, not a row that asks nothing.
    private const string ControlDiseaseDefName = "HumanFlu";

    [DebugAction("ASM", "Log disease paths", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void LogDiseasePaths()
    {
        var diseases = ModAgeDiseaseDefNames.Select(name => DefDatabase<HediffDef>.GetNamedSilentFail(name)).ToArray();
        var control = DefDatabase<HediffDef>.GetNamedSilentFail(ControlDiseaseDefName);
        var modKinds = DefDatabase<ThingDef>.AllDefs.Where(HediffApplicabilityHelper.IsModAgeDiseasesKind).ToList();
        var mech = DefDatabase<ThingDef>.AllDefs.Where(IsMechanicalHybrid).ToList();
        var hybrid = modKinds.OrderBy(kind => kind.defName, StringComparer.Ordinal).FirstOrDefault();
        var plain = DefDatabase<ThingDef>.AllDefs
            .Where(kind => kind.race is { Animal: true, IsFlesh: true } && !HediffApplicabilityHelper.IsModAgeDiseasesKind(kind))
            .OrderBy(kind => kind.defName, StringComparer.Ordinal).FirstOrDefault();

        // The verdict — the line the scenario compares whole: the count of the four defs found; a kind with the mod's
        // component; no mechanical hybrid with it; the first hybrid — the four without a notice at the rule and at the
        // condition, the control with one at both; the first plain animal — the four refused at both or their defs
        // missing, the control refused at both. With the mod: 4, True, True, True, True; without it: 0, False, True,
        // False, True.
        LogHelper.Message(null, "disease paths: verdict defs " + diseases.Count(disease => disease != null)
            + " | kinds " + TrueFalse(modKinds.Count > 0)
            + " | mech " + TrueFalse(!mech.Any(HediffApplicabilityHelper.IsModAgeDiseasesKind))
            + " | hybrid " + TrueFalse(hybrid != null && diseases.All(disease => disease != null && IsAccepted(disease, hybrid))
                && IsRefused(control, hybrid))
            + " | plain " + TrueFalse(plain != null && diseases.All(disease => disease == null || IsRefused(disease, plain))
                && IsRefused(control, plain)));

        // The details of the verdict for the reader of the log: the kinds by the component, then a mark per disease at
        // the first hybrid by defName and at the first plain animal by defName. The mod builds its hybrids and paragons
        // of flesh; a mechanical hybrid keeps only the mod's own comp — its race carries no age component.
        LogHelper.Message(null, $"disease paths: kinds {modKinds.Count} | immune {modKinds.Count(kind => kind.race?.isImmuneToInfections == true)}"
            + $" | mech {mech.Count} | mech with comp {mech.Count(HediffApplicabilityHelper.IsModAgeDiseasesKind)}");

        if (hybrid != null)
        {
            LogHelper.Message(null, "disease paths: hybrid " + Describe(hybrid));
        }

        if (plain != null)
        {
            LogHelper.Message(null, "disease paths: plain " + Describe(plain));
        }
    }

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
