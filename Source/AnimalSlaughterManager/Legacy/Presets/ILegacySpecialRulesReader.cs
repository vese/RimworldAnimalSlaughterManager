#pragma warning disable CS0612, CS0618

using System;
using System.Collections.Generic;
using System.Xml;

namespace ASM;

/// <summary>The version-1 reading seam of an integration's special rules: its rule models
/// parsed from the children of a kind element of a version-1 preset (its own section, or the
/// flat lists of the formats before sections). Delete together with the rest of the Legacy
/// folder.</summary>
[Obsolete]
public interface ILegacySpecialRulesReader
{
    /// <summary>The integration's protection and force-cull rule models read from the kind
    /// element; empty lists when its data is not there.</summary>
    (List<BaseSpecialRulePreset> Protect, List<BaseSpecialRulePreset> ForceCull) ReadRules(XmlElement kind);

    /// <summary>
    /// The rule of a save of main from one of its list elements: they name no class, being the rules of that time.
    /// Null when the element is not this integration's; a rule whose def did not resolve is removed on load.
    /// </summary>
    ISpecialRule? ReadSaveRule(SpecialListKind list, XmlNode element);
}
