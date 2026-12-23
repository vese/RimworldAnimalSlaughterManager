using AnimalTraitExtension;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Verse;

namespace ASM;

/// <summary>
/// The integration's calls to the Animal Traits System mod (ATS, <c>luved.animaltraits</c>): whether it is running,
/// its trait defs, the trait inheritability, whether a trait applies to a kind and ATS's own cull list. The integration
/// references ATS's assembly, so the rest of it must stay free of ATS's types: they live only in the three methods at
/// the end, asked only with ATS active.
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
            LogHelper.Error(null, $"IsInheritable failed for {def.defName}: {ex}");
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
            LogHelper.Error(null, $"GetCullTraits failed: {ex}");
        }

        return result;
    }

    // Set by the first failed question: an ATS build the question was not compiled against fails it every time, and
    // the rule lists ask on every redraw of a row.
    private static bool traitApplicabilityFailed;

    /// <summary>Whether ATS gives the trait to animals of the kind: neither the kind's exclusion nor
    /// the trait's own list of kinds rules it out. Asked of the ATS settings as they are now, so a change in them shows
    /// at once; the rule lists ask through <see cref="TraitApplicabilityMarks"/>, which keeps the answers for a second.
    /// True without ATS — and for every trait once the question has failed, until the game restarts.</summary>
    public static bool IsTraitApplicableToKind(HediffDef? trait, ThingDef? kind)
    {
        if (trait == null || kind == null || !IsATSActive || traitApplicabilityFailed)
        {
            return true;
        }

        try
        {
            return IsTraitApplicableToKindCore(trait, kind);
        }
        catch (Exception ex)
        {
            traitApplicabilityFailed = true;
            LogHelper.Error(null, $"IsTraitApplicableToKind failed for {trait.defName}; every trait counts as applicable to every kind until the game restarts: {ex}");
            return true;
        }
    }

    // ATS's types appear only in these three methods, asked only with ATS active: the rest of the
    // integration must load without ATS's assembly, which would fail to resolve them. NoInlining
    // keeps each body out of its caller's.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsInheritableCore(HediffDef def) =>
        AnimalTraitsModInitializer.Settings?.enableTraitInheritance != false
        && AnimalTraitsGameComponent.GetTraitInheritanceChance(def.defName) > 0;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<string> GetCullTraitsCore() => AnimalTraitsGameComponent.Current?.GetCullTraits() ?? [];

    // The rule ATS follows when it picks an animal's traits (AnimalTraitAssignmentSystem.GetAvailableTraitsForAnimal),
    // by the kind alone: the kind's exclusion, then the trait's own list of kinds.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsTraitApplicableToKindCore(HediffDef trait, ThingDef kind)
    {
        var settings = AnimalTraitsModInitializer.Settings;

        // The first exclusion of the kind is the one ATS reads; a missing list forbids nothing.
        AnimalExclusion? exclusion = null;

        if (settings?.animalExclusions != null)
        {
            foreach (var candidate in settings.animalExclusions)
            {
                if (candidate != null && candidate.animalKindDefName == kind.defName)
                {
                    exclusion = candidate;
                    break;
                }
            }
        }

        if (exclusion != null && (exclusion.noTraitsAtAll || exclusion.forbiddenTraitDefNames?.Contains(trait.defName) == true))
        {
            return false;
        }

        var onlyKinds = trait.GetModExtension<AnimalTraitExtension.AnimalTraitExtension>()?.occurOnlyInAnimals;

        return onlyKinds == null || onlyKinds.Count == 0 || onlyKinds.Contains(kind.defName);
    }
}
