using Verse;

namespace ASM;

// TODO: бесполые существа (Gender.None — расы с hasGenders = false) выпадают из классификации по
// полу: Male и Female их не матчат, только Any; в SlaughterListBuilder они не попадают в корзины
// самцов/самок и считаются лишь в общем лимите, а порядок возраста берут по женской настройке
// (GetKeepPriority). Решить, как с ними обращаться, и исправить здесь и в SlaughterListBuilder.
/// <summary>Which sex a special rule applies to.</summary>
public enum GenderScope
{
    Any = 0,
    Male = 1,
    Female = 2
}

public static class GenderScopeExtensions
{
    public static TaggedString Translate(this GenderScope value) => value switch
    {
        GenderScope.Any => ASMKeys.GenderAny.Translate(),
        GenderScope.Male => ASMKeys.GenderMale.Translate(),
        GenderScope.Female => ASMKeys.GenderFemale.Translate(),
        _ => throw new System.NotImplementedException(),
    };

    /// <summary>Whether the animal belongs to the sex group.</summary>
    public static bool Matches(this GenderScope scope, Pawn pawn)
    {
        return scope switch
        {
            GenderScope.Male => pawn.gender == Gender.Male,
            GenderScope.Female => pawn.gender == Gender.Female,
            _ => true,
        };
    }
}
