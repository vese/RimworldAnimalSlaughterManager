// What the implant rules reach outside the game (HediffApplicabilityHelper): the game's rule for whether an implant
// can be given to animals of a kind — a recipe of surgery is offered to a pawn when its kind is among the recipe's
// users (RecipeDef.recipeUsers or the kind's own ThingDef.recipes), the recipe is not for humanlike only and the body
// of the kind has a part the recipe is applied on — and what that rule reads of a recipe, a kind and its body. The
// same in 1.6 and 1.7. Vanilla's AllRecipeUsers walks every ThingDef for the ones listing the recipe among their own;
// the stand-in's does the same over the database the tables fill.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Verse
{
    public class BodyPartDef : Def
    {
    }

    public class BodyPartGroupDef : Def
    {
    }

    // A part of a body as the recipe rule reads it: its def and the groups it belongs to. Vanilla's record carries
    // more — health, coverage, the parent part.
    public class BodyPartRecord
    {
        public BodyPartDef def = null!;
        public List<BodyPartGroupDef>? groups;
    }

    public class BodyDef : Def
    {
        // Vanilla's is a read-only property over a cached list; the stand-in lets a table give the list directly.
        public List<BodyPartRecord> AllParts { get; set; } = new();
    }

    // A recipe as the implant rule reads it: what it adds, whom it is for, where it is applied, the «humanlike only»
    // mark of Recipe_Surgery.AvailableOnNow. The rest of the vanilla fields — the worker, the ingredients, the
    // products — the rule does not ask for.
    public class RecipeDef : Def
    {
        public HediffDef? addsHediff;
        public List<ThingDef>? recipeUsers;
        public List<BodyPartDef> appliedOnFixedBodyParts = new();
        public List<BodyPartGroupDef> appliedOnFixedBodyPartGroups = new();
        public bool humanlikeOnly;
        // Vanilla's (RecipeDef.targetsBodyPart): whether the recipe is applied on a body part at all — then the parts to
        // apply it on are asked of the worker, and a recipe naming none is offered to nobody; one that targets no part
        // is offered without a question of the body. On by default, as in the game.
        public bool targetsBodyPart = true;

        // Vanilla's: the recipe's own users, then every def of the database that lists the recipe among its own.
        public IEnumerable<ThingDef> AllRecipeUsers
        {
            get
            {
                if (recipeUsers != null)
                {
                    foreach (var user in recipeUsers)
                    {
                        yield return user;
                    }
                }

                foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
                {
                    if (def.recipes != null && def.recipes.Contains(this))
                    {
                        yield return def;
                    }
                }
            }
        }
    }

    // What the recipe rule reads of a kind: vanilla's own list of the def's recipes — apart from the recipes that
    // name the def among their users — and, of the race, the body and the humanlike mark.
    public partial class ThingDef
    {
        public List<RecipeDef>? recipes;
    }

    public partial class RaceProperties
    {
        // Null for a def that is not a pawn's, as in the game.
        public BodyDef? body;

        public bool Humanlike { get; set; }
    }
}
