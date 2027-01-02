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
/// of the check reads the mod's lines from a log only, so the answer of <see cref="HediffApplicabilityHelper"/> about
/// the diseases of Vanilla Genetics Expanded comes out as one line of the log. The action tells how many of the four
/// defs are in the database, how many kinds carry the mod's age component, what the rule and the condition of each
/// disease would ask of a hybrid of the mod and of a plain animal — the notice of the row shown as a mark: empty
/// answer «-», a notice «!», the def missing «?». Developer menu: ASM / Log disease paths; a developer action only —
/// nothing of the player's interface.
/// </summary>
internal static class HediffApplicabilityDebugActions
{
    // The four diseases the mod's age component applies, the list the helper keeps too: the probe prints one mark per
    // name, so it holds its own copy of the names.
    private static readonly string[] ModAgeDiseaseDefNames =
        ["GR_MuscleNecrosis", "GR_AnimalTuberculosis", "GR_AnimalAbasia", "GR_SargSyndrome"];

    [DebugAction("ASM", "Log disease paths", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void LogDiseasePaths()
    {
        LogHelper.Message(null, $"disease paths: defs {ModAgeDiseaseDefNames.Count(name => DefDatabase<HediffDef>.GetNamedSilentFail(name) != null)}");

        var modKinds = DefDatabase<ThingDef>.AllDefs.Where(HediffApplicabilityHelper.IsModAgeDiseasesKind).ToList();
        var mech = DefDatabase<ThingDef>.AllDefs.Where(IsMechanicalHybrid).ToList();

        // The mod builds its hybrids and paragons of flesh; a mechanical hybrid keeps only the mod's own comp — its race
        // carries no age component and no disease of the mod comes to it.
        LogHelper.Message(null, $"disease paths: kinds {modKinds.Count} | immune {modKinds.Count(kind => kind.race?.isImmuneToInfections == true)}"
            + $" | mech {mech.Count} | mech with comp {mech.Count(HediffApplicabilityHelper.IsModAgeDiseasesKind)}");

        var hybrid = modKinds.OrderBy(kind => kind.defName, StringComparer.Ordinal).FirstOrDefault();

        if (hybrid != null)
        {
            LogHelper.Message(null, "disease paths: hybrid " + Describe(hybrid));
        }

        var plain = DefDatabase<ThingDef>.AllDefs
            .Where(kind => kind.race is { Animal: true, IsFlesh: true } && !HediffApplicabilityHelper.IsModAgeDiseasesKind(kind))
            .OrderBy(kind => kind.defName, StringComparer.Ordinal).FirstOrDefault();

        if (plain != null)
        {
            LogHelper.Message(null, "disease paths: plain " + Describe(plain));
        }
    }

    // One line for the kind: its defName, whether the mod's age component is among its comps, and the mark of the rule
    // and of the condition per disease — the same questions the windows ask on every redraw of a row.
    private static string Describe(ThingDef kind)
    {
        var line = new StringBuilder(kind.defName).Append(" comp ")
            .Append(HediffApplicabilityHelper.IsModAgeDiseasesKind(kind) ? 'Y' : 'N');

        foreach (var name in ModAgeDiseaseDefNames.Append("HumanFlu"))
        {
            var disease = DefDatabase<HediffDef>.GetNamedSilentFail(name);
            line.Append(" | ").Append(name).Append(' ')
                .Append(Mark(new DiseasePriorityRule { disease = disease }.GetKindWarning(kind)))
                .Append(' ').Append(Mark(new DiseaseCondition { disease = disease }.GetKindWarning(kind)));
        }

        return line.ToString();
    }

    // The notice of the row as a mark: no notice «-», a notice «!», the def missing «?».
    private static char Mark(string? warning) => warning == null ? '-' : warning.Length == 0 ? '-' : '!';

    private static bool IsMechanicalHybrid(ThingDef kind) =>
        kind.tradeTags?.Contains("AnimalGeneticMechanoid") == true;
}
