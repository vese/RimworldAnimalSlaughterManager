using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using AnimalTraitExtension;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// The integration's calls to the Animal Traits System mod (ATS, <c>luved.animaltraits</c>): its trait
/// defs, a pawn's traits, the trait colors and tooltips, the trait inheritability and ATS's own cull list.
/// The integration references ATS's assembly, so the rest of it must stay free of ATS's types: they live
/// only in the two methods at the end, called only with ATS active. A trait is a <see cref="HediffDef"/>
/// whose defName starts with "AnimalTrait_" ("AnimalTrait_Common" marks no traits).
/// </summary>
public static class AtsApi
{
    private const string ATSPackageId = "luved.animaltraits";
    private const string TraitPrefix = "AnimalTrait_";
    private const string CommonMarker = "AnimalTrait_Common";
    private const string ReferenceTrait = "AnimalTrait_StatReference"; // ATS sample trait listing every stat — not a real trait.

    private static readonly Color BadTraitColor = new(1f, 0.7f, 0.7f);
    private static readonly Color GoodTraitColor = new(0.7f, 1f, 0.7f);

    private static bool? _atsActive;
    public static bool IsATSActive
    {
        get
        {
            _atsActive ??= LoadedModManager.RunningMods.Any(m => m.PackageId == ATSPackageId);
            return _atsActive.Value;
        }
    }

    /// <summary>
    /// All ATS trait defs, sorted by label; cached — defs are immutable after load. A non-empty
    /// list is the precise "trait content loaded" signal: the dependency stub alone defines no
    /// traits.
    /// </summary>
    public static IReadOnlyList<HediffDef> KnownTraitDefs
    {
        get
        {
            field ??= [.. DefDatabase<HediffDef>.AllDefs.Where(IsAnimalTraitDef).OrderBy(d => d.label)];
            return field;
        }
    }

    public static bool IsAnimalTraitDef(HediffDef def) =>
        def != null && def.defName != null && def.defName.StartsWith(TraitPrefix) && def.defName != CommonMarker && def.defName != ReferenceTrait;

    /// <summary>True when at least one animal-trait def is defined (ATS content loaded); reuses the
    /// <see cref="KnownTraitDefs"/> cache.</summary>
    public static bool HasAvailableTraits => KnownTraitDefs.Count > 0;

    public static bool HasTrait(Pawn? p, HediffDef? def)
    {
        if (p == null || def == null)
        {
            return false;
        }

        return p.health?.hediffSet?.HasHediff(def) ?? false;
    }

    /// <summary>Green for beneficial traits, red for detrimental ones (vanilla HediffDef.isBad).</summary>
    public static Color TraitColor(HediffDef def) =>
        def == null ? Color.white : (def.isBad ? BadTraitColor : GoodTraitColor);

    /// <summary>Human-readable summary of what a trait does: description + stat/capacity modifiers.</summary>
    public static string TraitTip(HediffDef def)
    {
        if (def == null)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();

        if (!def.Description.NullOrEmpty())
        {
            sb.AppendLine(def.Description);
        }

        if (def.stages != null)
        {
            bool firstSection = true;

            foreach (var stage in def.stages)
            {
                if (stage == null)
                {
                    continue;
                }

                if (stage.statOffsets != null && stage.statOffsets.Count > 0)
                {
                    if (sb.Length > 0 && firstSection)
                    {
                        sb.AppendLine();
                    }

                    foreach (var sm in stage.statOffsets)
                    {
                        sb.AppendLine(sm.stat.LabelCap + ": " + sm.ValueToStringAsOffset);
                    }

                    firstSection = false;
                }

                if (stage.statFactors != null && stage.statFactors.Count > 0)
                {
                    if (sb.Length > 0 && firstSection)
                    {
                        sb.AppendLine();
                    }

                    foreach (var sm in stage.statFactors)
                    {
                        sb.AppendLine(sm.stat.LabelCap + ": " + FormatStatFactor(sm.value));
                    }

                    firstSection = false;
                }

                if (stage.capMods != null && stage.capMods.Count > 0)
                {
                    if (sb.Length > 0 && firstSection)
                    {
                        sb.AppendLine();
                    }

                    foreach (var cm in stage.capMods)
                    {
                        sb.AppendLine(cm.capacity.LabelCap + ": " + cm.offset.ToStringByStyle(ToStringStyle.PercentZero, ToStringNumberSense.Offset));
                    }

                    firstSection = false;
                }
            }
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>Formats a stat factor multiplier (1.0 = no change) as a signed percent, e.g. 1.05 → "+5%", 0.9 → "-10%".</summary>
    public static string FormatStatFactor(float factor)
    {
        var pct = Mathf.Round((factor - 1f) * 100f);
        return (pct >= 0 ? "+" : "-") + Mathf.Abs(pct).ToString("0") + "%";
    }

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
            return InheritableInAts(def);
        }
        catch (Exception ex)
        {
            Log.Error($"[ASM] IsInheritable failed for {def.defName}: {ex}");
            return false;
        }
    }

    /// <summary>The trait defNames ATS is configured to force-cull, if ATS is present.</summary>
    public static HashSet<string> GetCullTraitDefNames()
    {
        var result = new HashSet<string>();

        if (!IsATSActive)
        {
            return result;
        }

        try
        {
            foreach (var s in CullTraitsOfAts())
            {
                if (s != null)
                {
                    result.Add(s);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error($"[ASM] GetCullTraitDefNames failed: {ex}");
        }

        return result;
    }

    public static bool ShouldCull(Pawn p, HashSet<string> cullDefNames)
    {
        if (p == null || cullDefNames == null || cullDefNames.Count == 0)
        {
            return false;
        }

        var hediffs = p.health?.hediffSet?.hediffs;

        if (hediffs == null)
        {
            return false;
        }

        foreach (var h in hediffs)
        {
            if (h?.def != null && cullDefNames.Contains(h.def.defName))
            {
                return true;
            }
        }

        return false;
    }

    // ATS's types appear only in these two methods, called only with ATS active: the rest of the
    // integration must load without ATS's assembly, which would fail to resolve them. NoInlining
    // keeps each body out of its caller's.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool InheritableInAts(HediffDef def) =>
        AnimalTraitsModInitializer.Settings?.enableTraitInheritance != false
        && AnimalTraitsGameComponent.GetTraitInheritanceChance(def.defName) > 0;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<string> CullTraitsOfAts() => AnimalTraitsGameComponent.Current?.GetCullTraits() ?? [];
}
