using Verse;

namespace ASM;

/// <summary>Filter a trait target by the trait's inheritability.</summary>
public enum TraitInheritability
{
    Both = 0,
    Inheritable = 1,
    NonInheritable = 2
}

public static class TraitInheritabilityExtensions
{
    /// <summary>Whether the trait's inheritability fits the filter.</summary>
    public static bool Matches(this TraitInheritability mode, HediffDef trait) => mode switch
    {
        TraitInheritability.Inheritable => AnimalTraitsAccess.IsInheritable(trait),
        TraitInheritability.NonInheritable => !AnimalTraitsAccess.IsInheritable(trait),
        _ => true,
    };
}
