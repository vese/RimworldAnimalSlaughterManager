using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Whether animals of the kind can be given an implant or can catch a disease — by the game's own rules. An implant
/// is given by a recipe of surgery, and the Medical operations tab offers a recipe to a pawn of a kind when the kind
/// is among the recipe's users (<c>RecipeDef.recipeUsers</c> or the kind's own <c>ThingDef.recipes</c>), the recipe is
/// not for humanlike only, and — when the recipe targets a part (<c>RecipeDef.targetsBodyPart</c>) — the body of the
/// kind has a part the recipe is applied on (<c>RecipeDef.appliedOnFixedBodyParts</c>,
/// <c>appliedOnFixedBodyPartGroups</c>); an implant no recipe adds is given to nobody. A disease comes to a pawn of
/// the kind by one of the ways the game has for it: an incident of the animal diseases — the worker of the incident
/// chooses animals alone, and asks, as <c>IncidentWorker_Disease</c> does, the kind's flesh, its dryad mark and the
/// parts the disease falls on —, a hediff giver among the kind's sets (<c>RaceProperties.hediffGiverSets</c>), or the
/// ways open to every flesh, whatever the kind: the infection of a wound (<c>HediffComp_Infecter</c> names the hediffs
/// it adds itself) and the rot of the lungs — the rot stink's gas, where the body has a lung. The ways but the toxic
/// buildup and the givers ask the kind's immunity to infections (<c>RaceProperties.isImmuneToInfections</c>): the game
/// gives a pawn of such a kind no chance to contract a disease, and the ways are closed to the kind. One way is the
/// game's no: Vanilla Genetics Expanded builds its hybrids, paragons and failed hybrids with an age component in the
/// kind's comps (<c>GeneticRim.CompApplyAgeDiseases</c>), which adds one of its four diseases to a pawn of the kind
/// after three years of life on a map, asking nothing of the immunity — the mod is known by the component's full name,
/// compared as a string without a reference to its assembly, and its diseases by an explicit list of def names. A
/// disease none of them brings
/// is not applicable to the kind. The answer is about the kind — its def and its body, not a pawn's. Injuries and
/// effects have no rule of the kind in the game and are always applicable. The answer depends on the game's data
/// alone, so the rules of the priority lists and the conditions of the special lists share it. Both ask for it on
/// every redraw of a row; the answer is cheap and is not kept.
/// </summary>
internal static class HediffApplicabilityHelper
{
    // The age-diseases way of Vanilla Genetics Expanded: the full name of the component the mod's static constructors
    // add to the comps of the races of its hybrids, paragons and failed hybrids, and the def names of the four diseases
    // it applies. The mod is known by the name string alone — no reference to its assembly, no type loaded by the name
    // —; the diseases by the explicit list, the def looked up in the database at every question.
    private const string ModAgeDiseasesCompClassName = "GeneticRim.CompApplyAgeDiseases";

    private static readonly string[] ModAgeDiseaseDefNames =
        ["GR_MuscleNecrosis", "GR_AnimalTuberculosis", "GR_AnimalAbasia", "GR_SargSyndrome"];

    /// <summary>The game's answer for the hediff and the kind: accepted, or refused without a reason — the game
    /// names none: the recipe is simply not offered, the disease simply never comes. True when the hediff or the kind
    /// is missing, or the hediff is an injury or an effect.</summary>
    public static AcceptanceReport GetReport(HediffDef? hediff, ThingDef? kind)
    {
        if (hediff == null || kind == null)
        {
            return true;
        }

        if (hediff.GetKind() == HediffKind.Implant)
        {
            return GetImplantReport(hediff, kind);
        }

        return hediff.GetKind() == HediffKind.Disease ? GetDiseaseReport(hediff, kind) : true;
    }

    /// <summary>Whether the game lets the implant be given to animals of the kind; true when either is missing.</summary>
    public static bool IsApplicableToKind(HediffDef? hediff, ThingDef? kind) => GetReport(hediff, kind).Accepted;

    // The implant's question, recipe by recipe: whether the Medical operations tab of a pawn of the kind would list
    // one that adds it. An implant no recipe adds is given to nobody — the tab offers no way to it.
    private static AcceptanceReport GetImplantReport(HediffDef hediff, ThingDef kind)
    {
        var parts = kind.race?.body?.AllParts;

        foreach (var recipe in DefDatabase<RecipeDef>.AllDefs)
        {
            if (recipe.addsHediff == hediff && IsOfferedToKind(recipe, kind) && HasPartToApplyOn(recipe, parts))
            {
                return true;
            }
        }

        // An implant no recipe adds is given to no kind: the game offers no way to it.
        return false;
    }

