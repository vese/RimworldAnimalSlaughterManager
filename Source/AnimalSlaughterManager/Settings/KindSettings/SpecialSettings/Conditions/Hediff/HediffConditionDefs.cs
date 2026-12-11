using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// The hediffs the submenus of the hediff conditions offer, by kind. What has conditions of its own already — the
/// traits an integration gives its conditions from (IConditionDefsSource), the pregnancy — is left out: its own
/// option offers it.
/// </summary>
internal static class HediffConditionDefs
{
    private static readonly DefListCache<HediffDef> hediffs = new();

    /// <summary>Every hediff def of the database that is not a disease, by label.</summary>
    public static IReadOnlyList<HediffDef> All => hediffs.Get(GetOrdered);

    /// <summary>The hediffs of the kind.</summary>
    public static IReadOnlyList<HediffDef> Get(HediffConditionKind kind)
    {
        var claimed = GetClaimedNames();

        return [.. All.Where(hediff => HediffConditionKinds.GetKind(hediff) == kind && !claimed.Contains(hediff.defName))];
    }

    // Diseases are left out from the start: the disease conditions have their own submenu.
    private static IReadOnlyList<HediffDef> GetOrdered() => [.. DefDatabase<HediffDef>.AllDefs.Where(hediff => !hediff.makesSickThought).OrderBy(hediff => hediff.LabelCap.ToString())];

    private static HashSet<string> GetClaimedNames()
    {
        var names = new HashSet<string>();

        foreach (var hediff in ServiceRegistry.GetServices<IConditionDefsSource>().SelectMany(source => source.Defs))
        {
            names.Add(hediff.defName);
        }

        return names;
    }
}
