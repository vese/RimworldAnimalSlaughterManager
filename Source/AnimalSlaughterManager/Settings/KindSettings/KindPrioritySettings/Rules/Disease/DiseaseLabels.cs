using RimWorld;
using System;
using Verse;

namespace ASM;

/// <summary>The name a disease goes by in the labels of the rules.</summary>
internal static class DiseaseLabels
{
    // If multiple disease defs share the same label, append the defName for disambiguation.
    public static string Of(HediffDef? disease)
    {
        if (disease == null)
        {
            return RulesConstants.MissingLabel;
        }

        var label = disease.LabelCap.ToString();
        bool dup = false;

        foreach (var other in DefDatabase<HediffDef>.AllDefs)
        {
            if (other != disease && other.makesSickThought && other.LabelCap.ToString() == label)
            {
                dup = true;

                break;
            }
        }

        return dup ? $"{label} ({disease.defName})" : label;
    }
}