    /// <summary>Whether any disease of the database can be brought to animals of the kind; true without a kind.</summary>
    public static bool IsReachableByDiseaseKind(ThingDef? kind)
    {
        if (kind == null)
        {
            return true;
        }

        foreach (var hediff in DefDatabase<HediffDef>.AllDefs)
        {
            if (hediff.GetKind() == HediffKind.Disease && IsApplicableToKind(hediff, kind))
            {
                return true;
            }
        }

        return false;
    }

    // The disease's question, by the ways the game has for it: the ways that ask nothing of the kind's immunity to infections
    // — the toxic buildup and the givers of the kind's sets —; then the game's guard of the immunity, asked once for every
    // other way; the ways open to every flesh — the infection of a wound, the rot of the lungs where the body has a lung —;
    // and the incidents whose worker chooses animals alone. Without a race — a def that is not a pawn's — and without flesh
    // there is no way at all: IncidentWorker_Disease takes a pawn of flesh only.
    private static AcceptanceReport GetDiseaseReport(HediffDef disease, ThingDef kind)
    {
        var race = kind.race;

        if (race == null || !race.IsFlesh)
        {
            return false;
        }

        // The ways that ask nothing of the kind's immunity to infections, open to a kind whose race is marked immune as to any
        // other: the toxic buildup (ToxicUtility.DoPawnToxicDamage adjusts the severity itself), the givers of the kind's
        // sets (HediffGiver.TryApply adds the hediff itself) and the age component of Vanilla Genetics Expanded — it adds
        // the hediff itself too (pawn.health.AddHediff), after the years of the pawn's life, and asks nothing of the kind.
        if (IsGivenByKindGivers(disease, race) || IsModAgeDisease(disease) && IsModAgeDiseasesKind(kind)
            || disease == RimWorld.HediffDefOf.ToxicBuildup)
        {
            return true;
        }

        // The game's guard of every other way, asked once: the chance to contract a disease
        // (ImmunityHandler.DiseaseContractChanceFactor) is 0 to a pawn whose race is immune to infections
        // (RaceProperties.isImmuneToInfections) — the infection of a wound never comes (HediffComp_Infecter.CheckMakeInfection),
        // the disease incident never applies its disease (IncidentWorker_Disease.ApplyToPawns), and the rot of the lungs is
        // refused in GasUtility.PawnGasEffectsTickInterval alike.
        if (race.isImmuneToInfections)
        {
            return false;
        }

        if (IsBroughtByCommonWay(disease, race))
        {
            return true;
        }

        var parts = race.body?.AllParts;

        // The incidents whose worker chooses animals alone — IncidentWorker_DiseaseAnimal; a humanlike kind is never
        // their victim, nor is a dryad: IncidentWorker_Disease asks of the race's mark (RaceProperties.Dryad) as it asks
        // of the body — the disease falls on the parts the incident names, and on any part when it names none.
        foreach (var incident in DefDatabase<IncidentDef>.AllDefs)
        {
            if (incident.diseaseIncident != disease || incident.workerClass is not Type worker
                || !typeof(IncidentWorker_DiseaseAnimal).IsAssignableFrom(worker) || race.Humanlike || race.Dryad)
            {
                continue;
            }

            var affected = incident.diseasePartsToAffect;

            if (affected == null || affected.Count == 0 || HasPartToAffect(affected, parts))
            {
                return true;
            }
        }

        return false;
    }

    // The ways open to a pawn of flesh whatever the kind, behind the game's guard of the immunity — named by the game's
    // code, not its data: the infection of a wound (HediffComp_Infecter adds HediffDefOf.WoundInfection, or ScariaInfection
    // of a scaria) and the rot of the lungs (the rot stink's gas gives HediffDefOf.LungRotExposure to a pawn with a lung —
    // GasUtility.PawnGasEffectsTickInterval —, and the exposure's HediffComp_GiveHediffLungRot adds HediffDefOf.LungRot
    // to the lungs): the first to every kind of flesh, the last where the body has a lung to rot.
    private static bool IsBroughtByCommonWay(HediffDef disease, RaceProperties race) =>
        disease == RimWorld.HediffDefOf.WoundInfection || disease == RimWorld.HediffDefOf.ScariaInfection
        || (disease == RimWorld.HediffDefOf.LungRot && HasLungToRot(race));

