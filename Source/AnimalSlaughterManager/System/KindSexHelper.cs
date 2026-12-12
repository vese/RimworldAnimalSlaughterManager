using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// What the game's own rules say about the sexes of a kind's animals, read from the kind's def. The game gives a sex
/// only to an animal of a race with hasGenders (PawnGenerator); every other one is Gender.None. Conception needs a
/// male and a fertile female (JobGiver_Mate, PawnUtility.FertileMateTarget, PawnUtility.Mated), and an animal whose
/// life stage is not reproductive is sterile (Pawn.Sterile). The gestation period says nothing here: zero is a legal
/// value that only hides the card line, and the game reports a negative one itself.
/// </summary>
internal static class KindSexHelper
{
    /// <summary>
    /// Whether the kind's animals have no sex: the race's hasGenders is off, so the game generates them as Gender.None
    /// — all but an animal whose kind fixes a sex, which PawnGenerator reads first. In the slaughter engine such a
    /// kind's animals live in the two not-male buckets — adults and young; one that has a sex after all is in none.
    /// </summary>
    public static bool IsSexless(ThingDef? kind) => kind?.race is { hasGenders: false };

    /// <summary>
    /// Whether an animal of the kind can be pregnant by the game's rules: false for a kind without sexes or one the
    /// game generates as males only — it has no female to conceive — and for a kind whose every life stage is sterile,
    /// as the insects' are. A pregnancy another mod gives such an animal is still honored by the engine; the answer
    /// only tells that the kind's settings have nothing to decide about it. True without a kind: nothing to notice.
    /// </summary>
    public static bool CanGetPregnant(ThingDef? kind)
    {
        var race = kind?.race;

        if (race == null)
        {
            return true;
        }

        return race.hasGenders
            && race.forceGender != Gender.Male
            && race.lifeStageAges?.Any(age => age.def.reproductive) == true;
    }
}
