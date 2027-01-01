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
    public static IReadOnlyList<StatDef> GetGeneticTraits() => IsActive ? GetGeneticTraitsCore() : Array.Empty<StatDef>();

    /// <summary>Whether Animal Genetics counts the genetic trait now: it is among its genetic traits — the wildness leaves them
    /// when its own setting is off.</summary>
    public static bool IsGeneticTraitTracked(StatDef? geneticTrait) => geneticTrait != null && GetGeneticTraits().Contains(geneticTrait);

    /// <summary>Whether Animal Genetics counts the genetic trait the other way round — its larger value is the worse
    /// one (the wildness): the mod keeps such genetic traits in its own <c>InvertedStats</c>. False without the mod.</summary>
    public static bool IsGeneticTraitInverted(StatDef? geneticTrait) => geneticTrait != null && IsActive && IsGeneticTraitInvertedCore(geneticTrait);

    /// <summary>A genetic trait's name as Animal Genetics itself names it — by the mod's own translations.</summary>
    public static string GetGeneticTraitLabel(StatDef geneticTrait) => IsActive ? GetGeneticTraitLabelCore(geneticTrait) : geneticTrait.LabelCap.ToString();

    /// <summary>
    /// The animal's value of the genetic trait. False when there is nothing to read: the mod is off, does not count the
    /// genetic trait — or the record holds no finite number (a spoiled record of a foreign save) — a rule by it matches
    /// no animal, in neither direction.
    /// </summary>
    public static bool TryGetGeneticTraitValue(Pawn pawn, StatDef? geneticTrait, out float value)
    {
        value = 1f;

        if (geneticTrait == null || !IsGeneticTraitTracked(geneticTrait))
        {
            return false;
        }

        try
        {
            value = GetGeneticTraitValueCore(pawn, geneticTrait);
        }
        catch (Exception ex)
        {
            LogHelper.Error(null, $"reading the genetic trait {geneticTrait.defName} failed: {ex}");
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

    /// <summary>
    /// Writes the animal's value of the genetic trait — for the mod's own checks only (the developer actions of the
    /// in-game check): the value its record holds is replaced by the given one. False when there is nothing to write:
    /// the mod is off, does not count the genetic trait, the animal has no record of the mod — or the value is not a
    /// finite number.
    /// </summary>
    public static bool TrySetGeneticTraitValue(Pawn pawn, StatDef? geneticTrait, float value)
    {
        if (geneticTrait == null || !IsGeneticTraitTracked(geneticTrait) || float.IsNaN(value) || float.IsInfinity(value))
        {
            return false;
        }

        try
        {
            return TrySetGeneticTraitValueCore(pawn, geneticTrait, value);
        }
        catch (Exception ex)
        {
            LogHelper.Error(null, $"writing the genetic trait {geneticTrait.defName} failed: {ex}");
            return false;
        }
    }

    /// <summary>Whether Animal Genetics gives its yield genetic trait to animals of the kind: it does when the kind has
    /// one of the comps the mod gathers from.</summary>
    public static bool IsGatherable(ThingDef kind) => IsActive && IsGatherableCore(kind);

    /// <summary>Whether the stat is the yield genetic trait of Animal Genetics — the one genetic trait asked of the kind.</summary>
    public static bool IsYieldGeneticTrait(StatDef? geneticTrait) => geneticTrait != null && IsActive && IsYieldGeneticTraitCore(geneticTrait);

    // Animal Genetics's types appear only in these methods, asked only with the mod active: the rest of the
    // integration must load without its assembly, which would fail to resolve them. NoInlining keeps each body
    // out of its caller's.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IReadOnlyList<StatDef> GetGeneticTraitsCore() => AnimalGenetics.Constants.AffectedStats;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string GetGeneticTraitLabelCore(StatDef geneticTrait) => AnimalGenetics.Constants.GetLabel(geneticTrait);

    // The mod's own reader: the wildness of a humanlike is the norm, an animal's genetic trait is its record — 1.0 without one.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float GetGeneticTraitValueCore(Pawn pawn, StatDef geneticTrait) => AnimalGenetics.Genes.GetGene(pawn, geneticTrait);

    // The mod's own record: the animal's comp of it holds the genetic information, whose records are made at the first
    // read — one for every genetic trait the mod counts; a record of the genetic trait that is missing still gets one.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool TrySetGeneticTraitValueCore(Pawn pawn, StatDef geneticTrait, float value)
    {
        var information = pawn.TryGetComp<AnimalGenetics.BaseGeneticInformation>()?.GeneticInformation;

        if (information == null)
        {
            return false;
        }

        if (!information.GeneRecords.TryGetValue(geneticTrait, out var record))
        {
            record = new AnimalGenetics.GeneRecord();
            information.GeneRecords[geneticTrait] = record;
        }

        record.Value = value;
        return true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsGeneticTraitInvertedCore(StatDef geneticTrait) => AnimalGenetics.Constants.InvertedStats.Contains(geneticTrait);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsGatherableCore(ThingDef kind) =>
        AnimalGenetics.HarmonyPatches.AnimalGeneticsAssemblyLoader.GatherableTypes.Any(type => kind.HasComp(type));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsYieldGeneticTraitCore(StatDef geneticTrait) => geneticTrait == AnimalGenetics.AnimalGenetics.GatherYield;
}
