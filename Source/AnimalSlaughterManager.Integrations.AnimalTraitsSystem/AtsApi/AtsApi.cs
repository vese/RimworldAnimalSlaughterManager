using AnimalTraitExtension;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Verse;

namespace ASM;

/// <summary>
/// The integration's calls to the Animal Traits System mod (ATS, <c>luved.animaltraits</c>): whether it is running,
/// its trait defs, the trait inheritability and ATS's own cull list. The integration references ATS's assembly, so the
/// rest of it must stay free of ATS's types: they live only in the two methods at the end, asked only with ATS active.
/// A trait is a <see cref="HediffDef"/> whose defName starts with "AnimalTrait_" ("AnimalTrait_Common" marks no traits).
/// </summary>
public static class AtsApi
{
    private const string ATSPackageId = "luved.animaltraits";
    private const string TraitPrefix = "AnimalTrait_";
    private const string CommonMarker = "AnimalTrait_Common";
    private const string ReferenceTrait = "AnimalTrait_StatReference"; // ATS sample trait listing every stat — not a real trait.

    private static bool? _atsActive;
    public static bool IsATSActive
    {
        get
        {
            _atsActive ??= LoadedModManager.RunningMods.Any(m => m.PackageId == ATSPackageId);
            return _atsActive.Value;
        }
    }

    private static readonly DefListCache<HediffDef> knownTraitDefs = new();

    /// <summary>
    /// All ATS trait defs, sorted by label; kept until the defs are reloaded (<see cref="DefListCache{T}"/>).
    /// A non-empty list is the precise "trait content loaded" signal: the dependency stub alone
    /// defines no traits.
    /// </summary>
    public static IReadOnlyList<HediffDef> KnownTraitDefs =>
        knownTraitDefs.Get(() => [.. DefDatabase<HediffDef>.AllDefs.Where(IsAnimalTraitDef).OrderBy(d => d.label)]);

    public static bool IsAnimalTraitDef(HediffDef def) =>
        def != null && def.defName != null && def.defName.StartsWith(TraitPrefix) && def.defName != CommonMarker && def.defName != ReferenceTrait;

    /// <summary>True when at least one animal-trait def is defined (ATS content loaded); reuses the
    /// <see cref="KnownTraitDefs"/> cache.</summary>
    public static bool HasAvailableTraits => KnownTraitDefs.Count > 0;

    /// <summary>Whether ATS passes the trait to offspring: its inherit chance stays positive under
    /// ATS's inheritance settings — the switch and the chance multiplier.</summary>
    public static bool IsInheritable(HediffDef? def)
    {
        if (def == null || !IsATSActive)
        {
            return false;
        }

        try
        {
            return IsInheritableCore(def);
        }
        catch (Exception ex)
        {
            Log.Error($"[ASM] IsInheritable failed for {def.defName}: {ex}");
            return false;
        }
    }

    /// <summary>The trait defNames ATS is configured to force-cull; none without ATS.</summary>
    public static HashSet<string> GetCullTraits()
    {
        var result = new HashSet<string>();

        if (!IsATSActive)
        {
            return result;
        }

        try
        {
            foreach (var s in GetCullTraitsCore())
            {
                if (s != null)
                {
                    result.Add(s);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error($"[ASM] GetCullTraits failed: {ex}");
        }

        return result;
    }

    // ATS's types appear only in these two methods, asked only with ATS active: the rest of the
    // integration must load without ATS's assembly, which would fail to resolve them. NoInlining
    // keeps each body out of its caller's.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsInheritableCore(HediffDef def) =>
        AnimalTraitsModInitializer.Settings?.enableTraitInheritance != false
        && AnimalTraitsGameComponent.GetTraitInheritanceChance(def.defName) > 0;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<string> GetCullTraitsCore() => AnimalTraitsGameComponent.Current?.GetCullTraits() ?? [];
}
