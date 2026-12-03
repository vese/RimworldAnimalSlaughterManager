using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>Force-cull decided in the ATS mod's own UI (its cull-trait toggles).</summary>
public sealed class AtsExternalForceCullSource : IExternalForceCullSource
{
    public bool HasCullRules => AtsApi.GetCullTraits().Count > 0;

    public bool ShouldCull(Pawn pawn) => HasCullTrait(pawn, AtsApi.GetCullTraits());

    // Whether the pawn carries one of the traits, its hediffs compared by defName.
    private static bool HasCullTrait(Pawn? pawn, HashSet<string> cullTraitDefNames)
    {
        if (pawn == null || cullTraitDefNames.Count == 0)
        {
            return false;
        }

        var hediffs = pawn.health?.hediffSet?.hediffs;

        if (hediffs == null)
        {
            return false;
        }

        foreach (var hediff in hediffs)
        {
            if (hediff?.def != null && cullTraitDefNames.Contains(hediff.def.defName))
            {
                return true;
            }
        }

        return false;
    }
}
