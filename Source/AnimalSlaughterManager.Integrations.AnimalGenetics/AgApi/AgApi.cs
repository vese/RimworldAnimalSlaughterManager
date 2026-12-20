using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// The integration's calls to Animal Genetics (AG, <c>mlie.animalgenetics</c>): whether it is running, the stats it
/// makes genetic traits of, a genetic trait's name, an animal's value of a genetic trait and whether a kind is gatherable. The integration
/// references AG's assembly, so the rest of it must stay free of AG's types: they live only in the methods at the
/// end, asked only with AG active.
/// A genetic trait is a <see cref="StatDef"/> of AG's <c>Constants.AffectedStats</c>; its value is a share of the norm — 1.0
/// is 100 %.
/// </summary>
public static class AgApi
{
    public const string PackageId = "mlie.animalgenetics";

    /// <summary>Whether Animal Genetics is among the running mods.</summary>
    public static bool IsActive => ModsConfig.IsActive(PackageId);

    /// <summary>The stats Animal Genetics makes genetic traits of, in its own order — the wildness only while its own
    /// setting has it on; empty without the mod.</summary>
    public static IReadOnlyList<StatDef> GetGenes() => IsActive ? GetGenesCore() : Array.Empty<StatDef>();

    /// <summary>Whether Animal Genetics counts the genetic trait now: it is among its genetic traits — the wildness leaves them
    /// when its own setting is off.</summary>
    public static bool IsGeneTracked(StatDef? gene) => gene != null && GetGenes().Contains(gene);

    /// <summary>Whether Animal Genetics counts the genetic trait the other way round — its larger value is the worse
    /// one (the wildness): the mod keeps such genetic traits in its own <c>InvertedStats</c>. False without the mod.</summary>
    public static bool IsGeneInverted(StatDef? gene) => gene != null && IsActive && IsGeneInvertedCore(gene);

    /// <summary>A genetic trait's name as Animal Genetics itself names it — by the mod's own translations.</summary>
    public static string GetGeneLabel(StatDef gene) => IsActive ? GetGeneLabelCore(gene) : gene.LabelCap.ToString();

    /// <summary>
    /// The animal's value of the genetic trait. False when there is nothing to read: the mod is off, does not count the
    /// genetic trait — or the record holds no finite number (a spoiled record of a foreign save) — a rule by it matches
    /// no animal, in neither direction.
    /// </summary>
    public static bool TryGetGeneValue(Pawn pawn, StatDef? gene, out float value)
    {
        value = 1f;

        if (gene == null || !IsGeneTracked(gene))
        {
            return false;
        }

        try
        {
            value = GetGeneValueCore(pawn, gene);
        }
        catch (Exception ex)
        {
            Log.Error($"[ASM] reading the genetic trait {gene.defName} failed: {ex}");
            value = 1f;
            return false;
        }

        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            value = 1f;
            return false;
        }

        return true;
    }

    /// <summary>Whether Animal Genetics gives its yield genetic trait to animals of the kind: it does when the kind has
    /// one of the comps the mod gathers from.</summary>
    public static bool IsGatherable(ThingDef kind) => IsActive && IsGatherableCore(kind);

    /// <summary>Whether the stat is the yield genetic trait of Animal Genetics — the one genetic trait asked of the kind.</summary>
    public static bool IsYieldGene(StatDef? gene) => gene != null && IsActive && IsYieldGeneCore(gene);

    // Animal Genetics's types appear only in these methods, asked only with the mod active: the rest of the
    // integration must load without its assembly, which would fail to resolve them. NoInlining keeps each body
    // out of its caller's.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IReadOnlyList<StatDef> GetGenesCore() => AnimalGenetics.Constants.AffectedStats;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string GetGeneLabelCore(StatDef gene) => AnimalGenetics.Constants.GetLabel(gene);

    // The mod's own reader: the wildness of a humanlike is the norm, an animal's genetic trait is its record — 1.0 without one.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float GetGeneValueCore(Pawn pawn, StatDef gene) => AnimalGenetics.Genes.GetGene(pawn, gene);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsGeneInvertedCore(StatDef gene) => AnimalGenetics.Constants.InvertedStats.Contains(gene);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsGatherableCore(ThingDef kind) =>
        AnimalGenetics.HarmonyPatches.AnimalGeneticsAssemblyLoader.GatherableTypes.Any(type => kind.HasComp(type));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsYieldGeneCore(StatDef gene) => gene == AnimalGenetics.AnimalGenetics.GatherYield;
}
