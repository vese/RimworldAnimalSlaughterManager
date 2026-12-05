using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The hediffs the add menu offers for a kind, by label. What an integration gives its own rules from
/// (IRuleDefsSource) is left out — it offers those itself.
/// </summary>
internal static class HediffMenuDefs
{
    private static readonly DefListCache<HediffDef> hediffs = new();

    /// <summary>Every hediff def of the database, by label.</summary>
    public static IReadOnlyList<HediffDef> All => hediffs.Get(GetOrdered);

    /// <summary>The hediffs of the kind.</summary>
    public static IReadOnlyList<HediffDef> Get(HediffKind kind)
    {
        var claimed = GetClaimedNames();

        return [.. All.Where(hediff => hediff.GetKind() == kind && !claimed.Contains(hediff.defName))];
    }

    private static IReadOnlyList<HediffDef> GetOrdered() => [.. DefDatabase<HediffDef>.AllDefs.OrderBy(hediff => hediff.LabelCap.ToString())];

    private static HashSet<string> GetClaimedNames()
    {
        var names = new HashSet<string>();

        foreach (var hediff in ServiceRegistry.GetServices<IRuleDefsSource>().SelectMany(source => source.Defs))
        {
            names.Add(hediff.defName);
        }

        return names;
    }
}
