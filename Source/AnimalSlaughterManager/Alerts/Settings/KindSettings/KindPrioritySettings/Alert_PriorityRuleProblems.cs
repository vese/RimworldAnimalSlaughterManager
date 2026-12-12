using RimWorld;
using System.Collections.Generic;
using System.Text;
using Verse;

namespace ASM;

/// <summary>
/// Persistent alert shown when any kind has duplicate or contradictory rules in its per-bucket priority lists. Clicking
/// opens the first problem kind's settings window.
/// </summary>
public class Alert_PriorityRuleProblems : Alert
{
    public Alert_PriorityRuleProblems()
    {
        defaultPriority = AlertPriority.Critical;
    }

    private readonly List<KeyValuePair<ThingDef, int>> problemKinds = [];

    public override AlertReport GetReport()
    {
        if (Find.CurrentMap == null)
        {
            return AlertReport.Inactive;
        }

        var comp = Find.CurrentMap.GetComponent<ASM_MapComp>();

        if (comp == null || comp.settings.kindSettings.Count == 0)
        {
            return AlertReport.Inactive;
        }

        problemKinds.Clear();

        foreach (var kv in comp.settings.kindSettings)
        {
            // By the kind's buckets alone: of a kind without sexes, its two.
            var issues = kv.Value.prioritySettings.CountProblems(kv.Key);

            if (issues > 0)
            {
                problemKinds.Add(new KeyValuePair<ThingDef, int>(kv.Key, issues));
            }
        }

        return problemKinds.Count > 0 ? AlertReport.Active : AlertReport.Inactive;
    }

    public override string GetLabel() => ASMKeys.AlertConditionLabel.Translate();

    public override TaggedString GetExplanation()
    {
        var sb = new StringBuilder();
        sb.AppendLine(ASMKeys.AlertConditionDesc.Translate());
        foreach (var pk in problemKinds)
        {
            sb.AppendLine("  " + pk.Key.LabelCap + " (" + pk.Value + ")");
        }
        return sb.ToString();
    }

    protected override void OnClick()
    {
        var comp = Find.CurrentMap?.GetComponent<ASM_MapComp>();

        if (comp == null)
        {
            return;
        }

        foreach (var kv in comp.settings.kindSettings)
        {
            if (kv.Value.prioritySettings.CountProblems(kv.Key) > 0)
            {
                Find.WindowStack.Add(new Dialog_KindSlaughterSettings(comp.settings, kv.Key));
                return;
            }
        }
    }
}
