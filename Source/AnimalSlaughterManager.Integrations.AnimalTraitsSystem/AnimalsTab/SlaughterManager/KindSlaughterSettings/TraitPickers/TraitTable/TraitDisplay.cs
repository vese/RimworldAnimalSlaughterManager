using System.Text;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>How a trait looks in the pickers and the rule rows: its color by benefit, its tooltip, its stat factors
/// as signed percents.</summary>
public static class TraitDisplay
{
    private static readonly Color BadColor = new(1f, 0.7f, 0.7f);
    private static readonly Color GoodColor = new(0.7f, 1f, 0.7f);

    /// <summary>Green for beneficial traits, red for detrimental ones (vanilla HediffDef.isBad); white for no trait.</summary>
    public static Color GetColor(HediffDef? def) => def == null ? Color.white : (def.isBad ? BadColor : GoodColor);

    /// <summary>The notice for a trait ATS does not give to animals of the kind.</summary>
    public static string NotApplicableTip => ASMKeys.TraitNotApplicableTip.Translate().Resolve();

    /// <summary>The notice for the rule «without» a trait ATS does not give to animals of the kind: such a rule holds
    /// for every animal of the kind. The table of the trait picker does not use it: its rows are about the trait.</summary>
    public static string CoversAllTip => ASMKeys.TraitCoversAllTip.Translate().Resolve();

    /// <summary>The notice for a trait ATS does not give to animals of the kind — one text for the rule «with» it,
    /// which matches no animal of the kind, the other for the rule «without» it, which matches every one; null when
    /// ATS gives the trait.</summary>
    public static string? GetNotApplicableTip(HediffDef? trait, ThingDef? kind, bool has) =>
        TraitApplicabilityMarks.AppliesToKind(trait, kind) ? null : (has ? NotApplicableTip : CoversAllTip);

    /// <summary>Human-readable summary of what a trait does: description + stat/capacity modifiers.</summary>
    public static string GetTip(HediffDef def)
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
}
