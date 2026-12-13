using Verse;

namespace ASM;

/// <summary>
/// Which sex a special rule applies to. An animal of a kind without sexes (KindSexHelper.IsSexless) is Gender.None: only
/// Any matches it, so for such a kind a rule's sex menu offers Any alone, and a sexed scope the rule came with is
/// replaced by it (ConditionSpecialRule.GenderScopesFor, FitScope).
/// </summary>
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
