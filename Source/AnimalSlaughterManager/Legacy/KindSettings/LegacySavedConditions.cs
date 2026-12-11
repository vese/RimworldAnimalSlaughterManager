#pragma warning disable CS0612, CS0618
using RimWorld;
using System;
using System.Xml;
using Verse;

namespace ASM;

/// <summary>
/// The condition of a rule by condition as saved by an earlier build of the mod, read through one seam: that build
/// kept a rule of the priority lists as the condition, so the element names that rule's class.
/// ConditionSpecialRule.ExposeData calls Look. Delete together with the rest of the Legacy folder when the
/// save-compatibility horizon allows.
/// </summary>
[Obsolete]
public static class LegacySavedConditions
{
    /// <summary>
    /// Scribes a rule's condition: the current format's through Scribe; an earlier build's element is read by the
    /// registered readers.
    /// </summary>
    public static void Look(ref SpecialRuleCondition? condition, string label)
    {
        if (Scribe.mode == LoadSaveMode.LoadingVars && Scribe.loader.curXmlParent[label] is { } node && Read(node) is { } earlier)
        {
            condition = earlier;

            return;
        }

        Scribe_Deep.Look(ref condition, label);
    }

    private static SpecialRuleCondition? Read(XmlNode node)
    {
        if (node.Attributes?["Class"]?.Value is not { } earlierClass)
        {
            return null;
        }

        foreach (var reader in ServiceRegistry.GetServices<ILegacyConditionReader>())
        {
            if (reader.Read(earlierClass, node) is { } condition)
            {
                return condition;
            }
        }

        return null;
    }

    /// <summary>The bool the element's child names; the default when the child is absent or not a bool.</summary>
    public static bool Flag(XmlNode node, string name, bool fallback) => bool.TryParse(node[name]?.InnerText, out bool value) ? value : fallback;

    /// <summary>The def the element's child names; null when the child is absent or names none.</summary>
    public static T? Definition<T>(XmlNode node, string name) where T : Def => (T?)GenDefDatabase.GetDef(typeof(T), node[name]?.InnerText, false);

    /// <summary>The enum value the element's child names; the default when the child is absent or names none.</summary>
    public static T Enumeration<T>(XmlNode node, string name, T fallback) where T : struct, Enum =>
        Enum.TryParse(node[name]?.InnerText, out T value) ? value : fallback;
}
