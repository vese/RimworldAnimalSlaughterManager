using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// What Vanilla Genetics Expanded says about genetic diseases, read without a link to the mod. A kind gets them when its
/// def carries in its comps the mod's component that applies them — the class is known by its full name, so the mod may be
/// renamed or absent without an exception — and at least one of the mod's four diseases is in the game; an animal is
/// diseased when it carries one of the four hediffs, whatever put it there. The kind is asked of its def at every
/// request: the mod adds the component by code when the defs load, so nothing is kept from startup.
/// </summary>
internal static class GeneticDiseaseHelper
{
    /// <summary>The full name of the mod's component class that applies the diseases to a hybrid.</summary>
    public const string CompClassName = "GeneticRim.CompApplyAgeDiseases";

    /// <summary>The four diseases of the mod by defName — the name its hediffs are saved by; a renamed one drops out alone.</summary>
    public static readonly string[] DiseaseDefNames =
    [
        "GR_MuscleNecrosis",
        "GR_AnimalTuberculosis",
        "GR_AnimalAbasia",
        "GR_SargSyndrome",
    ];

    private static readonly DefListCache<HediffDef> Diseases = new();

    // The diseases the game holds now: a def the mod no longer names, or that is gone, is left out without an error.
    private static IReadOnlyList<HediffDef> GetDiseases() =>
        Diseases.Get(() => [.. DiseaseDefNames.Select(name => DefDatabase<HediffDef>.GetNamedSilentFail(name)).OfType<HediffDef>()]);

    /// <summary>
    /// Whether the kind's animals can get a genetic disease: the kind's def carries the mod's component in its comps and
    /// a disease of the mod exists in the game. True without a kind: nothing to notice.
    /// </summary>
    public static bool CanGetGeneticDiseases(ThingDef? kind)
    {
        if (kind is null)
        {
            return true;
        }

        return kind.comps?.Any(comp => comp.compClass?.FullName == CompClassName) == true && GetDiseases().Count > 0;
    }

    /// <summary>
    /// Whether the animal carries one of the four genetic diseases. The mod's own setting that stops new diseases is
    /// not read: a disease the animal got earlier stays, and the question is about the hediffs alone.
    /// </summary>
    public static bool HasGeneticDisease(Pawn? pawn) =>
        pawn?.health?.hediffSet?.hediffs?.Any(hediff => GetDiseases().Contains(hediff.def)) == true;
}
