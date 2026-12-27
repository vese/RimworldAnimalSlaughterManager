#pragma warning disable CS0612, CS0618

using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Verse;

namespace ASM;

/// <summary>
/// The special-rules lists as saved by main, read through one seam: its lists were of concrete classes, so their
/// elements carry no class name and Scribe would build them as the list's element type — an interface now.
/// SpecialRulesSet.ExposeData calls ReadRules while loading such a save. Delete together with the rest of the
/// Legacy folder when the save-compatibility horizon allows.
/// </summary>
[Obsolete]
public static class LegacySavedSpecialRules
{
    /// <summary>
    /// The rules of the saved list when it is of main — it has an element without a class name; null when it is of
    /// the current format (every element names its class) or is absent or null, which is Scribe's to read. Must be
    /// called in the Scribe loading phase. A rule that failed to load stays out, as PostLoadInit would drop it. An
    /// element of main that no reader knows goes to <paramref name="unread"/>: the caller tells of it in its own
    /// post-load pass, when its map is given.
    /// </summary>
    public static List<T>? ReadRules<T>(SpecialListKind list, string label, List<XmlElement> unread) where T : class, ISpecialRule
    {
        if (!Scribe.EnterNode(label))
        {
            return null;
        }

        try
        {
            var node = Scribe.loader.curXmlParent;
            List<XmlElement> elements = [.. node.ChildNodes.Cast<XmlElement>()];

            if (elements.All(element => element.Attributes["Class"] != null))
            {
                return null;
            }

            var rules = new List<T>();

            foreach (var element in elements)
            {
                // An element with a class name is the current format's, read as Scribe would; one without is a rule of
                // main, read by the integration that made such rules.
                if ((element.Attributes["Class"] != null ? ScribeExtractor.SaveableFromNode<T>(element, []) : ReadRuleOfMain<T>(list, element, unread)) is { } rule)
                {
                    rules.Add(rule);
                }
            }

            return rules;
        }
        finally
        {
            Scribe.ExitNode();
        }
    }

    /// <summary>
    /// The rule in the current form: a rule of an earlier type (ILegacySpecialRule) is replaced by what its
    /// integration makes of it, any other is returned as is. SpecialRulesSet.ExposeData asks for every loaded rule.
    /// </summary>
    public static T ToCurrent<T>(T rule) where T : class, ISpecialRule =>
        rule is ILegacySpecialRule ofOld && ofOld.ToCurrentRule() is T current ? current : rule;

    private static T? ReadRuleOfMain<T>(SpecialListKind list, XmlElement element, List<XmlElement> unread) where T : class, ISpecialRule
    {
        foreach (var reader in ServiceRegistry.GetServices<ILegacySpecialRulesReader>())
        {
            if (reader.ReadSaveRule(list, element) is T rule)
            {
                return rule;
            }
        }

        unread.Add(element);
        return null;
    }
}
