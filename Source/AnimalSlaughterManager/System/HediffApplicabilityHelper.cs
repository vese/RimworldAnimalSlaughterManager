using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Whether animals of the kind can be given an implant — by the game's own rule, the one the Medical operations
/// tab follows: an implant is given by a recipe of surgery, and the tab offers a recipe to a pawn of a kind when
/// the kind is among the recipe's users (<c>RecipeDef.recipeUsers</c> or the kind's own <c>ThingDef.recipes</c>),
/// the recipe is not for humanlike only, and — when the recipe targets a part (<c>RecipeDef.targetsBodyPart</c>) —
/// the body of the kind has a part the recipe is applied on (<c>RecipeDef.appliedOnFixedBodyParts</c>,
/// <c>appliedOnFixedBodyPartGroups</c>). The answer is about the kind —
/// its def and its body, not a pawn's. An implant no recipe adds has no rule of the kind in the game: it is
/// applicable. The answer depends on the game's data alone, so the rules of the priority lists and the conditions
/// of the special lists share it. Both ask for it on every redraw of a row; the answer is cheap and is not kept.
/// </summary>
internal static class HediffApplicabilityHelper
{
    /// <summary>The game's answer for the implant and the kind: accepted, or refused without a reason — the game
    /// names none: the recipe is simply not offered. True when the hediff or the kind is missing, or the hediff is
    /// not an implant.</summary>
    public static AcceptanceReport GetReport(HediffDef? hediff, ThingDef? kind)
    {
        if (hediff == null || kind == null || hediff.GetKind() != HediffKind.Implant)
        {
            return true;
        }

        var parts = kind.race?.body?.AllParts;
        var byRecipe = false;

        foreach (var recipe in DefDatabase<RecipeDef>.AllDefs)
        {
            if (recipe.addsHediff != hediff)
            {
                continue;
            }

            byRecipe = true;

            if (IsOfferedToKind(recipe, kind) && HasPartToApplyOn(recipe, parts))
            {
                return true;
            }
        }

        // An implant no recipe adds has no rule of the kind in the game.
        return !byRecipe;
    }

    /// <summary>Whether the game lets the implant be given to animals of the kind; true when either is missing.</summary>
    public static bool IsApplicableToKind(HediffDef? hediff, ThingDef? kind) => GetReport(hediff, kind).Accepted;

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
