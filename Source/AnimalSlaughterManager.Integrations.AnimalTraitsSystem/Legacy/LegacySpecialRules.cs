#pragma warning disable CS0612, CS0618

using System;
using System.Collections.Generic;
using System.Xml;
using Verse;

namespace ASM;

/// <summary>The version-1 reading of the ATS special rules: the atsTraits section of a kind
/// element, or the flat keep/force-cull lists of the formats before sections. Delete together
/// with the rest of the Legacy folder.</summary>
[Obsolete]
public class LegacySpecialRules : ILegacySpecialRulesReader
{
    private const string SectionName = "atsTraits";

    public (List<BaseSpecialRulePreset> Protect, List<BaseSpecialRulePreset> ForceCull) ReadRules(XmlElement kind)
    {
        var section = kind[SectionName];

        if (section != null)
        {
            var parsed = PresetSectionSerialization.Deserialize<LegacyTraitsSectionDto>(section);

            return parsed == null
                ? ([], [])
                : ([.. parsed.KeepTraits], [.. parsed.ForceCullTraits]);
        }

        // Presets saved before the section format carried the lists as direct children.
        var legacyKeep = kind[nameof(LegacyTraitsSectionDto.KeepTraits)];
        var legacyCull = kind[nameof(LegacyTraitsSectionDto.ForceCullTraits)];

        return (
            [.. PresetSectionSerialization.Deserialize<LegacyKeepTraitsListDto>(legacyKeep!)?.Trait ?? []],
            [.. PresetSectionSerialization.Deserialize<LegacyForceCullTraitsListDto>(legacyCull!)?.Trait ?? []]);
    }

    // Main's lists were of classes with these very fields (TraitTarget and CullTrait became TraitProtectRule and
    // TraitCullRule with the same fields), so Scribe reads an element as that class exactly as it did there — the
    // inherit mode of that time has no field left and is skipped. The list takes the rule's current form on load.
    public ISpecialRule? ReadSaveRule(SpecialListKind list, XmlNode element)
    {
        if (element["trait"] == null)
        {
            return null;
        }

        return list == SpecialListKind.Protect
            ? ScribeExtractor.SaveableFromNode<TraitProtectRule>(element, [])
            : ScribeExtractor.SaveableFromNode<TraitCullRule>(element, []);
    }
}