    // Whether a giver of the kind's sets gives the disease (RaceProperties.hediffGiverSets): HediffGiver.TryApply adds its
    // hediff to the pawn itself, asking nothing of the kind's immunity to infections.
    private static bool IsGivenByKindGivers(HediffDef disease, RaceProperties race)
    {
        if (race.hediffGiverSets != null)
        {
            foreach (var set in race.hediffGiverSets)
            {
                if (set.hediffGivers != null && set.hediffGivers.Any(giver => giver.hediff == disease))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Whether the kind is one the Vanilla Genetics Expanded mod builds with its age-diseases component: the mod's static
    // constructors add GeneticRim.CompApplyAgeDiseases to the comps of their races (the kind's ThingDef.comps). The mod
    // is known by the class's full name, compared as a string — no reference to its assembly, no type loaded by the
    // name; the mod off or its class renamed, no kind matches and the answer is as without the mod.
    internal static bool IsModAgeDiseasesKind(ThingDef? kind) =>
        kind != null && kind.comps.Any(comp => comp.compClass?.FullName == ModAgeDiseasesCompClassName);

    // Whether the disease is one the mod's age component applies: an explicit list of def names, the def looked up in
    // the database at every question — a def another version of the mod renamed is not found and the answer is as
    // without the mod.
    private static bool IsModAgeDisease(HediffDef disease) =>
        Array.Exists(ModAgeDiseaseDefNames, name => name == disease.defName)
        && DefDatabase<HediffDef>.GetNamedSilentFail(disease.defName) == disease;

    // Whether the rot stink's way leads to the kind, as GasUtility.PawnGasEffectsTickInterval asks of a pawn: an animal
    // or a humanlike with a lung among the parts of its body — the only part the rot falls on
    // (GasUtility.GetLungRotAffectedBodyParts: BodyPartDefOf.Lung); the race's immunity to infections is asked of every
    // way alike, above.
    private static bool HasLungToRot(RaceProperties race) =>
        (race.Animal || race.Humanlike)
        && race.body?.AllParts.Any(part => part.def == BodyPartDefOf.Lung) == true;

    // Whether the body has one of the parts the disease falls on, as CanAddHediffToAnyPartOfDef looks through
    // pawn.def.race.body.AllParts.
    private static bool HasPartToAffect(List<BodyPartDef> affected, List<BodyPartRecord>? parts)
    {
        if (parts == null)
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (affected.Contains(part.def))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether any implant of the database can be given to animals of the kind; true without a kind.</summary>
    public static bool IsImplantableKind(ThingDef? kind)
    {
        if (kind == null)
        {
            return true;
        }

        foreach (var hediff in DefDatabase<HediffDef>.AllDefs)
        {
            if (hediff.GetKind() == HediffKind.Implant && IsApplicableToKind(hediff, kind))
            {
                return true;
            }
        }

        return false;
    }

    // Whether the Medical operations tab of a pawn of the kind would list the recipe at all: the game's own question
    // behind ThingDef.AllRecipes and RecipeDef.AllRecipeUsers, asked of the one kind; and its «humanlike only» mark.
    private static bool IsOfferedToKind(RecipeDef recipe, ThingDef kind) =>
        (recipe.recipeUsers?.Contains(kind) == true || kind.recipes?.Contains(recipe) == true)
        && (!recipe.humanlikeOnly || kind.race?.Humanlike == true);

    // Whether the body of the kind has a part the recipe is applied on, as MedicalRecipesUtility.GetFixedPartsToApplyOn
    // looks for it. The tab asks it of a recipe only when the recipe targets a part at all (RecipeDef.targetsBodyPart):
    // one that does not is offered without a question of the body, whatever parts it names; one that targets a part
    // and names none is offered to nobody — the game's list of parts to apply it on is empty.
    private static bool HasPartToApplyOn(RecipeDef recipe, List<BodyPartRecord>? parts)
    {
        if (!recipe.targetsBodyPart)
        {
            return true;
        }

        if (recipe.appliedOnFixedBodyParts.Count == 0 && recipe.appliedOnFixedBodyPartGroups.Count == 0)
        {
            return false;
        }

        if (parts == null)
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (recipe.appliedOnFixedBodyParts.Contains(part.def))
            {
                return true;
            }

            if (part.groups != null && recipe.appliedOnFixedBodyPartGroups.Any(part.groups.Contains))
            {
                return true;
            }
        }

        return false;
    }
}
