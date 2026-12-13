using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The label the hediff conditions give a hediff: the definition's, capitalized — with the defName in
/// parentheses when another hediff of the same kind carries the same label, so that the two are told apart
/// in a list.
/// </summary>
internal static class HediffConditionLabels
{
    // The labels with the defName, by def name, built over one list of the defs and rebuilt when the cache
    // holds another one — a language switch replaces every def object.
    private static IReadOnlyList<HediffDef>? owner;
    private static Dictionary<string, string> toldApart = new();

    public static string GetLabel(HediffDef? hediff)
    {
        if (hediff == null)
        {
            return ConditionConstants.MissingLabel;
        }

        var all = HediffConditionDefs.All;

        if (owner != all)
        {
            toldApart = FindToldApart(all);
            owner = all;
        }

        return toldApart.TryGetValue(hediff.defName, out var label) ? label : hediff.LabelCap.ToString();
    }

    // A label is told apart as soon as a second hediff of its kind carries it.
    private static Dictionary<string, string> FindToldApart(IReadOnlyList<HediffDef> all)
    {
        var toldApart = new Dictionary<string, string>();
        var seen = new Dictionary<(HediffConditionKind Kind, string Label), string>();

        foreach (var hediff in all)
        {
            var key = (Kind: HediffConditionKinds.GetKind(hediff), Label: hediff.LabelCap.ToString());

            if (seen.TryGetValue(key, out var first))
            {
                toldApart[first] = $"{key.Label} ({first})";
                toldApart[hediff.defName] = $"{key.Label} ({hediff.defName})";
            }
            else
            {
                seen[key] = hediff.defName;
            }
        }

        return toldApart;
    }
}
