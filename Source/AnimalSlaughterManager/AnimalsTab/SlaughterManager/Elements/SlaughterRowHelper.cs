using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// What a row of the slaughter table (SlaughterTableRow) works out about its kind, without a Rect or an Event: the
/// indicator categories its name is marked by, whether a current count is over its limit, whether the kind has no
/// animals on the map, and the egg an egg-laying kind's count is shown with. A harness asks these outside the game
/// (pregnant-flag-check); the row only draws what they answer.
/// </summary>
internal static class SlaughterRowHelper
{
    /// <summary>The kind has protection rules: its name is marked by the star.</summary>
    public static bool HasProtectionRules(SlaughterSettings settings, ThingDef def) =>
        settings.kindSettings.TryGetValue(def, out var ks) && ks.specialRules.protectRules.HasRules;

    /// <summary>The kind has force-cull rules: its name is marked by the arrow.</summary>
    public static bool HasForceCullRules(SlaughterSettings settings, ThingDef def) =>
        settings.kindSettings.TryGetValue(def, out var ks) && ks.specialRules.forceCullRules.HasRules;

    /// <summary>The kind counts as set up by priorities: its own age settings or a rule of the priority lists.</summary>
    public static bool HasPrioritySettings(SlaughterSettings settings, ThingDef def) =>
        settings.kindSettings.TryGetValue(def, out _) && settings.KindHasCustomPreferenceSettings(def);

    /// <summary>A limit is set (-1 — none) and the current count is over it; a count equal to its limit is not over it.</summary>
    public static bool IsOverLimit(int limit, int count) => limit != -1 && count > limit;

    /// <summary>The kind has no animals on the map: its zero counts and its name are gray.</summary>
    public static bool IsAbsent(int total) => total == 0;

    // The one indicator a name carries: protection > force-cull > priority (they do not stack); 0 — none.
    private static int GetRank(bool hasProtection, bool hasForceCull, bool hasPriority) =>
        hasProtection ? 3 : hasForceCull ? 2 : hasPriority ? 1 : 0;

    /// <summary>The mark before the kind's name, by the one category shown; an empty string for a kind without any.</summary>
    public static string GetIndicatorPrefix(bool hasProtection, bool hasForceCull, bool hasPriority) =>
        GetRank(hasProtection, hasForceCull, hasPriority) switch
        {
            3 => "★ ",
            2 => "▼ ",
            1 => "◆ ",
            _ => ""
        };

    /// <summary>
    /// The color of the kind's name: by the one category shown; without any — gray for a kind that has no animals on
    /// the map, white otherwise.
    /// </summary>
    public static Color GetIndicatorColor(bool hasProtection, bool hasForceCull, bool hasPriority, bool absent) =>
        GetRank(hasProtection, hasForceCull, hasPriority) switch
        {
            3 => Color.green,
            2 => Color.red,
            1 => Color.cyan,
            _ => absent ? Color.gray : Color.white
        };

    /// <summary>
    /// The lines of the name's tip: every category the kind is set up with — the priorities, the force-cull, the
    /// protection —, and for a kind without sexes the note of where its animals are counted. Empty for a kind with
    /// nothing of these.
    /// </summary>
    public static List<string> GetIndicatorTipLines(bool hasProtection, bool hasForceCull, bool hasPriority, bool sexless)
    {
        var parts = new List<string>();

        if (hasPriority)
        {
            parts.Add(ASMKeys.IndicatorPriority.Translate());
        }

        if (hasForceCull)
        {
            parts.Add(ASMKeys.IndicatorForceCull.Translate());
        }

        if (hasProtection)
        {
            parts.Add(ASMKeys.IndicatorProtection.Translate());
        }

        // The female columns' titles misname a kind without sexes: the note says where its animals are counted.
        if (sexless)
        {
            parts.Add(ASMKeys.SexlessKindTip.Translate());
        }

        return parts;
    }

    /// <summary>The egg an egg-laying kind's count is shown with: the fertilized egg of the kind, else its unfertilized
    /// one; null for a kind without the egg layer.</summary>
    public static ThingDef? GetEggDef(ThingDef def)
    {
        var eggProps = def.GetCompProperties<CompProperties_EggLayer>();

        return eggProps == null ? null : eggProps.eggFertilizedDef ?? eggProps.eggUnfertilizedDef;
    }

    /// <summary>The egg-laying kind's laying interval, as the tip of the egg names it; the kind has the egg layer.</summary>
    public static string GetEggLayIntervalText(ThingDef def) => def.GetCompProperties<CompProperties_EggLayer>()!.eggLayIntervalDays.ToString("0.##");
}
