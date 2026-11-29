using Verse;

namespace ASM;

/// <summary>Which age group a trait target applies to.</summary>
public enum AgeScope
{
    Both = 0,
    Adult = 1,
    Young = 2
}

public static class AgeScopeExtensions
{
    public static TaggedString Translate(this AgeScope value) => value switch
    {
        AgeScope.Both => ASMKeys.AgeBoth.Translate(),
        AgeScope.Adult => ASMKeys.AgeAdult.Translate(),
        AgeScope.Young => ASMKeys.AgeYoung.Translate(),
        _ => throw new System.NotImplementedException(),
    };

    /// <summary>Whether the animal belongs to the age group; adult means reproductive.</summary>
    public static bool Matches(this AgeScope scope, Pawn pawn)
    {
        var repro = pawn.ageTracker.CurLifeStage.reproductive;

        return scope switch
        {
            AgeScope.Adult => repro,
            AgeScope.Young => !repro,
            _ => true,
        };
    }
}